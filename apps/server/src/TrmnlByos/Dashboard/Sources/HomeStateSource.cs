// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Globalization;

namespace TrmnlByos.Dashboard.Sources;

/// <summary>Fills <see cref="DashboardData.Home"/>: sensor rows and the last activity, from Home Assistant.</summary>
public sealed class HomeStateSource(HomeAssistantClient homeAssistant, ILogger<HomeStateSource> logger) : IDashboardSource
{
    public string Name => "home assistant";

    public bool IsEnabled(DashboardOptions options) =>
        options.HomeAssistant.IsConfigured
        && (options.HomeAssistant.Sensors.Count > 0 || !string.IsNullOrWhiteSpace(options.HomeAssistant.ActivityEntity));

    public async Task<Func<DashboardData, DashboardData>> FetchAsync(SourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var ha = context.Options.HomeAssistant;

        var readings = new List<SensorReading>();
        foreach (var sensor in ha.Sensors.Where(s => !string.IsNullOrWhiteSpace(s.Entity)))
        {
            try
            {
                var state = await homeAssistant.GetStateAsync(ha, sensor.Entity, cancellationToken).ConfigureAwait(false);
                var label = string.IsNullOrWhiteSpace(sensor.Label) ? HomeAssistantClient.FriendlyName(state, sensor.Entity) : sensor.Label;
                readings.Add(new SensorReading(label, Format(state), sensor.Icon));
            }
            catch (HttpRequestException ex)
            {
                // One missing sensor shows a dash; the others still show.
                logger.LogWarning("Dashboard: could not load sensor {Entity}: {Message}", sensor.Entity, ex.Message);
                readings.Add(new SensorReading(string.IsNullOrWhiteSpace(sensor.Label) ? sensor.Entity : sensor.Label, "—", sensor.Icon));
            }
        }

        ActivityInfo? activity = null;
        if (!string.IsNullOrWhiteSpace(ha.ActivityEntity))
        {
            var state = await homeAssistant.GetStateAsync(ha, ha.ActivityEntity, cancellationToken).ConfigureAwait(false);
            if (DateTimeOffset.TryParse(state.GetProperty("last_changed").GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var changed))
            {
                activity = new ActivityInfo(ha.ActivityLabel, changed);
            }
        }

        var home = new HomeState(readings, activity);
        return data => data with { Home = home };
    }

    private static string Format(System.Text.Json.JsonElement state)
    {
        var raw = state.GetProperty("state").GetString() ?? "";
        if (HomeAssistantClient.NumericState(state) is not { } number)
        {
            return raw is "unavailable" or "unknown" ? "—" : raw;
        }

        var unit = HomeAssistantClient.Unit(state);
        var text = number.ToString("0.#", CultureInfo.InvariantCulture);
        return string.IsNullOrEmpty(unit) ? text : unit == "%" ? text + "%" : $"{text} {unit}";
    }
}
