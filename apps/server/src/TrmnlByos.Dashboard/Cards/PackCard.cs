// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Globalization;
using SkiaSharp;
using TrmnlByos.Dashboard.Drawing;

namespace TrmnlByos.Dashboard.Cards;

/// <summary>Named pets from immich-dog-tagger, as bars of their photo counts.</summary>
public sealed class PackCard : IDashboardCard
{
    /// <inheritdoc/>
    public string Id => "pack";

    /// <inheritdoc/>
    public string Description => "The top 5 named pets from immich-dog-tagger, by photo count.";

    /// <inheritdoc/>
    public void Draw(CardContext context)
    {
        var (canvas, card) = (context.Canvas, context.Bounds);
        Chrome.Frame(canvas, card);
        var pack = context.Data.Pack;
        string? right = null;
        if (pack is not null)
        {
            var percent = pack.Detected == 0 ? 0 : (int)Math.Round(100.0 * pack.Identified / pack.Detected);
            right = string.Create(CultureInfo.InvariantCulture, $"{pack.Identified:N0} of {pack.Detected:N0} named ({percent}%)");
        }

        Chrome.Title(canvas, card, "The pack", glyph: "paw", right: right);
        if (pack is null)
        {
            Chrome.Hint(canvas, "Set Dashboard:DogTaggerUrl", card.Left + Chrome.Padding, card.Top + 64, card.Width - 36);
            return;
        }

        if (pack.TopPets.Count == 0)
        {
            Chrome.Hint(canvas, "No named pets yet", card.Left + Chrome.Padding, card.Top + 70, card.Width - 36);
            return;
        }

        using var nameFont = Typography.SemiBold(16);
        using var valueFont = Typography.Regular(15);
        using var black = Icons.Fill(Icons.Black);
        using var barFill = Icons.Fill(Icons.Mid);
        using var barStroke = Icons.Stroke(Icons.Black, 2);
        var maxPhotos = Math.Max(1, pack.TopPets.Max(p => p.Photos));
        const float nameWidth = 96;
        const float valueWidth = 64;
        var barLeft = card.Left + Chrome.Padding + nameWidth;
        var barRight = card.Right - Chrome.Padding - valueWidth;
        var rowHeight = (card.Height - 60) / 5;
        var y = card.Top + 52;
        foreach (var pet in pack.TopPets.Take(5))
        {
            var cy = y + (rowHeight / 2);
            canvas.DrawText(Typography.Ellipsize(pet.Name, nameFont, nameWidth - 8), card.Left + Chrome.Padding, cy + 6, SKTextAlign.Left, nameFont, black);
            var bar = SKRect.Create(barLeft, cy - 10, Math.Max(4, (barRight - barLeft) * pet.Photos / maxPhotos), 20);
            canvas.DrawRoundRect(bar, 4, 4, barFill);
            canvas.DrawRoundRect(bar, 4, 4, barStroke);
            canvas.DrawText(pet.Photos.ToString("N0", CultureInfo.InvariantCulture), card.Right - Chrome.Padding, cy + 6, SKTextAlign.Right, valueFont, black);
            y += rowHeight;
        }
    }
}
