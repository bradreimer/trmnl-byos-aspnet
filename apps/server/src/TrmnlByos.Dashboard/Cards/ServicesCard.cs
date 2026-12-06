// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using SkiaSharp;
using TrmnlByos.Dashboard.Drawing;

namespace TrmnlByos.Dashboard.Cards;

/// <summary>Health checks on the home lab. A service that is down is drawn first, as a solid black band. Option: the title; "Services" when empty.</summary>
public sealed class ServicesCard : IDashboardCard
{
    /// <inheritdoc/>
    public string Id => "services";

    /// <inheritdoc/>
    public void Draw(CardContext context)
    {
        var (canvas, card) = (context.Canvas, context.Bounds);
        Chrome.Frame(canvas, card);
        var services = context.Data.Services;
        var right = services is { Count: > 0 } ? $"{services.Count(s => s.IsUp)} of {services.Count} up" : null;
        var title = string.IsNullOrWhiteSpace(context.Option) ? "Services" : context.Option;
        Chrome.Title(canvas, card, title, right: right);

        if (services is null || services.Count == 0)
        {
            Chrome.Hint(canvas, "Add checks under Dashboard:Services", card.Left + Chrome.Padding, card.Top + 64, card.Width - 36);
            return;
        }

        using var divider = Icons.Stroke(Icons.Black, 1);
        canvas.DrawLine(card.Left + 14, card.Top + 46, card.Right - 14, card.Top + 46, divider);

        using var rowFont = Typography.Regular(17);
        using var valueFont = Typography.SemiBold(15);
        using var black = Icons.Fill(Icons.Black);
        using var white = Icons.Fill(Icons.White);
        using var downStroke = Icons.Stroke(Icons.White, 2);
        var rowHeight = Math.Min(40f, (card.Height - 60) / services.Count);
        var y = card.Top + 52;
        foreach (var service in services.OrderBy(s => s.IsUp).Take((int)((card.Height - 60) / rowHeight)))
        {
            var cy = y + (rowHeight / 2);
            var text = black;
            if (service.IsUp)
            {
                canvas.DrawCircle(card.Left + 28, cy, 7, black);
            }
            else
            {
                canvas.DrawRoundRect(new SKRect(card.Left + 8, y + 2, card.Right - 8, y + rowHeight - 2), 8, 8, black);
                canvas.DrawCircle(card.Left + 28, cy, 7, downStroke);
                canvas.DrawLine(card.Left + 23, cy - 5, card.Left + 33, cy + 5, downStroke);
                text = white;
            }

            canvas.DrawText(Typography.Ellipsize(service.Name, rowFont, card.Width - 150), card.Left + 46, cy + 6, SKTextAlign.Left, rowFont, text);
            canvas.DrawText(service.IsUp ? $"{service.LatencyMs} ms" : "DOWN", card.Right - 18, cy + 6, SKTextAlign.Right, valueFont, text);
            y += rowHeight;
        }
    }
}
