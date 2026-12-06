// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace TrmnlByos.Dashboard;

/// <summary>
/// Checks the dashboard settings when the server starts, so a typo stops the container with a
/// clear message instead of drawing a broken screen later. See ADR-003.
/// </summary>
public sealed partial class DashboardOptionsValidator : IValidateOptions<DashboardOptions>
{
    public ValidateOptionsResult Validate(string? name, DashboardOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var problems = Problems(options);
        return problems.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(problems);
    }

    /// <summary>Every problem with the settings, or an empty list.</summary>
    public static IReadOnlyList<string> Problems(DashboardOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var problems = new List<string>();

        if (options.HomeAssistant.IsConfigured && string.IsNullOrWhiteSpace(options.HomeAssistant.Token))
        {
            problems.Add("Dashboard:HomeAssistant:BaseUrl is set, but Dashboard__HomeAssistant__Token is empty. Add the token to .env.");
        }

        if (options.HomeAssistant.IsConfigured && !Uri.TryCreate(options.HomeAssistant.BaseUrl, UriKind.Absolute, out _))
        {
            problems.Add($"Dashboard:HomeAssistant:BaseUrl \"{options.HomeAssistant.BaseUrl}\" isn't an absolute URL.");
        }

        if (options.Weather.Latitude is not null != options.Weather.Longitude is not null)
        {
            problems.Add("Set both Dashboard:Weather:Latitude and Dashboard:Weather:Longitude, or neither.");
        }

        if (options.Weather.Latitude is < -90 or > 90 || options.Weather.Longitude is < -180 or > 180)
        {
            problems.Add("Dashboard:Weather coordinates are out of range.");
        }

        if (options.Weather.TemperatureUnit is not ("celsius" or "fahrenheit"))
        {
            problems.Add("Dashboard:Weather:TemperatureUnit must be celsius or fahrenheit.");
        }

        var metricIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var metric in options.Metrics)
        {
            if (!MetricIdPattern().IsMatch(metric.Id))
            {
                problems.Add($"Metric ID \"{metric.Id}\" must be lowercase letters, digits, and hyphens.");
            }
            else if (!metricIds.Add(metric.Id))
            {
                problems.Add($"Metric ID \"{metric.Id}\" is listed twice.");
            }

            if (metric.Bucket is not ("week" or "day"))
            {
                problems.Add($"Metric \"{metric.Id}\": Bucket must be week or day.");
            }

            if (metric.Buckets is < 1 or > 60)
            {
                problems.Add($"Metric \"{metric.Id}\": Buckets must be 1 to 60.");
            }

            if (!DashboardMath.Aggregates.Contains(metric.Aggregate))
            {
                problems.Add($"Metric \"{metric.Id}\": Aggregate must be one of {string.Join(", ", DashboardMath.Aggregates)}.");
            }

            if (!string.IsNullOrWhiteSpace(metric.Entity) && !options.HomeAssistant.IsConfigured)
            {
                problems.Add($"Metric \"{metric.Id}\" samples {metric.Entity}, but Dashboard:HomeAssistant:BaseUrl is empty.");
            }
        }

        var layoutIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var layout in options.Layouts)
        {
            if (!layoutIds.Add(layout.Id))
            {
                problems.Add($"Layout \"{layout.Id}\" is listed twice.");
            }

            problems.AddRange(TrmnlByos.Dashboard.Layouts.Validate(layout.ToLayout()));
        }

        var known = TrmnlByos.Dashboard.Layouts.BuiltIn.Select(l => l.Id).Concat(options.Layouts.Select(l => l.Id)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var device in options.Devices)
        {
            if (string.IsNullOrWhiteSpace(device.Id))
            {
                problems.Add("A device in Dashboard:Devices has no Id.");
            }

            if (!known.Contains(device.Layout))
            {
                problems.Add($"Device \"{device.Id}\" uses layout \"{device.Layout}\", which doesn't exist. Layouts: {string.Join(", ", known)}.");
            }
        }

        if (!string.IsNullOrWhiteSpace(options.DefaultLayout) && !known.Contains(options.DefaultLayout))
        {
            problems.Add($"Dashboard:DefaultLayout \"{options.DefaultLayout}\" doesn't exist. Layouts: {string.Join(", ", known)}.");
        }

        if (!string.IsNullOrWhiteSpace(options.TimeZone) && !TimeZoneInfo.TryFindSystemTimeZoneById(options.TimeZone, out _))
        {
            problems.Add($"Dashboard:TimeZone \"{options.TimeZone}\" isn't a known time zone.");
        }

        foreach (var check in options.Services)
        {
            if (!Uri.TryCreate(check.Url, UriKind.Absolute, out _))
            {
                problems.Add($"Service \"{check.Name}\" has URL \"{check.Url}\", which isn't absolute.");
            }
        }

        return problems;
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,39}$")]
    private static partial Regex MetricIdPattern();
}
