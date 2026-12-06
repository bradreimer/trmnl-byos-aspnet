// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using SkiaSharp;

namespace TrmnlByos.Dashboard.Drawing;

/// <summary>Weather and status icons drawn as vector shapes, sized to read well on e-ink.</summary>
internal static class Icons
{
    public static readonly SKColor Black = SKColors.Black;
    public static readonly SKColor White = SKColors.White;

    /// <summary>Light tone: a sparse dot pattern once dithered.</summary>
    public static readonly SKColor Light = new(0xD8, 0xD8, 0xD8);

    /// <summary>Mid tone: a checkerboard-like pattern once dithered.</summary>
    public static readonly SKColor Mid = new(0x9C, 0x9C, 0x9C);

    public static SKPaint Fill(SKColor color) => new() { Color = color, Style = SKPaintStyle.Fill, IsAntialias = false };

    public static SKPaint Stroke(SKColor color, float width) => new()
    {
        Color = color,
        Style = SKPaintStyle.Stroke,
        StrokeWidth = width,
        IsAntialias = false,
        StrokeCap = SKStrokeCap.Round,
        StrokeJoin = SKStrokeJoin.Round,
    };

    /// <summary>Draws the icon for a Home Assistant weather condition, centered at (cx, cy).</summary>
    public static void Weather(SKCanvas canvas, string condition, float cx, float cy, float size)
    {
        var line = Math.Max(2f, size / 22f);
        switch (condition.ToLowerInvariant())
        {
            case "sunny":
                Sun(canvas, cx, cy, size, line);
                break;
            case "clear-night":
                Moon(canvas, cx, cy, size, line);
                break;
            case "partlycloudy":
                Sun(canvas, cx + size * 0.16f, cy - size * 0.14f, size * 0.7f, line);
                Cloud(canvas, cx - size * 0.04f, cy + size * 0.08f, size * 0.86f, line, White);
                break;
            case "rainy":
            case "pouring":
                Cloud(canvas, cx, cy - size * 0.1f, size, line, Light);
                Drops(canvas, cx, cy + size * 0.28f, size, line, condition == "pouring" ? 4 : 3);
                break;
            case "snowy":
            case "snowy-rainy":
            case "hail":
                Cloud(canvas, cx, cy - size * 0.1f, size, line, Light);
                Flakes(canvas, cx, cy + size * 0.3f, size, line);
                break;
            case "lightning":
            case "lightning-rainy":
                Cloud(canvas, cx, cy - size * 0.1f, size, line, Mid);
                Bolt(canvas, cx, cy + size * 0.2f, size, line);
                break;
            case "fog":
                Cloud(canvas, cx, cy - size * 0.12f, size * 0.9f, line, Light);
                Lines(canvas, cx, cy + size * 0.24f, size, line, 2);
                break;
            case "windy":
            case "windy-variant":
                Lines(canvas, cx, cy - size * 0.12f, size, line, 3);
                break;
            case "cloudy":
            default:
                Cloud(canvas, cx, cy, size, line, Light);
                break;
        }
    }

    public static void Cloud(SKCanvas canvas, float cx, float cy, float size, float line, SKColor fill)
    {
        var s = size;
        using var path = Circle(cx - 0.2f * s, cy + 0.04f * s, 0.17f * s);
        using var top = Circle(cx + 0.02f * s, cy - 0.07f * s, 0.24f * s);
        using var right = Circle(cx + 0.24f * s, cy + 0.06f * s, 0.15f * s);
        using var bottomBuilder = new SKPathBuilder();
        bottomBuilder.AddRoundRect(SKRect.Create(cx - 0.38f * s, cy + 0.02f * s, 0.78f * s, 0.19f * s), 0.09f * s, 0.09f * s);
        using var bottom = bottomBuilder.Detach();

        using var merged = path.Op(top, SKPathOp.Union)!;
        using var merged2 = merged.Op(right, SKPathOp.Union)!;
        using var shape = merged2.Op(bottom, SKPathOp.Union)!;

        using var fillPaint = Fill(fill);
        using var strokePaint = Stroke(Black, line);
        canvas.DrawPath(shape, fillPaint);
        canvas.DrawPath(shape, strokePaint);
    }

    private static SKPath Circle(float cx, float cy, float r)
    {
        using var builder = new SKPathBuilder();
        builder.AddCircle(cx, cy, r);
        return builder.Detach();
    }

    public static void Sun(SKCanvas canvas, float cx, float cy, float size, float line)
    {
        var r = size * 0.18f;
        using var stroke = Stroke(Black, line);
        for (var i = 0; i < 8; i++)
        {
            var angle = i * MathF.PI / 4;
            canvas.DrawLine(
                cx + MathF.Cos(angle) * r * 1.45f, cy + MathF.Sin(angle) * r * 1.45f,
                cx + MathF.Cos(angle) * r * 2.05f, cy + MathF.Sin(angle) * r * 2.05f,
                stroke);
        }

        using var fill = Fill(Mid);
        canvas.DrawCircle(cx, cy, r, fill);
        canvas.DrawCircle(cx, cy, r, stroke);
    }

    public static void Moon(SKCanvas canvas, float cx, float cy, float size, float line)
    {
        var r = size * 0.3f;
        using var disc = Circle(cx, cy, r);
        using var bite = Circle(cx + r * 0.55f, cy - r * 0.35f, r * 0.85f);
        using var crescent = disc.Op(bite, SKPathOp.Difference)!;
        using var fill = Fill(Mid);
        using var stroke = Stroke(Black, line);
        canvas.DrawPath(crescent, fill);
        canvas.DrawPath(crescent, stroke);
    }

    private static void Drops(SKCanvas canvas, float cx, float cy, float size, float line, int count)
    {
        using var stroke = Stroke(Black, line);
        var spacing = size * 0.2f;
        var start = cx - spacing * (count - 1) / 2;
        for (var i = 0; i < count; i++)
        {
            var x = start + i * spacing;
            canvas.DrawLine(x + size * 0.04f, cy - size * 0.06f, x - size * 0.04f, cy + size * 0.08f, stroke);
        }
    }

    private static void Flakes(SKCanvas canvas, float cx, float cy, float size, float line)
    {
        using var fill = Fill(Black);
        var spacing = size * 0.2f;
        for (var i = -1; i <= 1; i++)
        {
            canvas.DrawCircle(cx + i * spacing, cy + (i == 0 ? size * 0.04f : 0), line * 1.2f, fill);
        }
    }

    private static void Bolt(SKCanvas canvas, float cx, float cy, float size, float line)
    {
        var s = size;
        using var builder = new SKPathBuilder();
        builder.MoveTo(cx + 0.04f * s, cy - 0.16f * s);
        builder.LineTo(cx - 0.08f * s, cy + 0.04f * s);
        builder.LineTo(cx + 0.01f * s, cy + 0.04f * s);
        builder.LineTo(cx - 0.05f * s, cy + 0.2f * s);
        builder.LineTo(cx + 0.1f * s, cy - 0.02f * s);
        builder.LineTo(cx + 0.01f * s, cy - 0.02f * s);
        builder.Close();
        using var path = builder.Detach();
        using var fill = Fill(Black);
        canvas.DrawPath(path, fill);
    }

    private static void Lines(SKCanvas canvas, float cx, float cy, float size, float line, int count)
    {
        using var stroke = Stroke(Black, line);
        for (var i = 0; i < count; i++)
        {
            var y = cy + i * size * 0.13f;
            var inset = i % 2 == 0 ? 0 : size * 0.08f;
            canvas.DrawLine(cx - size * 0.34f + inset, y, cx + size * 0.34f - inset, y, stroke);
        }
    }

    /// <summary>Small glyph for a title or sensor row: thermometer, droplet, door, clock, house, paw, star or dot.</summary>
    public static void Glyph(SKCanvas canvas, string name, float cx, float cy, float size)
    {
        var line = Math.Max(2f, size / 10f);
        using var stroke = Stroke(Black, line);
        using var fill = Fill(Black);
        var s = size;
        switch (name.ToLowerInvariant())
        {
            case "thermometer":
                canvas.DrawRoundRect(SKRect.Create(cx - 0.11f * s, cy - 0.45f * s, 0.22f * s, 0.6f * s), 0.11f * s, 0.11f * s, stroke);
                canvas.DrawCircle(cx, cy + 0.28f * s, 0.18f * s, fill);
                canvas.DrawLine(cx, cy - 0.1f * s, cx, cy + 0.2f * s, stroke);
                break;
            case "droplet":
                using (var builder = new SKPathBuilder())
                {
                    builder.MoveTo(cx, cy - 0.45f * s);
                    builder.CubicTo(cx + 0.1f * s, cy - 0.25f * s, cx + 0.32f * s, cy - 0.05f * s, cx + 0.32f * s, cy + 0.15f * s);
                    builder.ArcTo(SKRect.Create(cx - 0.32f * s, cy - 0.17f * s, 0.64f * s, 0.62f * s), 0, 180, false);
                    builder.CubicTo(cx - 0.32f * s, cy - 0.05f * s, cx - 0.1f * s, cy - 0.25f * s, cx, cy - 0.45f * s);
                    builder.Close();
                    using var path = builder.Detach();
                    canvas.DrawPath(path, fill);
                }

                break;
            case "door":
                canvas.DrawRect(SKRect.Create(cx - 0.28f * s, cy - 0.45f * s, 0.56f * s, 0.9f * s), stroke);
                canvas.DrawCircle(cx + 0.13f * s, cy + 0.02f * s, line * 0.8f, fill);
                break;
            case "clock":
                canvas.DrawCircle(cx, cy, 0.42f * s, stroke);
                canvas.DrawLine(cx, cy, cx, cy - 0.25f * s, stroke);
                canvas.DrawLine(cx, cy, cx + 0.18f * s, cy + 0.1f * s, stroke);
                break;
            case "house":
                using (var builder = new SKPathBuilder())
                {
                    builder.MoveTo(cx - 0.42f * s, cy - 0.02f * s);
                    builder.LineTo(cx, cy - 0.42f * s);
                    builder.LineTo(cx + 0.42f * s, cy - 0.02f * s);
                    builder.MoveTo(cx - 0.3f * s, cy - 0.12f * s);
                    builder.LineTo(cx - 0.3f * s, cy + 0.4f * s);
                    builder.LineTo(cx + 0.3f * s, cy + 0.4f * s);
                    builder.LineTo(cx + 0.3f * s, cy - 0.12f * s);
                    using var path = builder.Detach();
                    canvas.DrawPath(path, stroke);
                }

                break;
            case "paw":
                canvas.DrawOval(cx, cy + 0.16f * s, 0.22f * s, 0.18f * s, fill);
                canvas.DrawCircle(cx - 0.28f * s, cy - 0.06f * s, 0.09f * s, fill);
                canvas.DrawCircle(cx - 0.1f * s, cy - 0.28f * s, 0.09f * s, fill);
                canvas.DrawCircle(cx + 0.1f * s, cy - 0.28f * s, 0.09f * s, fill);
                canvas.DrawCircle(cx + 0.28f * s, cy - 0.06f * s, 0.09f * s, fill);
                break;
            case "star":
                using (var builder = new SKPathBuilder())
                {
                    for (var i = 0; i < 10; i++)
                    {
                        var radius = (i % 2 == 0 ? 0.48f : 0.2f) * s;
                        var angle = (i * MathF.PI / 5) - (MathF.PI / 2);
                        var point = new SKPoint(cx + (radius * MathF.Cos(angle)), cy + (radius * MathF.Sin(angle)));
                        if (i == 0)
                        {
                            builder.MoveTo(point);
                        }
                        else
                        {
                            builder.LineTo(point);
                        }
                    }

                    builder.Close();
                    using var path = builder.Detach();
                    canvas.DrawPath(path, fill);
                }

                break;
            default:
                canvas.DrawCircle(cx, cy, 0.18f * s, fill);
                break;
        }
    }
}
