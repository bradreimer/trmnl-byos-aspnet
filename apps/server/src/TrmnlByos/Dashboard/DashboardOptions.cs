// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using TrmnlByos.Dashboard.Cards;

namespace TrmnlByos.Dashboard;

/// <summary>
/// Settings for server-drawn dashboards, bound from the <c>Dashboard</c> section. Every source is
/// optional: leave it empty and its cards say "not set up". When no device is mapped to a layout,
/// it shows uploaded images. See docs/specs/dashboards.md.
/// </summary>
public sealed class DashboardOptions
{
    public const string SectionName = "Dashboard";

    /// <summary>Use built-in sample data instead of calling any service. Good for previews.</summary>
    public bool Demo { get; set; }

    /// <summary>IANA time zone for clocks, days, and weeks, such as <c>America/Vancouver</c>. Defaults to the container's zone.</summary>
    public string? TimeZone { get; set; }

    /// <summary>Seconds the device sleeps between polls when it shows a dashboard. At least 60.</summary>
    public int RefreshSeconds { get; set; } = 300;

    /// <summary>Seconds to reuse fetched data before calling the sources again.</summary>
    public int CacheSeconds { get; set; } = 60;

    /// <summary>Devices that show a dashboard.</summary>
    public List<DashboardDevice> Devices { get; set; } = [];

    /// <summary>Your own layouts. A layout here replaces a built-in layout with the same ID.</summary>
    public List<LayoutOptions> Layouts { get; set; } = [];

    /// <summary>Numbers the server keeps history for. See docs/specs/metric-history.md.</summary>
    public List<MetricOptions> Metrics { get; set; } = [];

    /// <summary>Where to get the weather from Open-Meteo.</summary>
    public WeatherOptions Weather { get; set; } = new();

    /// <summary>Home Assistant, for home sensors, the last-activity line, and metric sampling.</summary>
    public HomeAssistantOptions HomeAssistant { get; set; } = new();

    /// <summary>Base URL of the immich-dog-tagger backend, such as <c>http://dog-tagger:8000</c>.</summary>
    public string? DogTaggerUrl { get; set; }

    /// <summary>Base URL of Floppy Schnauzer, such as <c>http://floppy-schnauzer:8080</c>.</summary>
    public string? FloppySchnauzerUrl { get; set; }

    /// <summary>Services to health-check for the <c>services</c> card.</summary>
    public List<ServiceCheck> Services { get; set; } = [];

    /// <summary>A date the <c>countdown</c> card counts down to, read from Home Assistant.</summary>
    public CountdownOptions Countdown { get; set; } = new();
}

public sealed class DashboardDevice
{
    /// <summary>The device ID (MAC address) the firmware sends in the <c>ID</c> header.</summary>
    public string Id { get; set; } = "";

    /// <summary>Name shown in the header bar, such as <c>TRMNL-001</c>.</summary>
    public string? Name { get; set; }

    /// <summary>A built-in layout, such as <c>home</c> or <c>homelab</c>, or one of yours.</summary>
    public string Layout { get; set; } = "home";
}

public sealed class LayoutOptions
{
    public string Id { get; set; } = "";

    public List<SlotOptions> Slots { get; set; } = [];

    public DashboardLayout ToLayout() =>
        new(Id, Slots.Select(s => new LayoutSlot(s.Card, s.X, s.Y, s.Width, s.Height, string.IsNullOrWhiteSpace(s.Option) ? null : s.Option)).ToList());
}

public sealed class SlotOptions
{
    /// <summary>A card ID from <see cref="CardRegistry"/>.</summary>
    public string Card { get; set; } = "";

    public float X { get; set; }

    public float Y { get; set; }

    public float Width { get; set; }

    public float Height { get; set; }

    /// <summary>Passed to the card, such as the metric ID.</summary>
    public string? Option { get; set; }
}

public sealed class MetricOptions
{
    /// <summary>Lowercase letters, digits, and hyphens. Used in <c>POST /api/metrics/{id}</c>.</summary>
    public string Id { get; set; } = "";

    public string Label { get; set; } = "";

    /// <summary>Unit of the values: <c>s</c>, <c>min</c>, or <c>h</c> show as a duration; anything else shows as a number.</summary>
    public string Unit { get; set; } = "";

    /// <summary>Optional Home Assistant entity to sample on each refresh. Leave empty to push values instead.</summary>
    public string? Entity { get; set; }

    /// <summary><c>week</c> or <c>day</c>.</summary>
    public string Bucket { get; set; } = "week";

    /// <summary>Number of bars, 1 to 60.</summary>
    public int Buckets { get; set; } = 8;

    /// <summary>How a bucket's values become one bar: <c>max</c>, <c>mean</c>, <c>last</c>, or <c>sum</c>.</summary>
    public string Aggregate { get; set; } = "max";

    public BucketSize BucketSize => string.Equals(Bucket, "day", StringComparison.OrdinalIgnoreCase) ? BucketSize.Day : BucketSize.Week;
}

public sealed class WeatherOptions
{
    /// <summary>Latitude in degrees. The weather source is off until both coordinates are set.</summary>
    public double? Latitude { get; set; }

    /// <summary>Longitude in degrees.</summary>
    public double? Longitude { get; set; }

    /// <summary>Name shown on the weather card.</summary>
    public string Name { get; set; } = "Home";

    /// <summary><c>celsius</c> or <c>fahrenheit</c>.</summary>
    public string TemperatureUnit { get; set; } = "celsius";

    /// <summary>The Open-Meteo forecast API. Change it only for a self-hosted Open-Meteo.</summary>
    public Uri BaseUrl { get; set; } = new("https://api.open-meteo.com/");

    /// <summary>
    /// More places to fetch the weather for, in the same unit. A <c>weather</c> slot shows one when
    /// its option is the place's ID.
    /// </summary>
    public List<WeatherPlaceOptions> Places { get; set; } = [];

    public bool IsConfigured => Latitude is not null && Longitude is not null;
}

public sealed class WeatherPlaceOptions
{
    /// <summary>Lowercase letters, digits, and hyphens, such as <c>orlando</c>. A <c>weather</c> slot names it as its option.</summary>
    public string Id { get; set; } = "";

    /// <summary>Name shown on the weather card. Defaults to the ID.</summary>
    public string? Name { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }
}

public sealed class CountdownOptions
{
    /// <summary>Title of the <c>countdown</c> card, such as <c>Walt Disney World</c>.</summary>
    public string Title { get; set; } = "Countdown";

    /// <summary>
    /// Home Assistant entity whose state is the date to count down to, as <c>yyyy-MM-dd</c>, such
    /// as an <c>input_datetime</c> with a date only. The countdown is off while it's empty.
    /// </summary>
    public string? Entity { get; set; }

    /// <summary>Optional entity whose state is the date the wait began. It draws the progress bar.</summary>
    public string? StartEntity { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Entity);
}

public sealed class HomeAssistantOptions
{
    /// <summary>Base URL, such as <c>http://homeassistant:8123</c>.</summary>
    public string? BaseUrl { get; set; }

    /// <summary>Long-lived access token. A secret: set it in <c>.env</c> as <c>Dashboard__HomeAssistant__Token</c>.</summary>
    public string? Token { get; set; }

    /// <summary>Sensors listed in the Home card.</summary>
    public List<SensorOptions> Sensors { get; set; } = [];

    /// <summary>Entity whose last change is shown as "last activity", such as <c>binary_sensor.front_door</c>.</summary>
    public string? ActivityEntity { get; set; }

    public string ActivityLabel { get; set; } = "Front door";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(BaseUrl);
}

public sealed class SensorOptions
{
    public string Entity { get; set; } = "";

    public string Label { get; set; } = "";

    /// <summary><c>thermometer</c>, <c>droplet</c>, <c>door</c>, or <c>dot</c>.</summary>
    public string Icon { get; set; } = "dot";
}

public sealed class ServiceCheck
{
    public string Name { get; set; } = "";

    /// <summary>URL that answers 2xx when the service is healthy.</summary>
    public string Url { get; set; } = "";
}
