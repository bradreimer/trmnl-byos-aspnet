// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using Microsoft.Extensions.Logging.Abstractions;
using TrmnlByos.Metrics;

namespace TrmnlByos.Tests;

[TestClass]
public class MetricStoreTests
{
    private static readonly DateTimeOffset s_now = new(2026, 12, 6, 18, 30, 0, TimeSpan.Zero);

    private string m_path = null!;

    [TestInitialize]
    public void Initialize() => m_path = Path.Combine(Path.GetTempPath(), "trmnl-tests", Guid.NewGuid() + ".jsonl");

    [TestCleanup]
    public void Cleanup() => File.Delete(m_path);

    [TestMethod]
    public void Append_ThenReload_KeepsReadingsInTimeOrder()
    {
        var store = Open();
        store.Append("commute", s_now, 3);
        store.Append("commute", s_now.AddHours(-1), 2); // Late arrival.
        store.Append("steps", s_now, 1200);

        var reloaded = Open();

        CollectionAssert.AreEqual(new[] { 2.0, 3.0 }, reloaded.Read("commute", DateTimeOffset.MinValue).Select(r => r.Value).ToArray());
        Assert.AreEqual(3.0, reloaded.Latest("commute")!.Value);
        Assert.AreEqual(1, reloaded.Read("steps", s_now).Count);
        Assert.IsNull(reloaded.Latest("nope"));
    }

    [TestMethod]
    public void Load_SkipsCorruptLinesAndDropsOldReadings()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(m_path)!);
        File.WriteAllLines(m_path,
        [
            """{"m":"commute","t":"2025-01-01T00:00:00+00:00","v":1}""",
            "not json",
            """{"m":"commute","t":"2026-12-01T00:00:00+00:00","v":2}""",
            """{"m":"","t":"2026-12-01T00:00:00+00:00","v":9}""",
            "",
        ]);

        var store = Open();

        Assert.AreEqual(2.0, store.Read("commute", DateTimeOffset.MinValue).Single().Value);
        Assert.AreEqual(1, File.ReadAllLines(m_path).Length, "the file is rewritten without the dropped lines");
    }

    [TestMethod]
    public void Append_NonFiniteValue_Throws()
    {
        var store = Open();

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => store.Append("commute", s_now, double.NaN));
    }

    private MetricStore Open() => new(m_path, new FixedTimeProvider(s_now), NullLogger<MetricStore>.Instance);
}
