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
    public void SetupLayout_IsValidAndShowsTheDeviceId()
    {
        Assert.AreEqual(0, Layouts.Validate(Layouts.Setup).Count);
        var empty = DashboardData.Empty(s_now);

        var one = DashboardRenderer.RenderPng(Layouts.Setup, empty, s_context with { DeviceName = "AA:BB:CC:DD:EE:01" });
        var other = DashboardRenderer.RenderPng(Layouts.Setup, empty, s_context with { DeviceName = "AA:BB:CC:DD:EE:02" });

        PngAssert.IsOneBitPanelImage(one);
        CollectionAssert.AreNotEqual(one, other, "the ID is drawn on the screen");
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
    public void ServicesCard_Option_SetsTheTitle()
    {
        var data = DemoData.Create(s_now, TimeZoneInfo.Utc);
        DashboardLayout Services(string? option) => new("test", [new LayoutSlot("services", 10, 44, 780, 426, option)]);

        var empty = DashboardRenderer.RenderPng(Services(null), data, s_context);
        var services = DashboardRenderer.RenderPng(Services("Services"), data, s_context);
        var named = DashboardRenderer.RenderPng(Services("My server"), data, s_context);

        CollectionAssert.AreEqual(empty, services, "an empty option draws the default title");
        CollectionAssert.AreNotEqual(services, named, "the option is drawn as the title");
    }

    [TestMethod]
    public void WeatherCard_Option_ShowsThatPlace()
    {
        var data = DemoData.Create(s_now, TimeZoneInfo.Utc);
        DashboardLayout Weather(string? option) => new("test", [new LayoutSlot("weather", 490, 44, 300, 230, option)]);

        var home = DashboardRenderer.RenderPng(Weather(null), data, s_context);
        var away = DashboardRenderer.RenderPng(Weather(DemoData.PlaceId), data, s_context);
        var missing = DashboardRenderer.RenderPng(Weather("nowhere"), data, s_context);

        CollectionAssert.AreNotEqual(home, away, "the option picks the place's forecast");
        CollectionAssert.AreNotEqual(away, missing, "an unknown place draws a hint");
    }

    [TestMethod]
    public void Registry_IdsAreUnique()
    {
        var ids = CardRegistry.All.Select(c => c.Id).ToList();

        Assert.AreEqual(ids.Count, ids.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.IsNotNull(CardRegistry.Find("METRIC"), "lookup ignores case");
    }

    private static DashboardLayout FullScreen(string cardId) =>
        new("test", [new LayoutSlot(cardId, 10, 44, 780, 426, DemoData.MetricId)]);
}
