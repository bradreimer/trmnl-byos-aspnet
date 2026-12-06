// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Globalization;
using SkiaSharp;

namespace TrmnlByos.Dashboard.Drawing;

/// <summary>The parts every card shares: the rounded frame, the title row, and hint text.</summary>
internal static class Chrome
{
    public const float Border = 2;
    public const float Radius = 14;
    public const float Padding = 18;

    /// <summary>Draws the white card with a black rounded border.</summary>
    public static void Frame(SKCanvas canvas, SKRect rect)
    {
        using var fill = Icons.Fill(Icons.White);
        using var stroke = Icons.Stroke(Icons.Black, Border);
        var inset = new SKRect(rect.Left + Border / 2, rect.Top + Border / 2, rect.Right - Border / 2, rect.Bottom - Border / 2);
        canvas.DrawRoundRect(inset, Radius, Radius, fill);
        canvas.DrawRoundRect(inset, Radius, Radius, stroke);
    }

    /// <summary>Draws a title at the top left, with an optional glyph before it and text at the right.</summary>
    public static void Title(SKCanvas canvas, SKRect rect, string title, string? glyph = null, string? right = null, float size = 20)
    {
        using var font = Typography.SemiBold(size);
        using var black = Icons.Fill(Icons.Black);
        var x = rect.Left + Padding;
        if (glyph is not null)
        {
            Icons.Glyph(canvas, glyph, x + 9, rect.Top + 25, 22);
            x += 28;
        }

        if (right is not null)
        {
            using var rightFont = Typography.Regular(15);
            canvas.DrawText(right, rect.Right - Padding, rect.Top + 32, SKTextAlign.Right, rightFont, black);
        }

        canvas.DrawText(title, x, rect.Top + 32, SKTextAlign.Left, font, black);
    }

    /// <summary>Italic hint text, used when a card has no data, such as "Set Dashboard:Weather".</summary>
    public static void Hint(SKCanvas canvas, string text, float x, float y, float maxWidth)
    {
        using var font = Typography.Italic(15);
        using var black = Icons.Fill(Icons.Black);
        canvas.DrawText(Typography.Ellipsize(text, font, maxWidth), x, y, SKTextAlign.Left, font, black);
    }

    /// <summary>A pushed note, in quotes, on the last line of a card. Shown for 12 hours.</summary>
    public static void Note(SKCanvas canvas, SKRect rect, VisitorNote? note, DateTimeOffset now, bool withTitle)
    {
        if (note is null || now - note.ReceivedAt >= TimeSpan.FromHours(12))
        {
            return;
        }

        using var font = Typography.Italic(14);
        using var black = Icons.Fill(Icons.Black);
        var prefix = withTitle && note.Title is not null ? note.Title + ": " : string.Empty;
        var text = Typography.Ellipsize($"{prefix}“{note.Text}”", font, rect.Width - 32);
        canvas.DrawText(text, rect.Left + 16, rect.Bottom - 12, SKTextAlign.Left, font, black);
    }

    public static string Temperature(double? value) =>
        value is { } v && double.IsFinite(v) ? v.ToString("0.#", CultureInfo.InvariantCulture) : "—";
}
