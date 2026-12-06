// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using TrmnlByos.Dashboard.Cards;

namespace TrmnlByos.Dashboard;

/// <summary>A layout is data: named slots, each a rectangle in pixels and a card ID.</summary>
public sealed record DashboardLayout(string Id, IReadOnlyList<LayoutSlot> Slots);

/// <summary>One card on the screen. X and Y are measured from the top left of the 800 × 480 image.</summary>
/// <param name="Option">Passed to the card, such as the metric ID for <c>metric</c> and <c>metric-bars</c>.</param>
public sealed record LayoutSlot(string Card, float X, float Y, float Width, float Height, string? Option = null);

/// <summary>The layouts that ship with the server, and the rules every layout must meet.</summary>
public static class Layouts
{
    /// <summary>The header bar's height. Slots start below it.</summary>
    public const float HeaderHeight = 34;

    /// <summary>The phone-dashboard look: a hero metric, its bars, the weather, and the home card.</summary>
    public static readonly DashboardLayout Home = new("home",
    [
        new("metric", 10, 44, 470, 150),
        new("metric-bars", 10, 204, 470, 266),
        new("weather", 490, 44, 300, 230),
        new("home", 490, 284, 300, 186),
    ]);

    /// <summary>Schnorbit at a glance: service health, the pack, and this week's scores.</summary>
    public static readonly DashboardLayout Schnorbit = new("schnorbit",
    [
        new("services", 10, 44, 370, 426),
        new("pack", 390, 44, 400, 250),
        new("scores", 390, 304, 400, 166),
    ]);

    /// <summary>What a device shows until it's mapped to a layout. It isn't one of the built-in layouts.</summary>
    public static readonly DashboardLayout Setup = new("setup", [new("setup", 10, 44, 780, 426)]);

    /// <summary>The built-in layouts.</summary>
    public static readonly IReadOnlyList<DashboardLayout> BuiltIn = [Home, Schnorbit];

    /// <summary>Returns the problems with a layout, or an empty list when it's valid.</summary>
    public static IReadOnlyList<string> Validate(DashboardLayout layout)
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(layout.Id))
        {
            problems.Add("a layout needs an Id");
        }

        if (layout.Slots.Count == 0)
        {
            problems.Add($"layout \"{layout.Id}\" has no slots");
        }

        for (var i = 0; i < layout.Slots.Count; i++)
        {
            var slot = layout.Slots[i];
            var where = $"layout \"{layout.Id}\" slot {i}";
            if (CardRegistry.Find(slot.Card) is null)
            {
                problems.Add($"{where} names card \"{slot.Card}\", which doesn't exist. Cards: {string.Join(", ", CardRegistry.All.Select(c => c.Id))}");
            }

            if (slot.Width < 60 || slot.Height < 60)
            {
                problems.Add($"{where} is smaller than 60 × 60 pixels");
            }

            if (slot.X < 0 || slot.Y < HeaderHeight || slot.X + slot.Width > DashboardRenderer.Width || slot.Y + slot.Height > DashboardRenderer.Height)
            {
                problems.Add($"{where} must fit between y = {HeaderHeight} and the edges of the {DashboardRenderer.Width} × {DashboardRenderer.Height} image");
            }
        }

        return problems;
    }
}
