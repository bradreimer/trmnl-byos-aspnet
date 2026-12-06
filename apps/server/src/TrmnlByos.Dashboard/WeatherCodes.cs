// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

namespace TrmnlByos.Dashboard;

/// <summary>
/// Maps WMO weather interpretation codes, which Open-Meteo returns, to the condition names the
/// weather icons use. The names match Home Assistant's, such as <c>partlycloudy</c>.
/// </summary>
public static class WeatherCodes
{
    /// <summary>Returns the condition for a WMO code. Clear sky is <c>clear-night</c> when <paramref name="isDay"/> is false.</summary>
    public static string ToCondition(int code, bool isDay = true) => code switch
    {
        0 => isDay ? "sunny" : "clear-night",
        1 or 2 => "partlycloudy",
        3 => "cloudy",
        45 or 48 => "fog",
        51 or 53 or 55 or 56 or 57 => "rainy",
        61 or 63 or 80 or 81 => "rainy",
        65 or 82 => "pouring",
        66 or 67 => "snowy-rainy",
        71 or 73 or 75 or 77 or 85 or 86 => "snowy",
        95 or 96 or 99 => "lightning-rainy",
        _ => "cloudy",
    };
}
