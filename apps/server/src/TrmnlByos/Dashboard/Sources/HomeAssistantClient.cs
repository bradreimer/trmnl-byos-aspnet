// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace TrmnlByos.Dashboard.Sources;

/// <summary>Reads entity states from the Home Assistant REST API.</summary>
public sealed class HomeAssistantClient(IHttpClientFactory httpClientFactory)
{
    /// <summary>Returns the state object of one entity: <c>state</c>, <c>attributes</c>, <c>last_changed</c>.</summary>
    public async Task<JsonElement> GetStateAsync(HomeAssistantOptions options, string entity, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        using var client = httpClientFactory.CreateClient(DashboardService.HttpClientName);
        client.BaseAddress = new Uri(options.BaseUrl!.TrimEnd('/') + "/");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.Token);
        return await client.GetFromJsonAsync<JsonElement>(new Uri($"api/states/{Uri.EscapeDataString(entity)}", UriKind.Relative), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The state as a number, or null when it isn't one (such as <c>unavailable</c>).</summary>
    public static double? NumericState(JsonElement state) =>
        double.TryParse(state.GetProperty("state").GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value)
            ? value
            : null;

    /// <summary>
    /// When the entity's last event happened. A sensor with <c>device_class: timestamp</c> (such as
    /// Ring's last activity) holds the event time in its state; its <c>last_changed</c> also moves
    /// when the state blips through <c>unknown</c>, so it isn't used. For such a sensor, a state that
    /// isn't a time gives null. Any other entity, such as a binary sensor, uses <c>last_changed</c>.
    /// </summary>
    public static DateTimeOffset? ActivityTime(JsonElement state)
    {
        var isTimestamp = state.TryGetProperty("attributes", out var attributes)
            && attributes.TryGetProperty("device_class", out var deviceClass)
            && deviceClass.ValueKind == JsonValueKind.String
            && deviceClass.GetString() == "timestamp";
        var text = isTimestamp
            ? state.GetProperty("state").GetString()
            : state.TryGetProperty("last_changed", out var changed) ? changed.GetString() : null;
        return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at) ? at : null;
    }

    public static string FriendlyName(JsonElement state, string fallback) =>
        state.TryGetProperty("attributes", out var attributes)
        && attributes.TryGetProperty("friendly_name", out var name)
        && name.GetString() is { Length: > 0 } friendly
            ? friendly
            : fallback;

    public static string? Unit(JsonElement state) =>
        state.TryGetProperty("attributes", out var attributes) && attributes.TryGetProperty("unit_of_measurement", out var unit)
            ? unit.GetString()
            : null;
}
