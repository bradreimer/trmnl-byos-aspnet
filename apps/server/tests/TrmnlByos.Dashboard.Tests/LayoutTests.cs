// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

namespace TrmnlByos.Dashboard.Tests;

[TestClass]
public class LayoutTests
{
    [TestMethod]
    public void BuiltInLayouts_AreValid()
    {
        foreach (var layout in Layouts.BuiltIn)
        {
            var problems = Layouts.Validate(layout);
            Assert.AreEqual(0, problems.Count, $"{layout.Id}: {string.Join("; ", problems)}");
        }
    }

    [TestMethod]
    public void Validate_ReportsUnknownCardTinySlotAndOverflow()
    {
        var layout = new DashboardLayout("bad",
        [
            new LayoutSlot("clock", 10, 44, 100, 100),
            new LayoutSlot("weather", 10, 44, 40, 40),
            new LayoutSlot("weather", 700, 400, 200, 200),
            new LayoutSlot("weather", 10, 0, 100, 100),
        ]);

        var problems = Layouts.Validate(layout);

        Assert.AreEqual(4, problems.Count, string.Join("\n", problems));
    }

    [TestMethod]
    public void Validate_EmptyLayout_IsReported()
    {
        Assert.AreEqual(2, Layouts.Validate(new DashboardLayout("", [])).Count);
    }
}
