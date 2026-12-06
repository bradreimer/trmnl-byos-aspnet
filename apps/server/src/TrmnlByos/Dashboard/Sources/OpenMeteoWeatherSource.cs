// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;

namespace TrmnlByos.Dashboard.Sources;

/// <summary>
/// Fills <see cref="DashboardData.Weather"/> and <see cref="DashboardData.Places"/> from
/// Open-Meteo: free, no key, and no Home Assistant needed. The home location and each place are
/// fetched in parallel; if one call fails, the whole source fails and every weather card shows its
/// hint. See ADR-008 and docs/specs/dashboards.md.
/// </summary>
public sealed class OpenMeteoWeatherSource(IHttpClientFactory httpClientFactory) : IDashboardSource
{
    public string Name => "open-meteo";

    public bool IsEnabled(DashboardOptions options) => options.Weather.IsConfigured || options.Weather.Places.Count > 0;

    public async Task<Func<DashboardData, DashboardData>> FetchAsync(SourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var weather = context.Options.Weather;
        using var client = httpClientFactory.CreateClient(DashboardService.HttpClientName);

        async Task<WeatherInfo> FetchOne(double? latitude, double? longitude, string name)
        {
            var json = await client.GetFromJsonAsync<JsonElement>(RequestUri(weather, latitude, longitude), cancellationToken).ConfigureAwait(false);
            return Parse(json, name);
        }

        var home = weather.IsConfigured ? FetchOne(weather.Latitude, weather.Longitude, weather.Name) : null;
        var places = weather.Places.Select(p => FetchOne(p.Latitude, p.Longitude, string.IsNullOrWhiteSpace(p.Name) ? p.Id : p.Name)).ToList();
        await Task.WhenAll(home is null ? places : places.Append(home)).ConfigureAwait(false);

        var info = home is null ? null : await home.ConfigureAwait(false);
        var byId = new Dictionary<string, WeatherInfo>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < places.Count; i++)
        {
            byId[weather.Places[i].Id] = await places[i].ConfigureAwait(false);
        }

        return data => data with { Weather = info, Places = byId };
    }

    /// <summary>The forecast request for the home location.</summary>
    public static Uri RequestUri(WeatherOptions weather)
    {
        ArgumentNullException.ThrowIfNull(weather);
        return RequestUri(weather, weather.Latitude, weather.Longitude);
    }

    /// <summary>The forecast request: current conditions and six days, in the location's own time zone.</summary>
    public static Uri RequestUri(WeatherOptions weather, double? latitude, double? longitude)
    {
        ArgumentNullException.ThrowIfNull(weather);
        var lat = latitude?.ToString("0.####", CultureInfo.InvariantCulture);
        var lon = longitude?.ToString("0.####", CultureInfo.InvariantCulture);
        var query = $"v1/forecast?latitude={lat}&longitude={lon}"
            + "&current=temperature_2m,weather_code,is_day"
            + "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_sum"
            + $"&temperature_unit={weather.TemperatureUnit}&timezone=auto&forecast_days=6";
        return new Uri(weather.BaseUrl, query);
    }

    /// <summary>Turns an Open-Meteo forecast response into <see cref="WeatherInfo"/>. Pure.</summary>
    public static WeatherInfo Parse(JsonElement json, string location)
    {
        var current = json.GetProperty("current");
        var isDay = !current.TryGetProperty("is_day", out var day) || day.GetInt32() == 1;
        var unit = json.TryGetProperty("current_units", out var units) && units.TryGetProperty("temperature_2m", out var u)
            ? u.GetString() ?? "°"
            : "°";

        var forecast = new List<ForecastDay>();
        if (json.TryGetProperty("daily", out var daily))
        {
            var times = daily.GetProperty("time");
            for (var i = 0; i < times.GetArrayLength(); i++)
            {
                if (!DateOnly.TryParse(times[i].GetString(), CultureInfo.InvariantCulture, out var date))
                {
                    continue;
                }

                var code = Number(daily, "weather_code", i);
                forecast.Add(new ForecastDay(
                    date,
                    code is null ? "" : WeatherCodes.ToCondition((int)code),
                    Number(daily, "temperature_2m_max", i),
                    Number(daily, "temperature_2m_min", i),
                    Number(daily, "precipitation_sum", i)));
            }
        }

        var today = forecast.FirstOrDefault();
        var currentCode = current.TryGetProperty("weather_code", out var c) && c.ValueKind == JsonValueKind.Number ? c.GetInt32() : 3;
        return new WeatherInfo(
            Condition: WeatherCodes.ToCondition(currentCode, isDay),
            Location: location,
            Temperature: current.TryGetProperty("temperature_2m", out var t) && t.ValueKind == JsonValueKind.Number ? t.GetDouble() : null,
            High: today?.High,
            Low: today?.Low,
            Unit: unit,
            Forecast: forecast);
    }

    private static double? Number(JsonElement daily, string name, int index) =>
        daily.TryGetProperty(name, out var values) && index < values.GetArrayLength() && values[index].ValueKind == JsonValueKind.Number
            ? values[index].GetDouble()
            : null;
}
