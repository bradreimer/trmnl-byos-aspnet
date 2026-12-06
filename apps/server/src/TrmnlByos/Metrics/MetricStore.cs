// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace TrmnlByos.Metrics;

/// <summary>
/// Metric readings, kept in memory and appended to one JSON Lines file on the data volume, such as
/// <c>{"m":"commute","t":"2026-12-06T18:00:00+00:00","v":32.7}</c>. At startup the file is read,
/// corrupt lines are skipped, and readings older than <see cref="RetentionDays"/> are dropped by
/// rewriting the file. See ADR-007 and docs/specs/metric-history.md.
/// </summary>
public sealed class MetricStore
{
    /// <summary>How long readings are kept: enough for a year of weekly bars.</summary>
    public const int RetentionDays = 400;

    private readonly Dictionary<string, List<MetricReading>> m_readings = new(StringComparer.Ordinal);
    private readonly Lock m_lock = new();
    private readonly string m_path;
    private readonly ILogger<MetricStore> m_logger;

    public MetricStore(string path, TimeProvider timeProvider, ILogger<MetricStore> logger)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        m_path = path;
        m_logger = logger;
        Load(timeProvider.GetUtcNow().AddDays(-RetentionDays));
    }

    /// <summary>The file the readings are saved in.</summary>
    public string Path => m_path;

    /// <summary>Saves a reading. The value must be a finite number.</summary>
    public void Append(string metricId, DateTimeOffset at, double value)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), "A reading must be a finite number.");
        }

        var reading = new MetricReading(metricId, at, value);
        var line = JsonSerializer.Serialize(reading, MetricJson.Default.MetricReading) + "\n";
        lock (m_lock)
        {
            File.AppendAllText(m_path, line);
            Insert(reading);
        }
    }

    /// <summary>The readings of one metric since a time, oldest first.</summary>
    public IReadOnlyList<MetricReading> Read(string metricId, DateTimeOffset since)
    {
        lock (m_lock)
        {
            return m_readings.TryGetValue(metricId, out var list)
                ? list.Where(r => r.At >= since).ToList()
                : [];
        }
    }

    /// <summary>The newest reading of one metric, or null.</summary>
    public MetricReading? Latest(string metricId)
    {
        lock (m_lock)
        {
            return m_readings.TryGetValue(metricId, out var list) && list.Count > 0 ? list[^1] : null;
        }
    }

    // Keeps each list sorted by time. Readings almost always arrive in order, so this is cheap.
    private void Insert(MetricReading reading)
    {
        if (!m_readings.TryGetValue(reading.Metric, out var list))
        {
            list = [];
            m_readings[reading.Metric] = list;
        }

        var index = list.Count;
        while (index > 0 && list[index - 1].At > reading.At)
        {
            index--;
        }

        list.Insert(index, reading);
    }

    private void Load(DateTimeOffset cutoff)
    {
        if (!File.Exists(m_path))
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(m_path))!);
            return;
        }

        var kept = 0;
        var dropped = 0;
        var corrupt = 0;
        foreach (var line in File.ReadLines(m_path))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            MetricReading? reading;
            try
            {
                reading = JsonSerializer.Deserialize(line, MetricJson.Default.MetricReading);
            }
            catch (JsonException)
            {
                reading = null;
            }

            if (reading is null || string.IsNullOrEmpty(reading.Metric) || !double.IsFinite(reading.Value))
            {
                corrupt++;
                continue;
            }

            if (reading.At < cutoff)
            {
                dropped++;
                continue;
            }

            Insert(reading);
            kept++;
        }

        if (dropped > 0 || corrupt > 0)
        {
            // Rewrite atomically: write a new file, then replace the old one.
            var temp = m_path + ".tmp";
            File.WriteAllLines(temp, m_readings.Values.SelectMany(l => l).OrderBy(r => r.At)
                .Select(r => JsonSerializer.Serialize(r, MetricJson.Default.MetricReading)));
            File.Move(temp, m_path, overwrite: true);
        }

        m_logger.LogInformation(
            "Metrics: loaded {Kept} readings from {Path}; dropped {Dropped} older than {Days} days and {Corrupt} corrupt lines",
            kept, m_path, dropped, RetentionDays, corrupt);
    }
}

/// <summary>One saved reading. The short JSON names keep the file small.</summary>
public sealed record MetricReading(
    [property: JsonPropertyName("m")] string Metric,
    [property: JsonPropertyName("t")] DateTimeOffset At,
    [property: JsonPropertyName("v")] double Value);

[JsonSerializable(typeof(MetricReading))]
internal sealed partial class MetricJson : JsonSerializerContext;
