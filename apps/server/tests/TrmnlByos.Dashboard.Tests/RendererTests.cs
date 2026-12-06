// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using TrmnlByos.Dashboard.Cards;

namespace TrmnlByos.Dashboard.Tests;

[TestClass]
public class RendererTests
{
    private static readonly DateTimeOffset s_now = new(2026, 12, 6, 18, 30, 0, TimeSpan.Zero);
    private static readonly RenderContext s_context = new("TRMNL-001", s_now, TimeZoneInfo.Utc, 3.9, -61);

    public static IEnumerable<object[]> Cards => CardRegistry.All.Select(c => new object[] { c.Id });

    [TestMethod]
    [DynamicData(nameof(Cards))]
    public void Card_WithEmptyData_DrawsHintWithoutThrowing(string cardId)
    {
        var png = DashboardRenderer.RenderPng(FullScreen(cardId), DashboardData.Empty(s_now), s_context);

        PngAssert.IsOneBitPanelImage(png);
    }

    [TestMethod]
    [DynamicData(nameof(Cards))]
    public void Card_WithDemoData_Draws(string cardId)
    {
        var png = DashboardRenderer.RenderPng(FullScreen(cardId), DemoData.Create(s_now, TimeZoneInfo.Utc), s_context);

        PngAssert.IsOneBitPanelImage(png);
    }

    [TestMethod]
    public void BuiltInLayouts_RenderDemoData()
    {
        foreach (var layout in Layouts.BuiltIn)
        {
            PngAssert.IsOneBitPanelImage(DashboardRenderer.RenderPng(layout, DemoData.Create(s_now, TimeZoneInfo.Utc), s_context));
        }
    }

    [TestMethod]
    public void Render_IsDeterministic()
    {
        var data = DemoData.Create(s_now, TimeZoneInfo.Utc);

        CollectionAssert.AreEqual(
            DashboardRenderer.RenderPng(Layouts.Home, data, s_context),
            DashboardRenderer.RenderPng(Layouts.Home, data, s_context),
            "the same input must give the same bytes, so the file name only changes when the screen does");
    }

    [TestMethod]
    public void Registry_IdsAreUniqueAndDescribed()
    {
        var ids = CardRegistry.All.Select(c => c.Id).ToList();

        Assert.AreEqual(ids.Count, ids.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.IsTrue(CardRegistry.All.All(c => !string.IsNullOrWhiteSpace(c.Description)));
        Assert.IsNotNull(CardRegistry.Find("METRIC"), "lookup ignores case");
    }

    private static DashboardLayout FullScreen(string cardId) =>
        new("test", [new LayoutSlot(cardId, 10, 44, 780, 426, DemoData.MetricId)]);
}
