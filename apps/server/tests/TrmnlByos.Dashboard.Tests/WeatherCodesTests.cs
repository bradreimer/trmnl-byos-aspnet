// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

namespace TrmnlByos.Dashboard.Tests;

[TestClass]
public class WeatherCodesTests
{
    [TestMethod]
    [DataRow(0, true, "sunny")]
    [DataRow(0, false, "clear-night")]
    [DataRow(2, true, "partlycloudy")]
    [DataRow(3, true, "cloudy")]
    [DataRow(45, true, "fog")]
    [DataRow(61, true, "rainy")]
    [DataRow(82, true, "pouring")]
    [DataRow(67, true, "snowy-rainy")]
    [DataRow(75, true, "snowy")]
    [DataRow(95, true, "lightning-rainy")]
    [DataRow(1234, true, "cloudy")]
    public void ToCondition_MapsWmoCodes(int code, bool isDay, string expected)
    {
        Assert.AreEqual(expected, WeatherCodes.ToCondition(code, isDay));
    }
}
