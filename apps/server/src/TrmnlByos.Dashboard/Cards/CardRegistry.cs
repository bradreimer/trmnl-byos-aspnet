// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

namespace TrmnlByos.Dashboard.Cards;

/// <summary>
/// The explicit list of cards. Adding a card is one class and one line here; removing one is the
/// reverse. Nothing else refers to a card's class.
/// </summary>
public static class CardRegistry
{
    /// <summary>Every card, in the order the docs list them.</summary>
    public static readonly IReadOnlyList<IDashboardCard> All =
    [
        new MetricCard(),
        new MetricBarsCard(),
        new WeatherCard(),
        new HomeCard(),
        new ServicesCard(),
        new PackCard(),
        new ScoresCard(),
        new CountdownCard(),
        new SetupCard(),
    ];

    /// <summary>Returns the card with this ID, or null.</summary>
    public static IDashboardCard? Find(string id) =>
        All.FirstOrDefault(card => string.Equals(card.Id, id, StringComparison.OrdinalIgnoreCase));
}
