using System.Globalization;

namespace TrmnlByos.Dashboard;

/// <summary>Small pure helpers for turning history into chart data and labels.</summary>
public static class DashboardMath
{
    /// <summary>
    /// Groups readings into one value per local day, for <paramref name="days"/> days ending today.
    /// A day with no readings gets <see cref="double.NaN"/>, so the chart leaves a gap instead of drawing zero.
    /// </summary>
    public static IReadOnlyList<DailyValue> AggregateDaily(
        IEnumerable<(DateTimeOffset At, double Value)> points,
        TimeZoneInfo zone,
        DateOnly today,
        int days,
        string aggregate)
    {
        var byDay = points
            .GroupBy(p => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(p.At, zone).DateTime))
            .ToDictionary(g => g.Key, g => g.OrderBy(p => p.At).Select(p => p.Value).ToList());

        var result = new List<DailyValue>(days);
        for (var i = days - 1; i >= 0; i--)
        {
            var day = today.AddDays(-i);
            var value = byDay.TryGetValue(day, out var values) && values.Count > 0
                ? aggregate.ToLowerInvariant() switch
                {
                    "mean" or "avg" or "average" => values.Average(),
                    "last" => values[^1],
                    _ => values.Max(),
                }
                : double.NaN;
            result.Add(new DailyValue(day, value));
        }

        return result;
    }

    /// <summary>Keeps at most <paramref name="max"/> evenly spaced points, always including the last one.</summary>
    public static IReadOnlyList<double> Downsample(IReadOnlyList<double> values, int max)
    {
        if (values.Count <= max || max < 2)
        {
            return values;
        }

        var result = new List<double>(max);
        for (var i = 0; i < max; i++)
        {
            var index = (int)Math.Round(i * (values.Count - 1) / (double)(max - 1));
            result.Add(values[index]);
        }

        return result;
    }

    /// <summary>Round tick step (1, 2, 5 × 10ⁿ) so that about <paramref name="targetTicks"/> ticks cover 0..<paramref name="max"/>.</summary>
    public static double NiceStep(double max, int targetTicks = 4)
    {
        if (max <= 0 || !double.IsFinite(max))
        {
            return 1;
        }

        var rough = max / targetTicks;
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        var residual = rough / magnitude;
        var nice = residual < 1.5 ? 1 : residual < 3 ? 2 : residual < 7 ? 5 : 10;
        return nice * magnitude;
    }

    /// <summary>"32m 42s", "1h 05m" or "45s", from a value in minutes.</summary>
    public static string FormatDuration(double minutes)
    {
        if (!double.IsFinite(minutes) || minutes < 0)
        {
            return "—";
        }

        var span = TimeSpan.FromMinutes(minutes);
        if (span.TotalHours >= 1)
        {
            return $"{(int)span.TotalHours}h {span.Minutes:00}m";
        }

        return span.TotalMinutes >= 1 ? $"{span.Minutes}m {span.Seconds:00}s" : $"{span.Seconds}s";
    }

    public static string FormatNumber(double value)
    {
        if (!double.IsFinite(value))
        {
            return "—";
        }

        return Math.Abs(value) >= 100
            ? value.ToString("#,0", CultureInfo.InvariantCulture)
            : value.ToString("0.#", CultureInfo.InvariantCulture);
    }

    /// <summary>"just now", "12 min ago", "3 h ago", "2 days ago".</summary>
    public static string FormatAgo(DateTimeOffset value, DateTimeOffset now)
    {
        var elapsed = now - value;
        if (elapsed < TimeSpan.FromMinutes(1))
        {
            return "just now";
        }

        if (elapsed < TimeSpan.FromHours(1))
        {
            return $"{(int)elapsed.TotalMinutes} min ago";
        }

        if (elapsed < TimeSpan.FromDays(1))
        {
            return $"{(int)elapsed.TotalHours} h ago";
        }

        var days = (int)elapsed.TotalDays;
        return days == 1 ? "yesterday" : $"{days} days ago";
    }

    /// <summary>Rough LiPo charge from the voltage TRMNL reports (3.0 V empty, 4.1 V full).</summary>
    public static int BatteryPercent(double volts)
    {
        return (int)Math.Round(Math.Clamp((volts - 3.0) / (4.1 - 3.0), 0, 1) * 100);
    }
}
