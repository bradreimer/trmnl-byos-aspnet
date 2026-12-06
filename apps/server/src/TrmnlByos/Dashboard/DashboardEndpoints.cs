// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using TrmnlByos.Dashboard.Cards;
using TrmnlByos.Models;

namespace TrmnlByos.Dashboard;

/// <summary>Dashboard previews, the card list, and the note endpoint.</summary>
internal static class DashboardEndpoints
{
    /// <summary>The longest note, in characters.</summary>
    public const int MaxNoteLength = 280;

    public static void MapDashboards(this WebApplication app)
    {
        // GET /dashboards/{layout}.png: a live preview. ?device=NAME sets the header text.
        app.MapGet("/dashboards/{layout}.png", async (string layout, string? device, DashboardService dashboards, CancellationToken cancellationToken) =>
        {
            if (dashboards.FindLayout(layout) is not { } found)
            {
                return Results.NotFound();
            }

            var png = await dashboards.RenderAsync(found, string.IsNullOrWhiteSpace(device) ? "TRMNL" : device, null, null, cancellationToken).ConfigureAwait(false);
            return Results.File(png, "image/png");
        });

        // GET /api/dashboard/cards: the cards a layout can use.
        app.MapGet("/api/dashboard/cards", () => Results.Ok(CardRegistry.All.Select(c => new { id = c.Id, description = c.Description })));

        // POST /api/dashboard/note { "text": "...", "title": "Doorbell" }: shows a short message for 12 hours.
        app.MapPost("/api/dashboard/note", (NoteRequest note, DashboardService dashboards) =>
        {
            if (string.IsNullOrWhiteSpace(note.text) || note.text.Length > MaxNoteLength)
            {
                return Results.BadRequest($"text is required and must be at most {MaxNoteLength} characters");
            }

            var stored = dashboards.SetNote(note.text, note.title);
            return Results.Ok(new NoteResponse(stored.Text, stored.Title, stored.ReceivedAt));
        });
    }
}
