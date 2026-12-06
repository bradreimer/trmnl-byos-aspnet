// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using TrmnlByos.Models;
using TrmnlByos.Screens;

namespace TrmnlByos.Tests;

[TestClass]
public class ScreenStoreTests
{
    private readonly ScreenStore m_store = new(TimeProvider.System);

    [TestMethod]
    public void AddImage_SameBytes_KeepsTheSameName()
    {
        var first = m_store.AddImage("A", [1, 2, 3]);
        var second = m_store.AddImage("A", [1, 2, 3]);

        Assert.AreEqual(first, second);
        StringAssert.EndsWith(first, ".png");
    }

    [TestMethod]
    public void AddImage_ThirdImage_DropsTheOldest()
    {
        var oldest = Name(m_store.AddImage("A", [1]));
        var middle = Name(m_store.AddImage("A", [2]));
        var newest = Name(m_store.AddImage("A", [3]));

        Assert.IsNull(m_store.FindImage(oldest));
        Assert.IsNotNull(m_store.FindImage(middle), "the image the device was told about a moment ago stays");
        Assert.IsNotNull(m_store.FindImage(newest));
    }

    [TestMethod]
    public void AddImage_ImageAnotherDeviceHolds_IsKept()
    {
        var shared = Name(m_store.AddImage("A", [1]));
        m_store.AddImage("B", [1]);
        m_store.AddImage("A", [2]);
        m_store.AddImage("A", [3]);

        Assert.IsNotNull(m_store.FindImage(shared));
    }

    [TestMethod]
    public void Record_MissingHeader_KeepsTheLastValue()
    {
        var now = DateTimeOffset.UtcNow;
        m_store.Record(new ScreenInfo("A", now) { Model = "og", BatteryVoltage = 3.9 });

        var updated = m_store.Record(new ScreenInfo("A", now.AddMinutes(5)) { Firmware = "1.8.20" });

        Assert.AreEqual("og", updated.Model);
        Assert.AreEqual(3.9, updated.BatteryVoltage);
        Assert.AreEqual("1.8.20", updated.Firmware);
        Assert.AreEqual(now.AddMinutes(5), updated.LastSeen);
        Assert.AreEqual(1, m_store.Screens.Count);
    }

    private static string Name(string path) => Path.GetFileNameWithoutExtension(path);
}
