// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Globalization;
using SkiaSharp;
using TrmnlByos.Dashboard.Drawing;

namespace TrmnlByos.Dashboard.Cards;

/// <summary>
/// Days to go until a date, in large type, with weeks and days, the share of the wait that has
/// passed, and the next milestone. On the day it says so, and after it, it welcomes you home.
/// </summary>
public sealed class CountdownCard : IDashboardCard
{
    /// <summary>A right column narrower than this is left out, and only the number is drawn.</summary>
    private const float MinDetailWidth = 220;

    /// <inheritdoc/>
    public string Id => "countdown";

    /// <inheritdoc/>
    public void Draw(CardContext context)
    {
        var (canvas, card) = (context.Canvas, context.Bounds);
        Chrome.Frame(canvas, card);
        var countdown = context.Data.Countdown;
        if (countdown is null)
        {
            Chrome.Title(canvas, card, "Countdown", glyph: "star");
            Chrome.Hint(canvas, "Set Dashboard:Countdown:Entity", card.Left + Chrome.Padding, card.Top + 64, card.Width - 36);
            return;
        }

        var date = countdown.Date.ToString("ddd, MMM d, yyyy", CultureInfo.InvariantCulture);
        Chrome.Title(canvas, card, countdown.Title, glyph: "star", right: card.Width >= 400 ? date : null);
        var state = DashboardMath.Countdown(countdown, context.Render.Today);
        if (state.Days <= 0)
        {
            DrawHeadline(canvas, card, state.Days == 0 ? "Today's the day!" : "Welcome home", date);
            return;
        }

        using var numberFont = Typography.Bold(card.Height >= 170 ? 104 : 64);
        using var labelFont = Typography.SemiBold(20);
        using var black = Icons.Fill(Icons.Black);
        var number = state.Days.ToString("N0", CultureInfo.InvariantCulture);
        var label = state.Days == 1 ? "day to go" : "days to go";
        var left = card.Left + Chrome.Padding;
        var baseline = card.Bottom - 54;
        canvas.DrawText(number, left, baseline, SKTextAlign.Left, numberFont, black);
        canvas.DrawText(label, left, baseline + 30, SKTextAlign.Left, labelFont, black);

        var detailLeft = left + Math.Max(numberFont.MeasureText(number), labelFont.MeasureText(label)) + 36;
        var detailWidth = card.Right - Chrome.Padding - detailLeft;
        if (detailWidth >= MinDetailWidth)
        {
            DrawDetails(canvas, SKRect.Create(detailLeft, card.Top + 52, detailWidth, card.Height - 64), state);
        }
    }

    /// <summary>Weeks and days, the progress bar, and the milestone, from the top of <paramref name="area"/>.</summary>
    private static void DrawDetails(SKCanvas canvas, SKRect area, CountdownState state)
    {
        using var weeksFont = Typography.SemiBold(22);
        using var textFont = Typography.Regular(16);
        using var black = Icons.Fill(Icons.Black);
        var y = area.Top + 22;
        canvas.DrawText(Typography.Ellipsize(Weeks(state.Days), weeksFont, area.Width), area.Left, y, SKTextAlign.Left, weeksFont, black);

        if (state.Progress is { } progress)
        {
            using var barFill = Icons.Fill(Icons.Mid);
            using var barStroke = Icons.Stroke(Icons.Black, 2);
            var bar = SKRect.Create(area.Left, y + 16, area.Width, 24);
            if (progress > 0)
            {
                canvas.DrawRoundRect(SKRect.Create(bar.Left, bar.Top, Math.Max(8, (float)(bar.Width * progress)), bar.Height), 6, 6, barFill);
            }

            canvas.DrawRoundRect(bar, 6, 6, barStroke);
            var percent = (int)Math.Round(progress * 100);
            canvas.DrawText(
                Typography.Ellipsize(string.Create(CultureInfo.InvariantCulture, $"{percent}% of the wait is behind us"), textFont, area.Width),
                area.Left, bar.Bottom + 24, SKTextAlign.Left, textFont, black);
            y = bar.Bottom + 24;
        }

        if (state.Milestone is { } milestone && state.DaysToMilestone is { } until)
        {
            var noun = milestone == 1 ? "day" : "days";
            var text = until == 0
                ? $"Milestone today: {milestone} {noun} to go!"
                : $"Next milestone: {milestone} {noun} to go, in {until} {(until == 1 ? "day" : "days")}";
            canvas.DrawText(Typography.Ellipsize(text, textFont, area.Width), area.Left, y + 28, SKTextAlign.Left, textFont, black);
        }
    }

    /// <summary>One line in large type, centered, with the date under it.</summary>
    private static void DrawHeadline(SKCanvas canvas, SKRect card, string headline, string date)
    {
        using var headlineFont = Typography.Bold(card.Width >= 500 ? 56 : 32);
        using var dateFont = Typography.Regular(18);
        using var black = Icons.Fill(Icons.Black);
        var middle = card.MidY + 16;
        canvas.DrawText(Typography.Ellipsize(headline, headlineFont, card.Width - 36), card.MidX, middle + 10, SKTextAlign.Center, headlineFont, black);
        canvas.DrawText(date, card.MidX, middle + 44, SKTextAlign.Center, dateFont, black);
    }

    /// <summary>"14 weeks and 2 days", "3 weeks", or "Less than a week".</summary>
    public static string Weeks(int days)
    {
        var (weeks, rest) = (days / 7, days % 7);
        if (weeks == 0)
        {
            return "Less than a week";
        }

        var text = $"{weeks} {(weeks == 1 ? "week" : "weeks")}";
        return rest == 0 ? text : $"{text} and {rest} {(rest == 1 ? "day" : "days")}";
    }
}
