// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Globalization;
using SkiaSharp;
using TrmnlByos.Dashboard.Drawing;

namespace TrmnlByos.Dashboard.Cards;

/// <summary>This week's top 3 Floppy Schnauzer scores, and a fresh pushed note.</summary>
public sealed class ScoresCard : IDashboardCard
{
    /// <inheritdoc/>
    public string Id => "scores";

    /// <inheritdoc/>
    public string Description => "This week's top 3 Floppy Schnauzer scores, and a fresh pushed note.";

    /// <inheritdoc/>
    public void Draw(CardContext context)
    {
        var (canvas, card) = (context.Canvas, context.Bounds);
        Chrome.Frame(canvas, card);
        Chrome.Title(canvas, card, "Floppy Schnauzer · this week");
        var scores = context.Data.WeeklyScores;
        var y = card.Top + 48;
        if (scores is null)
        {
            Chrome.Hint(canvas, "Set Dashboard:FloppySchnauzerUrl", card.Left + Chrome.Padding, y + 24, card.Width - 36);
        }
        else if (scores.Count == 0)
        {
            Chrome.Hint(canvas, "No scores yet this week. Go flap!", card.Left + Chrome.Padding, y + 24, card.Width - 36);
        }
        else
        {
            using var rankFont = Typography.Bold(16);
            using var nameFont = Typography.Regular(18);
            using var scoreFont = Typography.Bold(22);
            using var black = Icons.Fill(Icons.Black);
            using var white = Icons.Fill(Icons.White);
            for (var i = 0; i < Math.Min(3, scores.Count); i++)
            {
                var cy = y + 16 + (i * 30);
                canvas.DrawCircle(card.Left + 30, cy - 6, 12, black);
                canvas.DrawText((i + 1).ToString(CultureInfo.InvariantCulture), card.Left + 30, cy, SKTextAlign.Center, rankFont, white);
                canvas.DrawText(Typography.Ellipsize(scores[i].Name, nameFont, card.Width - 140), card.Left + 52, cy, SKTextAlign.Left, nameFont, black);
                canvas.DrawText(scores[i].Score.ToString(CultureInfo.InvariantCulture), card.Right - Chrome.Padding, cy + 2, SKTextAlign.Right, scoreFont, black);
            }
        }

        Chrome.Note(canvas, card, context.Data.Note, context.Render.Now, withTitle: true);
    }
}
