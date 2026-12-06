// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Globalization;
using System.Text.Json;

namespace TrmnlByos.Dashboard.Sources;

/// <summary>
/// Fills <see cref="DashboardData.Countdown"/> from Home Assistant: the date in
/// <c>Dashboard:Countdown:Entity</c>, and the start in <c>StartEntity</c> when it's set. A target
/// entity whose state isn't a date fails the source, so the card shows its hint; a start that isn't
/// a date only hides the progress bar.
/// </summary>
public sealed class CountdownSource(HomeAssistantClient homeAssistant) : IDashboardSource
{
    public string Name => "countdown";

    public bool IsEnabled(DashboardOptions options) => options.HomeAssistant.IsConfigured && options.Countdown.IsConfigured;

    public async Task<Func<DashboardData, DashboardData>> FetchAsync(SourceContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var (ha, settings) = (context.Options.HomeAssistant, context.Options.Countdown);

        var target = await homeAssistant.GetStateAsync(ha, settings.Entity!, cancellationToken).ConfigureAwait(false);
        var date = DateState(target) ?? throw new FormatException($"{settings.Entity} is \"{target.GetProperty("state").GetString()}\", not a date.");

        DateOnly? start = null;
        if (!string.IsNullOrWhiteSpace(settings.StartEntity))
        {
            start = DateState(await homeAssistant.GetStateAsync(ha, settings.StartEntity, cancellationToken).ConfigureAwait(false));
        }

        var countdown = new CountdownInfo(settings.Title, date, start);
        return data => data with { Countdown = countdown };
    }

    /// <summary>
    /// The entity's state as a date: <c>2027-03-15</c> from an <c>input_datetime</c> with a date
    /// only, or the date part of <c>2027-03-15 09:00:00</c>. Null for anything else.
    /// </summary>
    public static DateOnly? DateState(JsonElement state)
    {
        var text = state.GetProperty("state").GetString();
        if (text is null || text.Length < 10)
        {
            return null;
        }

        return DateOnly.TryParseExact(text[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
    }
}
