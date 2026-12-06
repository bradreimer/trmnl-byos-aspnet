namespace TrmnlByos.Dashboard;

/// <summary>
/// Settings for server-rendered dashboards, bound from the <c>Dashboard</c> configuration section.
/// When no device is mapped to a layout, the server keeps its original upload-only behavior.
/// </summary>
public sealed class DashboardOptions
{
    public const string SectionName = "Dashboard";

    /// <summary>Use built-in sample data instead of calling any service. Good for previews.</summary>
    public bool Demo { get; set; }

    /// <summary>IANA time zone for clocks and day labels, such as <c>America/Vancouver</c>. Defaults to the container's zone.</summary>
    public string? TimeZone { get; set; }

    /// <summary>Seconds the device sleeps between polls when it shows a dashboard.</summary>
    public int RefreshSeconds { get; set; } = 300;

    /// <summary>Seconds to reuse fetched data before calling the services again.</summary>
    public int CacheSeconds { get; set; } = 60;

    /// <summary>Layout for devices that aren't listed in <see cref="Devices"/>. Leave empty to keep the upload flow for them.</summary>
    public string? DefaultLayout { get; set; }

    /// <summary>Devices that show a rendered dashboard.</summary>
    public List<DashboardDevice> Devices { get; set; } = [];

    public HomeAssistantOptions HomeAssistant { get; set; } = new();

    /// <summary>Base URL of the immich-dog-tagger backend, such as <c>http://dog-tagger:8000</c>.</summary>
    public string? DogTaggerUrl { get; set; }

    /// <summary>Base URL of Floppy Schnauzer, such as <c>http://floppy-schnauzer:8080</c>.</summary>
    public string? FloppySchnauzerUrl { get; set; }

    /// <summary>Services on Schnorbit to health-check for the <c>schnorbit</c> layout.</summary>
    public List<ServiceCheck> Services { get; set; } = [];
}

public sealed class DashboardDevice
{
    /// <summary>The device ID (MAC address) the firmware sends in the <c>ID</c> header.</summary>
    public string Id { get; set; } = "";

    /// <summary>Name shown in the header bar, such as <c>TRMNL-001</c>.</summary>
    public string? Name { get; set; }

    /// <summary><c>home</c> or <c>schnorbit</c>.</summary>
    public string Layout { get; set; } = DashboardLayouts.Home;
}

public sealed class HomeAssistantOptions
{
    /// <summary>Base URL, such as <c>http://homeassistant:8123</c>.</summary>
    public string? BaseUrl { get; set; }

    /// <summary>Long-lived access token. Set it with the <c>Dashboard__HomeAssistant__Token</c> environment variable.</summary>
    public string? Token { get; set; }

    /// <summary>The big number at the top left, with its sparkline and bar chart.</summary>
    public HeroMetricOptions? Hero { get; set; }

    /// <summary>Weather entity, such as <c>weather.home</c>.</summary>
    public string? WeatherEntity { get; set; }

    /// <summary>Sensors listed in the Home card.</summary>
    public List<SensorOptions> Sensors { get; set; } = [];

    /// <summary>Entity whose last change is shown as "last activity", such as <c>binary_sensor.front_door</c>.</summary>
    public string? ActivityEntity { get; set; }

    public string ActivityLabel { get; set; } = "Front door";
}

public sealed class HeroMetricOptions
{
    public string Entity { get; set; } = "";

    public string Label { get; set; } = "";

    /// <summary>Unit of the entity's state: <c>s</c>, <c>min</c> or <c>h</c> show as a duration; anything else shows as a number.</summary>
    public string Unit { get; set; } = "min";

    /// <summary>Number of daily bars in the chart. Home Assistant keeps 10 days of history by default.</summary>
    public int Days { get; set; } = 7;

    /// <summary>How a day's values become one bar: <c>max</c>, <c>mean</c> or <c>last</c>.</summary>
    public string Aggregate { get; set; } = "max";
}

public sealed class SensorOptions
{
    public string Entity { get; set; } = "";

    public string Label { get; set; } = "";

    /// <summary><c>thermometer</c>, <c>droplet</c>, <c>door</c> or <c>dot</c>.</summary>
    public string Icon { get; set; } = "dot";
}

public sealed class ServiceCheck
{
    public string Name { get; set; } = "";

    /// <summary>URL that answers 2xx when the service is healthy.</summary>
    public string Url { get; set; } = "";
}

public static class DashboardLayouts
{
    public const string Home = "home";
    public const string Schnorbit = "schnorbit";

    public static bool IsKnown(string? layout) =>
        string.Equals(layout, Home, StringComparison.OrdinalIgnoreCase)
        || string.Equals(layout, Schnorbit, StringComparison.OrdinalIgnoreCase);
}
