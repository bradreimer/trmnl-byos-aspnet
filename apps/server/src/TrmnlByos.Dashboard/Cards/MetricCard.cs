// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using SkiaSharp;
using TrmnlByos.Dashboard.Drawing;

namespace TrmnlByos.Dashboard.Cards;

/// <summary>A tracked number in large type, with its last 24 hours as a sparkline. Option: the metric ID.</summary>
public sealed class MetricCard : IDashboardCard
{
    /// <inheritdoc/>
    public string Id => "metric";

    /// <inheritdoc/>
    public string Description => "A tracked number in large type, with its last 24 hours as a sparkline.";

    /// <summary>Finds the metric a slot asks for: the option's ID, or the first metric.</summary>
    internal static MetricSeries? Select(DashboardData data, string? option) =>
        option is not null && data.Metrics.TryGetValue(option, out var named) ? named : data.Metrics.Values.FirstOrDefault();

    /// <inheritdoc/>
    public void Draw(CardContext context)
    {
        var (canvas, card) = (context.Canvas, context.Bounds);
        Chrome.Frame(canvas, card);
        var metric = Select(context.Data, context.Option);
        using var labelFont = Typography.SemiBold(20);
        using var valueFont = Typography.Bold(56);
        using var black = Icons.Fill(Icons.Black);

        if (metric is null)
        {
            canvas.DrawText("Metric", card.Left + Chrome.Padding, card.Top + 32, SKTextAlign.Left, labelFont, black);
            Chrome.Hint(canvas, "Add one under Dashboard:Metrics", card.Left + Chrome.Padding, card.Top + 92, card.Width - 36);
            return;
        }

        canvas.DrawText(metric.Label, card.Left + Chrome.Padding, card.Top + 32, SKTextAlign.Left, labelFont, black);
        Icons.Glyph(canvas, "clock", card.Right - 30, card.Top + 26, 26);

        string value;
        if (metric.Current is not { } current)
        {
            value = "—";
        }
        else if (metric.IsDuration)
        {
            value = DashboardMath.FormatDuration(current);
        }
        else
        {
            value = DashboardMath.FormatNumber(current) + (string.IsNullOrEmpty(metric.Unit) ? string.Empty : " " + metric.Unit);
        }

        canvas.DrawText(value, card.Left + 16, card.Top + 92, SKTextAlign.Left, valueFont, black);

        var area = new SKRect(card.Left + Chrome.Border, card.Top + 104, card.Right - Chrome.Border, card.Bottom - 8);
        if (area.Height > 12)
        {
            DrawSparkline(canvas, area, metric.Trend);
        }
    }

    private static void DrawSparkline(SKCanvas canvas, SKRect area, IReadOnlyList<double> values)
    {
        var finite = values.Where(double.IsFinite).ToList();
        if (finite.Count < 2)
        {
            return;
        }

        var min = finite.Min();
        var range = finite.Max() - min < 1e-9 ? 1 : finite.Max() - min;
        var points = new SKPoint[finite.Count];
        for (var i = 0; i < finite.Count; i++)
        {
            points[i] = new SKPoint(
                area.Left + 10 + ((area.Width - 20) * i / (finite.Count - 1)),
                area.Bottom - ((float)((finite[i] - min) / range) * area.Height));
        }

        using var lineBuilder = new SKPathBuilder();
        lineBuilder.AddPoly(points, close: false);
        using var line = lineBuilder.Detach();

        using var fillBuilder = new SKPathBuilder();
        fillBuilder.AddPoly([.. points, new SKPoint(area.Right - 10, area.Bottom), new SKPoint(area.Left + 10, area.Bottom)], close: true);
        using var fillPath = fillBuilder.Detach();

        using var fill = Icons.Fill(Icons.Light);
        canvas.DrawPath(fillPath, fill);
        using var stroke = Icons.Stroke(Icons.Black, 3);
        canvas.DrawPath(line, stroke);
    }
}
