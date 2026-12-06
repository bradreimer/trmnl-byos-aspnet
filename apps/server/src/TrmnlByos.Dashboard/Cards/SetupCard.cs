// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using SkiaSharp;
using TrmnlByos.Dashboard.Drawing;

namespace TrmnlByos.Dashboard.Cards;

/// <summary>
/// What a device that isn't mapped to a layout shows: its ID, which the header also shows, and
/// the two settings that map it.
/// </summary>
public sealed class SetupCard : IDashboardCard
{
    /// <inheritdoc/>
    public string Id => "setup";

    /// <inheritdoc/>
    public void Draw(CardContext context)
    {
        var (canvas, card) = (context.Canvas, context.Bounds);
        var deviceId = context.Render.DeviceName;
        Chrome.Frame(canvas, card);
        Chrome.Title(canvas, card, "This TRMNL needs a dashboard", size: 26);

        using var labelFont = Typography.SemiBold(20);
        using var idFont = Typography.Bold(48);
        using var lineFont = Typography.Regular(20);
        using var black = Icons.Fill(Icons.Black);
        var x = card.Left + Chrome.Padding + 8;

        canvas.DrawText("Its ID is", x, card.Top + 100, SKTextAlign.Left, labelFont, black);
        canvas.DrawText(deviceId, x, card.Top + 158, SKTextAlign.Left, idFont, black);
        canvas.DrawText("To show a dashboard, add these lines to .env and restart the server:", x, card.Top + 222, SKTextAlign.Left, lineFont, black);
        canvas.DrawText($"Dashboard__Devices__0__Id={deviceId}", x + 16, card.Top + 262, SKTextAlign.Left, labelFont, black);
        canvas.DrawText("Dashboard__Devices__0__Layout=home", x + 16, card.Top + 292, SKTextAlign.Left, labelFont, black);
        Chrome.Hint(canvas, "Use the next free number in place of 0. Layouts: home, schnorbit, or your own.", x, card.Top + 340, card.Width - 48);
    }
}
