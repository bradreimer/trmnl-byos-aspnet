// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using SkiaSharp;
using TrmnlByos.Dashboard.Drawing;

namespace TrmnlByos.Dashboard.Cards;

/// <summary>Home sensor rows, the last activity, and a fresh pushed note.</summary>
public sealed class HomeCard : IDashboardCard
{
    private const float RowHeight = 28;

    /// <inheritdoc/>
    public string Id => "home";

    /// <inheritdoc/>
    public string Description => "Home sensor rows, the last front-door activity, and a fresh pushed note.";

    /// <inheritdoc/>
    public void Draw(CardContext context)
    {
        var (canvas, card) = (context.Canvas, context.Bounds);
        Chrome.Frame(canvas, card);
        Chrome.Title(canvas, card, "Home", glyph: "house", size: 18);
        var home = context.Data.Home;
        using var rowFont = Typography.Regular(16);
        using var valueFont = Typography.SemiBold(16);
        using var black = Icons.Fill(Icons.Black);

        var y = card.Top + 40;
        if (home is null)
        {
            Chrome.Hint(canvas, "Set Dashboard:HomeAssistant", card.Left + Chrome.Padding, y + 20, card.Width - 36);
        }
        else
        {
            var noteSpace = context.Data.Note is null ? 0 : 24;
            var maxRows = (int)((card.Bottom - y - noteSpace - 6) / RowHeight);
            var rows = home.Sensors.Select(s => (s.Icon, s.Label, s.Value)).ToList();
            if (home.Activity is { } activity)
            {
                rows.Add(("door", activity.Label, DashboardMath.FormatAgo(activity.LastChanged, context.Render.Now)));
            }

            foreach (var (icon, label, value) in rows.Take(maxRows))
            {
                Icons.Glyph(canvas, icon, card.Left + 26, y + (RowHeight / 2), 18);
                canvas.DrawText(Typography.Ellipsize(label, rowFont, card.Width * 0.5f), card.Left + 44, y + 19, SKTextAlign.Left, rowFont, black);
                canvas.DrawText(value, card.Right - 16, y + 19, SKTextAlign.Right, valueFont, black);
                y += RowHeight;
            }
        }

        Chrome.Note(canvas, card, context.Data.Note, context.Render.Now, withTitle: false);
    }
}
