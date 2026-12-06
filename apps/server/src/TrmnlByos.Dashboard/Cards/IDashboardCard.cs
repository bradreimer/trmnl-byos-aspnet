// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using SkiaSharp;

namespace TrmnlByos.Dashboard.Cards;

/// <summary>
/// A card is a plug-in module: one pure draw function over the dashboard data. It reads only
/// <see cref="CardContext.Data"/>, draws only inside <see cref="CardContext.Bounds"/>, and joins
/// the rest of the app through one line in <see cref="CardRegistry"/> (ADR-005).
/// </summary>
public interface IDashboardCard
{
    /// <summary>The ID a layout slot names, such as <c>weather</c>.</summary>
    string Id { get; }

    /// <summary>One line for the docs and the landing page.</summary>
    string Description { get; }

    /// <summary>Draws the card. Must not throw for missing data; it draws a hint instead.</summary>
    void Draw(CardContext context);
}

/// <summary>Everything a card may use while it draws.</summary>
/// <param name="Option">The slot's option, such as a metric ID. Each card documents what it accepts.</param>
public sealed record CardContext(SKCanvas Canvas, SKRect Bounds, DashboardData Data, RenderContext Render, string? Option);
