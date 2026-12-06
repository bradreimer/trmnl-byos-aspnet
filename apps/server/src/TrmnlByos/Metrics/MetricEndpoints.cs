// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using Microsoft.Extensions.Options;
using TrmnlByos.Dashboard;
using TrmnlByos.Models;

namespace TrmnlByos.Metrics;

/// <summary><c>POST /api/metrics/{id}</c>: push a reading from a script, a phone shortcut, or a Home Assistant automation.</summary>
internal static class MetricEndpoints
{
    public static void MapMetrics(this WebApplication app)
    {
        app.MapPost("/api/metrics/{id}", Push);
    }

    private static IResult Push(
        string id,
        MetricRequest request,
        MetricStore store,
        IOptionsMonitor<DashboardOptions> options,
        DashboardService dashboards,
        TimeProvider time)
    {
        if (!options.CurrentValue.Metrics.Exists(m => string.Equals(m.Id, id, StringComparison.Ordinal)))
        {
            return Results.NotFound($"No metric \"{id}\". Add it to Dashboard:Metrics first.");
        }

        if (!double.IsFinite(request.value))
        {
            return Results.BadRequest("value must be a finite number");
        }

        var now = time.GetUtcNow();
        var at = request.at ?? now;
        if (at > now.AddMinutes(5) || at < now.AddDays(-MetricStore.RetentionDays))
        {
            return Results.BadRequest($"at must be within the last {MetricStore.RetentionDays} days and not in the future");
        }

        store.Append(id, at, request.value);
        dashboards.Invalidate();
        return Results.Ok(new MetricResponse(id, request.value, at));
    }
}
