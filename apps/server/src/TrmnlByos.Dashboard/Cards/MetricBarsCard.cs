// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Globalization;
using SkiaSharp;
using TrmnlByos.Dashboard.Drawing;

namespace TrmnlByos.Dashboard.Cards;

/// <summary>A metric's daily or weekly bars, from a zero baseline, each labeled with its value. Option: the metric ID.</summary>
public sealed class MetricBarsCard : IDashboardCard
{
    /// <inheritdoc/>
    public string Id => "metric-bars";

    /// <inheritdoc/>
    public string Description => "A metric's daily or weekly bars, labeled, from a zero baseline.";

    /// <inheritdoc/>
    public void Draw(CardContext context)
    {
        var (canvas, card) = (context.Canvas, context.Bounds);
        Chrome.Frame(canvas, card);
        var metric = MetricCard.Select(context.Data, context.Option);
        using var titleFont = Typography.SemiBold(16);
        using var axisFont = Typography.Regular(13);
        using var valueFont = Typography.SemiBold(13);
        using var black = Icons.Fill(Icons.Black);

        if (metric is null || metric.Buckets.All(b => !double.IsFinite(b.Value)))
        {
            canvas.DrawText(metric?.Label ?? "History", card.Left + Chrome.Padding, card.Top + 28, SKTextAlign.Left, titleFont, black);
            Chrome.Hint(canvas, "No readings yet. Bars fill in as readings arrive.", card.Left + Chrome.Padding, card.Top + 60, card.Width - 36);
            return;
        }

        var period = metric.BucketSize == BucketSize.Week ? "weekly" : "daily";
        var aggregate = metric.Aggregate.ToLowerInvariant() switch
        {
            "mean" => "average",
            "last" => "latest",
            "sum" => "total",
            _ => "max",
        };
        var unit = metric.IsDuration ? "min" : metric.Unit ?? string.Empty;
        var title = $"{metric.Label} · {period} {aggregate}" + (unit.Length > 0 ? $" ({unit})" : string.Empty);
        canvas.DrawText(Typography.Ellipsize(title, titleFont, card.Width - 36), card.Left + Chrome.Padding, card.Top + 28, SKTextAlign.Left, titleFont, black);

        var plot = new SKRect(card.Left + 48, card.Top + 56, card.Right - 18, card.Bottom - 32);
        var max = metric.Buckets.Where(b => double.IsFinite(b.Value)).Max(b => b.Value);
        var step = DashboardMath.NiceStep(max);
        var axisMax = Math.Max(step, Math.Ceiling(max / step) * step);

        // Gridlines and y labels from a zero baseline, so bar heights compare honestly.
        using var grid = Icons.Stroke(Icons.Mid, 1);
        for (var tick = 0.0; tick <= axisMax + (step / 2); tick += step)
        {
            var y = plot.Bottom - ((float)(tick / axisMax) * plot.Height);
            canvas.DrawLine(plot.Left, y, plot.Right, y, grid);
            canvas.DrawText(DashboardMath.FormatNumber(tick), plot.Left - 8, y + 4, SKTextAlign.Right, axisFont, black);
        }

        using var baseline = Icons.Stroke(Icons.Black, 2);
        canvas.DrawLine(plot.Left, plot.Bottom, plot.Right, plot.Bottom, baseline);

        var count = metric.Buckets.Count;
        var slot = plot.Width / count;
        var barWidth = Math.Min(44, slot * 0.68f);
        var current = DashboardMath.BucketStart(context.Render.Today, metric.BucketSize);
        var labelEvery = (int)Math.Ceiling(count / Math.Max(1f, plot.Width / 64));
        using var barFill = Icons.Fill(Icons.Mid);
        using var currentFill = Icons.Fill(Icons.Black);
        using var barStroke = Icons.Stroke(Icons.Black, 2);
        for (var i = 0; i < count; i++)
        {
            var bucket = metric.Buckets[i];
            var cx = plot.Left + (slot * (i + 0.5f));
            if ((count - 1 - i) % labelEvery == 0)
            {
                canvas.DrawText(Label(bucket.Start, metric.BucketSize, current), cx, plot.Bottom + 20, SKTextAlign.Center, axisFont, black);
            }

            if (!double.IsFinite(bucket.Value))
            {
                continue;
            }

            var height = (float)(bucket.Value / axisMax) * plot.Height;
            var bar = new SKRect(cx - (barWidth / 2), plot.Bottom - height, cx + (barWidth / 2), plot.Bottom);
            using var shape = new SKRoundRect();
            shape.SetRectRadii(bar, [new SKPoint(6, 6), new SKPoint(6, 6), SKPoint.Empty, SKPoint.Empty]);
            canvas.DrawRoundRect(shape, bucket.Start == current ? currentFill : barFill);
            canvas.DrawRoundRect(shape, barStroke);

            var text = metric.IsDuration ? Math.Round(bucket.Value).ToString(CultureInfo.InvariantCulture) : DashboardMath.FormatNumber(bucket.Value);
            canvas.DrawText(text, cx, bar.Top - 6, SKTextAlign.Center, valueFont, black);
        }
    }

    private static string Label(DateOnly start, BucketSize size, DateOnly current)
    {
        if (start == current)
        {
            return size == BucketSize.Week ? "This wk" : "Today";
        }

        return size == BucketSize.Week
            ? start.ToString("MMM d", CultureInfo.InvariantCulture)
            : start.ToString("ddd", CultureInfo.InvariantCulture);
    }
}
