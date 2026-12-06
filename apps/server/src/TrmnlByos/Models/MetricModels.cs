// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

namespace TrmnlByos.Models;

/// <summary>Body of <c>POST /api/metrics/{id}</c>: one reading, in the metric's unit. <c>at</c> defaults to now.</summary>
public sealed record MetricRequest(
    double value,
    DateTimeOffset? at
);

/// <summary>Response of <c>POST /api/metrics/{id}</c>: the stored reading.</summary>
public sealed record MetricResponse(
    string id,
    double value,
    DateTimeOffset at
);
