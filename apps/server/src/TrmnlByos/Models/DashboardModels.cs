// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

namespace TrmnlByos.Models;

/// <summary>Body of <c>POST /api/dashboard/note</c>: a short message to show on dashboards, such as a doorbell compliment.</summary>
public sealed record NoteRequest(
    string text,
    string? title
);

/// <summary>Response of <c>POST /api/dashboard/note</c>.</summary>
public sealed record NoteResponse(
    string text,
    string? title,
    DateTimeOffset received_at
);
