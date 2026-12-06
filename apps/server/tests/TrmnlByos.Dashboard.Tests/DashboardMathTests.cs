// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

namespace TrmnlByos.Dashboard.Tests;

[TestClass]
public class DashboardMathTests
{
    private static readonly DateOnly s_sunday = new(2026, 12, 6);

    [TestMethod]
    public void Bucket_Days_LeavesGapsForDaysWithoutReadings()
    {
        var readings = new[]
        {
            (new DateTimeOffset(2026, 12, 4, 8, 0, 0, TimeSpan.Zero), 10.0),
            (new DateTimeOffset(2026, 12, 4, 20, 0, 0, TimeSpan.Zero), 30.0),
            (new DateTimeOffset(2026, 12, 6, 9, 0, 0, TimeSpan.Zero), 5.0),
        };

        var max = DashboardMath.Bucket(readings, TimeZoneInfo.Utc, s_sunday, BucketSize.Day, 3, "max");

        Assert.AreEqual(3, max.Count);
        Assert.AreEqual(new DateOnly(2026, 12, 4), max[0].Start);
        Assert.AreEqual(30.0, max[0].Value);
        Assert.IsTrue(double.IsNaN(max[1].Value));
        Assert.AreEqual(5.0, max[2].Value);
        Assert.AreEqual(20.0, DashboardMath.Bucket(readings, TimeZoneInfo.Utc, s_sunday, BucketSize.Day, 3, "mean")[0].Value);
        Assert.AreEqual(40.0, DashboardMath.Bucket(readings, TimeZoneInfo.Utc, s_sunday, BucketSize.Day, 3, "sum")[0].Value);
        Assert.AreEqual(30.0, DashboardMath.Bucket(readings, TimeZoneInfo.Utc, s_sunday, BucketSize.Day, 3, "last")[0].Value);
    }

    [TestMethod]
    public void Bucket_Weeks_StartOnMondayAndEndWithThisWeek()
    {
        var readings = new[]
        {
            (new DateTimeOffset(2026, 11, 29, 23, 0, 0, TimeSpan.Zero), 7.0), // Sunday: last week.
            (new DateTimeOffset(2026, 11, 30, 1, 0, 0, TimeSpan.Zero), 9.0),  // Monday: this week.
        };

        var weeks = DashboardMath.Bucket(readings, TimeZoneInfo.Utc, s_sunday, BucketSize.Week, 2, "max");

        Assert.AreEqual(new DateOnly(2026, 11, 23), weeks[0].Start);
        Assert.AreEqual(7.0, weeks[0].Value);
        Assert.AreEqual(new DateOnly(2026, 11, 30), weeks[1].Start);
        Assert.AreEqual(9.0, weeks[1].Value);
    }

    [TestMethod]
    public void Bucket_UsesTheDashboardTimeZone()
    {
        var vancouver = TimeZoneInfo.FindSystemTimeZoneById("America/Vancouver");
        var readings = new[] { (new DateTimeOffset(2026, 12, 6, 3, 0, 0, TimeSpan.Zero), 1.0) }; // Dec 5, 7 PM local.

        var days = DashboardMath.Bucket(readings, vancouver, new DateOnly(2026, 12, 5), BucketSize.Day, 1, "max");

        Assert.AreEqual(1.0, days[0].Value);
    }

    [TestMethod]
    public void Downsample_KeepsFirstAndLast()
    {
        var values = Enumerable.Range(0, 100).Select(i => (double)i).ToList();

        var result = DashboardMath.Downsample(values, 5);

        CollectionAssert.AreEqual(new[] { 0.0, 25.0, 50.0, 74.0, 99.0 }, result.ToArray());
    }

    [TestMethod]
    public void NiceStep_PicksRoundNumbers()
    {
        Assert.AreEqual(20.0, DashboardMath.NiceStep(88.5));
        Assert.AreEqual(1.0, DashboardMath.NiceStep(0));
        Assert.AreEqual(1.0, DashboardMath.NiceStep(double.NaN));
    }

    [TestMethod]
    public void FormatDuration_MatchesPhoneStyle()
    {
        Assert.AreEqual("32m 42s", DashboardMath.FormatDuration(32.7));
        Assert.AreEqual("1h 05m", DashboardMath.FormatDuration(65));
        Assert.AreEqual("45s", DashboardMath.FormatDuration(0.75));
        Assert.AreEqual("—", DashboardMath.FormatDuration(double.NaN));
    }

    [TestMethod]
    public void FormatAgo_ReadsNaturally()
    {
        var now = new DateTimeOffset(2026, 12, 6, 18, 0, 0, TimeSpan.Zero);

        Assert.AreEqual("just now", DashboardMath.FormatAgo(now, now));
        Assert.AreEqual("58 min ago", DashboardMath.FormatAgo(now.AddMinutes(-58), now));
        Assert.AreEqual("3 h ago", DashboardMath.FormatAgo(now.AddHours(-3), now));
        Assert.AreEqual("yesterday", DashboardMath.FormatAgo(now.AddDays(-1), now));
        Assert.AreEqual("4 days ago", DashboardMath.FormatAgo(now.AddDays(-4), now));
    }

    [TestMethod]
    public void BatteryPercent_ClampsToRange()
    {
        Assert.AreEqual(0, DashboardMath.BatteryPercent(2.8));
        Assert.AreEqual(100, DashboardMath.BatteryPercent(4.2));
        Assert.AreEqual(82, DashboardMath.BatteryPercent(3.9));
    }
}
