// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using TrmnlByos.Dashboard.Cards;

namespace TrmnlByos.Dashboard.Tests;

[TestClass]
public class CountdownTests
{
    private static readonly DateOnly s_trip = new(2027, 3, 15);
    private static readonly CountdownInfo s_countdown = new("Walt Disney World", s_trip, new DateOnly(2026, 11, 9));

    [TestMethod]
    [DataRow(100, 100, 0)]
    [DataRow(99, 50, 49)]
    [DataRow(31, 30, 1)]
    [DataRow(8, 7, 1)]
    [DataRow(1, 1, 0)]
    public void Countdown_BeforeTheDate_FindsTheNextMilestone(int days, int milestone, int daysToMilestone)
    {
        var state = DashboardMath.Countdown(s_countdown, s_trip.AddDays(-days));

        Assert.AreEqual(days, state.Days);
        Assert.AreEqual(milestone, state.Milestone);
        Assert.AreEqual(daysToMilestone, state.DaysToMilestone);
    }

    [TestMethod]
    public void Countdown_MoreThanTheLargestMilestone_CountsDownToIt()
    {
        var state = DashboardMath.Countdown(s_countdown, s_trip.AddDays(-120));

        Assert.AreEqual(100, state.Milestone);
        Assert.AreEqual(20, state.DaysToMilestone);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-3)]
    public void Countdown_OnOrAfterTheDate_HasNoMilestoneAndFullProgress(int days)
    {
        var state = DashboardMath.Countdown(s_countdown, s_trip.AddDays(-days));

        Assert.AreEqual(days, state.Days);
        Assert.IsNull(state.Milestone);
        Assert.AreEqual(1.0, state.Progress);
    }

    [TestMethod]
    public void Countdown_Progress_IsTheShareOfTheWaitThatPassed()
    {
        // Home Assistant shows 20.6% on 2026-12-05: 26 of 126 days.
        var state = DashboardMath.Countdown(s_countdown, new DateOnly(2026, 12, 5));

        Assert.AreEqual(26.0 / 126, state.Progress!.Value, 1e-9);
        Assert.AreEqual(0.0, DashboardMath.Countdown(s_countdown, new DateOnly(2026, 1, 1)).Progress, "before the start, nothing has passed");
        Assert.IsNull(DashboardMath.Countdown(s_countdown with { Start = null }, new DateOnly(2026, 12, 5)).Progress);
    }

    [TestMethod]
    [DataRow(100, "14 weeks and 2 days")]
    [DataRow(14, "2 weeks")]
    [DataRow(8, "1 week and 1 day")]
    [DataRow(6, "Less than a week")]
    public void Weeks_SplitsDaysIntoWeeksAndDays(int days, string expected)
    {
        Assert.AreEqual(expected, CountdownCard.Weeks(days));
    }

    [TestMethod]
    public void CountdownCard_DrawsEachPhaseDifferently()
    {
        var data = DashboardData.Empty(DateTimeOffset.UnixEpoch) with { Countdown = s_countdown };
        var layout = new DashboardLayout("test", [new LayoutSlot("countdown", 10, 44, 780, 190)]);
        byte[] Render(DateOnly today) => DashboardRenderer.RenderPng(
            layout,
            data,
            new RenderContext("TRMNL-003", new DateTimeOffset(today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero), TimeZoneInfo.Utc, null, null));

        var before = Render(s_trip.AddDays(-100));
        var onTheDay = Render(s_trip);
        var after = Render(s_trip.AddDays(2));

        PngAssert.IsOneBitPanelImage(before);
        CollectionAssert.AreNotEqual(before, onTheDay);
        CollectionAssert.AreNotEqual(onTheDay, after);
    }
}
