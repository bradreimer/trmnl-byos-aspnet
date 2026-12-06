// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Globalization;
using SkiaSharp;
using TrmnlByos.Dashboard.Cards;
using TrmnlByos.Dashboard.Drawing;

namespace TrmnlByos.Dashboard;

/// <summary>
/// Draws a layout on an 800 × 480 canvas and encodes it as a 1-bit PNG for the TRMNL panel.
/// The renderer draws the header bar, then asks each slot's card to draw itself.
/// </summary>
public static class DashboardRenderer
{
    /// <summary>The TRMNL panel's width in pixels.</summary>
    public const int Width = 800;

    /// <summary>The TRMNL panel's height in pixels.</summary>
    public const int Height = 480;

    /// <summary>Renders the layout and returns a 1-bit grayscale PNG.</summary>
    public static byte[] RenderPng(DashboardLayout layout, DashboardData data, RenderContext context)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(Width, Height, SKColorType.Rgba8888, SKAlphaType.Unpremul));
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.White);
            DrawHeader(canvas, context);

            foreach (var slot in layout.Slots)
            {
                var card = CardRegistry.Find(slot.Card);
                if (card is null)
                {
                    continue; // Layouts are validated at startup; an unknown card here is skipped, not fatal.
                }

                var bounds = SKRect.Create(slot.X, slot.Y, slot.Width, slot.Height);
                canvas.Save();
                canvas.ClipRect(bounds);
                card.Draw(new CardContext(canvas, bounds, data, context, slot.Option));
                canvas.Restore();
            }
        }

        return MonochromePng.Encode(bitmap.GetPixelSpan(), Width, Height);
    }

    private static void DrawHeader(SKCanvas canvas, RenderContext context)
    {
        using var black = Icons.Fill(Icons.Black);
        canvas.DrawRect(0, 0, Width, Layouts.HeaderHeight, black);

        var local = TimeZoneInfo.ConvertTime(context.Now, context.Zone);
        using var nameFont = Typography.Bold(18);
        using var textFont = Typography.SemiBold(16);
        using var white = Icons.Fill(Icons.White);

        canvas.DrawText(context.DeviceName, 16, 24, SKTextAlign.Left, nameFont, white);
        canvas.DrawText(local.ToString("dddd, MMMM d", CultureInfo.InvariantCulture), Width / 2f, 24, SKTextAlign.Center, textFont, white);

        var rightEdge = Width - 16f;
        if (context.BatteryVolts is > 0 and var volts)
        {
            var percent = DashboardMath.BatteryPercent(volts);
            var text = string.Create(CultureInfo.InvariantCulture, $"{percent}%");
            canvas.DrawText(text, rightEdge, 24, SKTextAlign.Right, textFont, white);
            var textWidth = textFont.MeasureText(text);
            DrawBattery(canvas, rightEdge - textWidth - 34, 10, percent);
            rightEdge -= textWidth + 46;
        }

        canvas.DrawText($"Updated {local.ToString("h:mm tt", CultureInfo.InvariantCulture)}", rightEdge, 24, SKTextAlign.Right, textFont, white);
    }

    private static void DrawBattery(SKCanvas canvas, float x, float y, int percent)
    {
        using var stroke = Icons.Stroke(Icons.White, 2);
        using var fill = Icons.Fill(Icons.White);
        canvas.DrawRect(SKRect.Create(x, y, 26, 14), stroke);
        canvas.DrawRect(SKRect.Create(x + 26, y + 4, 3, 6), fill);
        canvas.DrawRect(SKRect.Create(x + 3, y + 3, 20 * percent / 100f, 8), fill);
    }
}
