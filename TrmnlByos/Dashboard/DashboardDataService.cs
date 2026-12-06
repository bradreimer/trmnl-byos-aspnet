using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace TrmnlByos.Dashboard;

/// <summary>
/// Collects dashboard data from Home Assistant and the services on Schnorbit, and caches it
/// briefly so that two devices polling at once make one round of calls.
/// </summary>
public sealed class DashboardDataService
{
    public const string HttpClientName = "dashboard";

    private static readonly TimeSpan s_serviceCheckTimeout = TimeSpan.FromSeconds(3);

    private readonly IHttpClientFactory m_httpClientFactory;
    private readonly IOptionsMonitor<DashboardOptions> m_options;
    private readonly ILogger<DashboardDataService> m_logger;
    private readonly TimeProvider m_timeProvider;
    private readonly SemaphoreSlim m_refreshLock = new(1, 1);

    private DashboardSnapshot? m_cached;
    private VisitorNote? m_note;

    public DashboardDataService(
        IHttpClientFactory httpClientFactory,
        IOptionsMonitor<DashboardOptions> options,
        ILogger<DashboardDataService> logger,
        TimeProvider timeProvider)
    {
        m_httpClientFactory = httpClientFactory;
        m_options = options;
        m_logger = logger;
        m_timeProvider = timeProvider;
    }

    public TimeZoneInfo TimeZone => ResolveTimeZone(m_options.CurrentValue.TimeZone);

    /// <summary>Stores a short message, such as a doorbell compliment, to show on the next render.</summary>
    public VisitorNote SetNote(string text, string? title)
    {
        var note = new VisitorNote(text.Trim(), string.IsNullOrWhiteSpace(title) ? null : title.Trim(), m_timeProvider.GetUtcNow());
        m_note = note;
        if (m_cached is not null)
        {
            m_cached = m_cached with { Note = note };
        }

        return note;
    }

    public async Task<DashboardSnapshot> GetSnapshotAsync(CancellationToken cancellationToken)
    {
        var options = m_options.CurrentValue;
        var now = m_timeProvider.GetUtcNow();

        if (options.Demo)
        {
            var demo = DemoData.Create(now, TimeZone);
            return m_note is null ? demo : demo with { Note = m_note };
        }

        var cached = m_cached;
        if (cached is not null && now - cached.FetchedAt < TimeSpan.FromSeconds(Math.Max(0, options.CacheSeconds)))
        {
            return cached;
        }

        await m_refreshLock.WaitAsync(cancellationToken);
        try
        {
            cached = m_cached;
            if (cached is not null && now - cached.FetchedAt < TimeSpan.FromSeconds(Math.Max(0, options.CacheSeconds)))
            {
                return cached;
            }

            var snapshot = await FetchAsync(options, now, cancellationToken);
            m_cached = snapshot;
            return snapshot;
        }
        finally
        {
            m_refreshLock.Release();
        }
    }

    private async Task<DashboardSnapshot> FetchAsync(DashboardOptions options, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var zone = ResolveTimeZone(options.TimeZone);
        var ha = options.HomeAssistant;
        var haReady = !string.IsNullOrWhiteSpace(ha.BaseUrl);

        var heroTask = haReady && ha.Hero is { Entity.Length: > 0 }
            ? Guard("hero metric", () => FetchHeroAsync(ha, ha.Hero, now, zone, cancellationToken))
            : Task.FromResult<HeroMetric?>(null);
        var weatherTask = haReady && !string.IsNullOrWhiteSpace(ha.WeatherEntity)
            ? Guard("weather", () => FetchWeatherAsync(ha, ha.WeatherEntity!, zone, cancellationToken))
            : Task.FromResult<WeatherInfo?>(null);
        var sensorsTask = haReady && ha.Sensors.Count > 0
            ? Guard("sensors", () => FetchSensorsAsync(ha, cancellationToken))
            : Task.FromResult<IReadOnlyList<SensorReading>?>(null);
        var activityTask = haReady && !string.IsNullOrWhiteSpace(ha.ActivityEntity)
            ? Guard("activity", () => FetchActivityAsync(ha, cancellationToken))
            : Task.FromResult<ActivityInfo?>(null);
        var packTask = !string.IsNullOrWhiteSpace(options.DogTaggerUrl)
            ? Guard("dog tagger", () => FetchPackAsync(options.DogTaggerUrl!, cancellationToken))
            : Task.FromResult<PackStats?>(null);
        var scoresTask = !string.IsNullOrWhiteSpace(options.FloppySchnauzerUrl)
            ? Guard("floppy schnauzer", () => FetchScoresAsync(options.FloppySchnauzerUrl!, cancellationToken))
            : Task.FromResult<IReadOnlyList<ScoreRow>?>(null);
        var servicesTask = CheckServicesAsync(options.Services, cancellationToken);

        await Task.WhenAll(heroTask, weatherTask, sensorsTask, activityTask, packTask, scoresTask, servicesTask);

        return new DashboardSnapshot(
            FetchedAt: now,
            Hero: heroTask.Result,
            Weather: weatherTask.Result,
            Sensors: sensorsTask.Result ?? [],
            Activity: activityTask.Result,
            Note: m_note,
            Pack: packTask.Result,
            WeeklyScores: scoresTask.Result ?? [],
            Services: servicesTask.Result
        );
    }

    private async Task<T?> Guard<T>(string part, Func<Task<T?>> fetch) where T : class
    {
        try
        {
            return await fetch();
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException or InvalidOperationException or KeyNotFoundException or FormatException)
        {
            m_logger.LogWarning("Dashboard: could not load {Part}: {Message}", part, ex.Message);
            return null;
        }
    }

    // ---- Home Assistant ----

    private HttpClient CreateHomeAssistantClient(HomeAssistantOptions ha)
    {
        var client = m_httpClientFactory.CreateClient(HttpClientName);
        client.BaseAddress = new Uri(ha.BaseUrl!.TrimEnd('/') + "/");
        if (!string.IsNullOrWhiteSpace(ha.Token))
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ha.Token);
        }

        return client;
    }

    private static async Task<JsonElement> GetStateAsync(HttpClient client, string entity, CancellationToken cancellationToken)
    {
        return await client.GetFromJsonAsync<JsonElement>($"api/states/{Uri.EscapeDataString(entity)}", cancellationToken);
    }

    private async Task<HeroMetric?> FetchHeroAsync(HomeAssistantOptions ha, HeroMetricOptions hero, DateTimeOffset now, TimeZoneInfo zone, CancellationToken cancellationToken)
    {
        using var client = CreateHomeAssistantClient(ha);
        var state = await GetStateAsync(client, hero.Entity, cancellationToken);
        if (!TryParseNumber(state.GetProperty("state").GetString(), out var current))
        {
            return null;
        }

        var days = Math.Clamp(hero.Days, 1, 14);
        var todayStartLocal = TimeZoneInfo.ConvertTime(now, zone).Date;
        var start = new DateTimeOffset(todayStartLocal.AddDays(-(days - 1)), zone.GetUtcOffset(todayStartLocal.AddDays(-(days - 1))));
        var url = $"api/history/period/{Uri.EscapeDataString(start.UtcDateTime.ToString("o", CultureInfo.InvariantCulture))}"
            + $"?filter_entity_id={Uri.EscapeDataString(hero.Entity)}"
            + $"&end_time={Uri.EscapeDataString(now.UtcDateTime.ToString("o", CultureInfo.InvariantCulture))}"
            + "&minimal_response&no_attributes";

        var history = await client.GetFromJsonAsync<JsonElement>(url, cancellationToken);
        var points = new List<(DateTimeOffset At, double Value)>();
        if (history.ValueKind == JsonValueKind.Array && history.GetArrayLength() > 0)
        {
            foreach (var item in history[0].EnumerateArray())
            {
                if (item.TryGetProperty("state", out var s)
                    && TryParseNumber(s.GetString(), out var v)
                    && item.TryGetProperty("last_changed", out var changed)
                    && DateTimeOffset.TryParse(changed.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at))
                {
                    points.Add((at, v));
                }
            }
        }

        var trend = points.Where(p => p.At >= now.AddHours(-24)).Select(p => p.Value).Append(current).ToList();
        var daily = DashboardMath.AggregateDaily(points, zone, DateOnly.FromDateTime(todayStartLocal), days, hero.Aggregate);

        var unit = hero.Unit.Trim().ToLowerInvariant();
        var (isDuration, factor) = unit switch
        {
            "s" or "sec" or "seconds" => (true, 1.0 / 60),
            "min" or "minutes" => (true, 1.0),
            "h" or "hours" => (true, 60.0),
            _ => (false, 1.0),
        };

        return new HeroMetric(
            Label: string.IsNullOrWhiteSpace(hero.Label) ? FriendlyName(state, hero.Entity) : hero.Label,
            Value: current * factor,
            IsDuration: isDuration,
            Unit: isDuration ? "min" : UnitOf(state),
            Trend: DashboardMath.Downsample(trend.Select(v => v * factor).ToList(), 96),
            Daily: daily.Select(d => d with { Value = d.Value * factor }).ToList(),
            Aggregate: hero.Aggregate
        );
    }

    private async Task<WeatherInfo?> FetchWeatherAsync(HomeAssistantOptions ha, string entity, TimeZoneInfo zone, CancellationToken cancellationToken)
    {
        using var client = CreateHomeAssistantClient(ha);
        var state = await GetStateAsync(client, entity, cancellationToken);
        var attributes = state.GetProperty("attributes");
        var unit = attributes.TryGetProperty("temperature_unit", out var u) ? u.GetString() ?? "°" : "°";

        var forecast = new List<ForecastDay>();
        try
        {
            using var body = JsonContent.Create(new { entity_id = entity, type = "daily" });
            using var response = await client.PostAsync("api/services/weather/get_forecasts?return_response", body, cancellationToken);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
            if (json.TryGetProperty("service_response", out var serviceResponse)
                && serviceResponse.TryGetProperty(entity, out var entityResponse)
                && entityResponse.TryGetProperty("forecast", out var items))
            {
                forecast.AddRange(ParseForecast(items, zone));
            }
        }
        catch (HttpRequestException)
        {
            // Older Home Assistant: forecast lives in the state attributes.
            if (attributes.TryGetProperty("forecast", out var items) && items.ValueKind == JsonValueKind.Array)
            {
                forecast.AddRange(ParseForecast(items, zone));
            }
        }

        var today = forecast.FirstOrDefault();
        return new WeatherInfo(
            Condition: state.GetProperty("state").GetString() ?? "unknown",
            Location: FriendlyName(state, entity),
            Temperature: ReadDouble(attributes, "temperature"),
            High: today?.High,
            Low: today?.Low,
            Unit: unit,
            Forecast: forecast
        );
    }

    private static IEnumerable<ForecastDay> ParseForecast(JsonElement items, TimeZoneInfo zone)
    {
        foreach (var item in items.EnumerateArray())
        {
            if (!item.TryGetProperty("datetime", out var when)
                || !DateTimeOffset.TryParse(when.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at))
            {
                continue;
            }

            yield return new ForecastDay(
                DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime),
                item.TryGetProperty("condition", out var c) ? c.GetString() ?? "" : "",
                ReadDouble(item, "temperature"),
                ReadDouble(item, "templow"),
                ReadDouble(item, "precipitation"));
        }
    }

    private async Task<IReadOnlyList<SensorReading>?> FetchSensorsAsync(HomeAssistantOptions ha, CancellationToken cancellationToken)
    {
        using var client = CreateHomeAssistantClient(ha);
        var readings = new List<SensorReading>();
        foreach (var sensor in ha.Sensors.Where(s => !string.IsNullOrWhiteSpace(s.Entity)))
        {
            try
            {
                var state = await GetStateAsync(client, sensor.Entity, cancellationToken);
                var raw = state.GetProperty("state").GetString() ?? "";
                var unit = UnitOf(state);
                var value = TryParseNumber(raw, out var number)
                    ? number.ToString("0.#", CultureInfo.InvariantCulture) + (string.IsNullOrEmpty(unit) ? "" : unit == "%" ? "%" : " " + unit)
                    : raw is "unavailable" or "unknown" ? "—" : raw;
                readings.Add(new SensorReading(string.IsNullOrWhiteSpace(sensor.Label) ? FriendlyName(state, sensor.Entity) : sensor.Label, value, sensor.Icon));
            }
            catch (HttpRequestException ex)
            {
                m_logger.LogWarning("Dashboard: could not load sensor {Entity}: {Message}", sensor.Entity, ex.Message);
                readings.Add(new SensorReading(string.IsNullOrWhiteSpace(sensor.Label) ? sensor.Entity : sensor.Label, "—", sensor.Icon));
            }
        }

        return readings;
    }

    private async Task<ActivityInfo?> FetchActivityAsync(HomeAssistantOptions ha, CancellationToken cancellationToken)
    {
        using var client = CreateHomeAssistantClient(ha);
        var state = await GetStateAsync(client, ha.ActivityEntity!, cancellationToken);
        return DateTimeOffset.TryParse(state.GetProperty("last_changed").GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var changed)
            ? new ActivityInfo(ha.ActivityLabel, changed)
            : null;
    }

    // ---- Schnorbit services ----

    private async Task<PackStats?> FetchPackAsync(string baseUrl, CancellationToken cancellationToken)
    {
        var client = m_httpClientFactory.CreateClient(HttpClientName);
        var root = baseUrl.TrimEnd('/');
        var libraries = await client.GetFromJsonAsync<JsonElement>($"{root}/metrics/pets-per-library", cancellationToken);
        int detected = 0, identified = 0;
        foreach (var library in libraries.GetProperty("libraries").EnumerateArray())
        {
            detected += library.GetProperty("dogs_detected").GetInt32() + library.GetProperty("cats_detected").GetInt32();
            identified += library.GetProperty("dogs_identified").GetInt32() + library.GetProperty("cats_identified").GetInt32();
        }

        var pets = new List<PetCount>();
        try
        {
            var friends = await client.GetFromJsonAsync<JsonElement>($"{root}/metrics/friends-in-frame", cancellationToken);
            foreach (var node in friends.GetProperty("nodes").EnumerateArray())
            {
                pets.Add(new PetCount(
                    node.GetProperty("name").GetString() ?? "?",
                    node.GetProperty("species").GetString() ?? "dog",
                    node.GetProperty("image_count").GetInt32()));
            }
        }
        catch (HttpRequestException ex)
        {
            m_logger.LogWarning("Dashboard: could not load pet counts: {Message}", ex.Message);
        }

        return new PackStats(detected, identified, pets.OrderByDescending(p => p.Photos).Take(5).ToList());
    }

    private async Task<IReadOnlyList<ScoreRow>?> FetchScoresAsync(string baseUrl, CancellationToken cancellationToken)
    {
        var client = m_httpClientFactory.CreateClient(HttpClientName);
        var top = await client.GetFromJsonAsync<JsonElement>($"{baseUrl.TrimEnd('/')}/api/scores/top", cancellationToken);
        if (!top.TryGetProperty("week", out var week))
        {
            return [];
        }

        return week.EnumerateArray()
            .Select(e => new ScoreRow(e.GetProperty("name").GetString() ?? "?", e.GetProperty("score").GetInt32()))
            .Take(3)
            .ToList();
    }

    private async Task<IReadOnlyList<ServiceStatus>> CheckServicesAsync(List<ServiceCheck> checks, CancellationToken cancellationToken)
    {
        if (checks.Count == 0)
        {
            return [];
        }

        var client = m_httpClientFactory.CreateClient(HttpClientName);
        var tasks = checks.Where(c => !string.IsNullOrWhiteSpace(c.Url)).Select(async check =>
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(s_serviceCheckTimeout);
            var stopwatch = Stopwatch.StartNew();
            try
            {
                using var response = await client.GetAsync(check.Url, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                return new ServiceStatus(check.Name, response.IsSuccessStatusCode, (int)stopwatch.ElapsedMilliseconds);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
            {
                return new ServiceStatus(check.Name, false, null);
            }
        });

        return await Task.WhenAll(tasks);
    }

    // ---- Helpers ----

    private static string FriendlyName(JsonElement state, string fallback)
    {
        return state.TryGetProperty("attributes", out var attributes)
            && attributes.TryGetProperty("friendly_name", out var name)
            && name.GetString() is { Length: > 0 } friendly
            ? friendly
            : fallback;
    }

    private static string? UnitOf(JsonElement state)
    {
        return state.TryGetProperty("attributes", out var attributes)
            && attributes.TryGetProperty("unit_of_measurement", out var unit)
            ? unit.GetString()
            : null;
    }

    private static double? ReadDouble(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;
    }

    private static bool TryParseNumber(string? text, out double value)
    {
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);
    }

    public static TimeZoneInfo ResolveTimeZone(string? id)
    {
        if (!string.IsNullOrWhiteSpace(id) && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone))
        {
            return zone;
        }

        return TimeZoneInfo.Local;
    }
}
