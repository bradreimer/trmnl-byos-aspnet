// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Globalization;

namespace TrmnlByos.Dashboard;

/// <summary>Pure helpers that turn readings into chart data and labels.</summary>
public static class DashboardMath
{
    /// <summary>The aggregates a bar can use.</summary>
    public static readonly IReadOnlyList<string> Aggregates = ["max", "mean", "last", "sum"];

    /// <summary>
    /// Groups readings into <paramref name="count"/> buckets that end with the bucket holding
    /// <paramref name="today"/>. A bucket with no readings gets <see cref="double.NaN"/>, so the
    /// chart leaves a gap instead of drawing zero.
    /// </summary>
    public static IReadOnlyList<MetricBucket> Bucket(
        IEnumerable<(DateTimeOffset At, double Value)> readings,
        TimeZoneInfo zone,
        DateOnly today,
        BucketSize size,
        int count,
        string aggregate)
    {
        var lastStart = BucketStart(today, size);
        var step = size == BucketSize.Week ? 7 : 1;
        var firstStart = lastStart.AddDays(-step * (count - 1));

        var grouped = readings
            .Select(r => (Day: DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(r.At, zone).DateTime), r.At, r.Value))
            .Where(r => r.Day >= firstStart && r.Day < lastStart.AddDays(step))
            .GroupBy(r => BucketStart(r.Day, size))
            .ToDictionary(g => g.Key, g => g.OrderBy(r => r.At).Select(r => r.Value).ToList());

        var buckets = new List<MetricBucket>(count);
        for (var i = 0; i < count; i++)
        {
            var start = firstStart.AddDays(step * i);
            var value = grouped.TryGetValue(start, out var values) ? Aggregate(values, aggregate) : double.NaN;
            buckets.Add(new MetricBucket(start, value));
        }

        return buckets;
    }

    /// <summary>The first day of the bucket that holds <paramref name="day"/>: the day itself, or the Monday of its ISO week.</summary>
    public static DateOnly BucketStart(DateOnly day, BucketSize size)
    {
        if (size == BucketSize.Day)
        {
            return day;
        }

        var offset = ((int)day.DayOfWeek + 6) % 7; // Monday = 0
        return day.AddDays(-offset);
    }

    /// <summary>Applies max, mean, last, or sum. An unknown name means max.</summary>
    public static double Aggregate(IReadOnlyList<double> values, string aggregate)
    {
        if (values.Count == 0)
        {
            return double.NaN;
        }

        return aggregate.ToLowerInvariant() switch
        {
            "mean" => values.Average(),
            "last" => values[^1],
            "sum" => values.Sum(),
            _ => values.Max(),
        };
    }

    /// <summary>Keeps at most <paramref name="max"/> evenly spaced points, always including the first and the last.</summary>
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

    /// <summary>A round tick step (1, 2, 5 × 10ⁿ) so that about <paramref name="targetTicks"/> ticks cover 0 to <paramref name="max"/>.</summary>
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

    /// <summary>"32m 42s", "1h 05m", or "45s", from a value in minutes.</summary>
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

    /// <summary>"1,234" from 100 up, otherwise one decimal at most.</summary>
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

    /// <summary>"just now", "12 min ago", "3 h ago", "yesterday", or "2 days ago".</summary>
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

    /// <summary>The days-to-go counts that the countdown card calls out, largest first.</summary>
    public static readonly IReadOnlyList<int> Milestones = [100, 50, 30, 14, 7, 1];

    /// <summary>
    /// Where a countdown stands on <paramref name="today"/>: the days to go, the share of the wait
    /// that has passed (null without a start date), and the next milestone at or below the days to
    /// go, which is "today" when they are equal.
    /// </summary>
    public static CountdownState Countdown(CountdownInfo countdown, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(countdown);
        var days = countdown.Date.DayNumber - today.DayNumber;
        double? progress = null;
        if (countdown.Start is { } start)
        {
            var total = countdown.Date.DayNumber - start.DayNumber;
            progress = total <= 0 ? 1 : Math.Clamp((double)(today.DayNumber - start.DayNumber) / total, 0, 1);
        }

        int? milestone = days > 0 ? Milestones.FirstOrDefault(m => m <= days) : null;
        return new CountdownState(days, progress, milestone is 0 ? null : milestone);
    }

    /// <summary>Rough LiPo charge from the voltage TRMNL reports: 3.0 V is empty and 4.1 V is full.</summary>
    public static int BatteryPercent(double volts)
    {
        return (int)Math.Round(Math.Clamp((volts - 3.0) / (4.1 - 3.0), 0, 1) * 100);
    }
}
