// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Globalization;
using SkiaSharp;
using TrmnlByos.Dashboard.Drawing;

namespace TrmnlByos.Dashboard.Cards;

/// <summary>
/// Current conditions, today's high and low, and the next 5 days. An empty option shows the home
/// weather; an option names one of <c>Dashboard:Weather:Places</c>, such as <c>orlando</c>.
/// </summary>
public sealed class WeatherCard : IDashboardCard
{
    /// <inheritdoc/>
    public string Id => "weather";

    /// <inheritdoc/>
    public void Draw(CardContext context)
    {
        var (canvas, card) = (context.Canvas, context.Bounds);
        Chrome.Frame(canvas, card);
        var weather = string.IsNullOrWhiteSpace(context.Option)
            ? context.Data.Weather
            : context.Data.Places.GetValueOrDefault(context.Option);
        using var conditionFont = Typography.SemiBold(24);
        using var subFont = Typography.Regular(15);
        using var tempFont = Typography.Bold(38);
        using var dayFont = Typography.SemiBold(14);
        using var smallFont = Typography.Regular(13);
        using var black = Icons.Fill(Icons.Black);

        if (weather is null)
        {
            canvas.DrawText("Weather", card.Left + Chrome.Padding, card.Top + 32, SKTextAlign.Left, conditionFont, black);
            var hint = string.IsNullOrWhiteSpace(context.Option) ? "Set Dashboard:Weather" : $"Set Dashboard:Weather:Places for \"{context.Option}\"";
            Chrome.Hint(canvas, hint, card.Left + Chrome.Padding, card.Top + 60, card.Width - 36);
            return;
        }

        Icons.Weather(canvas, weather.Condition, card.Left + 50, card.Top + 56, 72);
        canvas.DrawText(Pretty(weather.Condition), card.Left + 96, card.Top + 50, SKTextAlign.Left, conditionFont, black);
        canvas.DrawText(Typography.Ellipsize(weather.Location, subFont, 110), card.Left + 96, card.Top + 72, SKTextAlign.Left, subFont, black);

        var degree = weather.Unit.StartsWith('°') ? "°" : " " + weather.Unit;
        canvas.DrawText(Chrome.Temperature(weather.Temperature) + degree, card.Right - 16, card.Top + 52, SKTextAlign.Right, tempFont, black);
        canvas.DrawText($"{Chrome.Temperature(weather.High)}° / {Chrome.Temperature(weather.Low)}°", card.Right - 16, card.Top + 76, SKTextAlign.Right, subFont, black);

        if (card.Height < 200)
        {
            return;
        }

        using var divider = Icons.Stroke(Icons.Black, 1);
        canvas.DrawLine(card.Left + 14, card.Top + 98, card.Right - 14, card.Top + 98, divider);

        var today = context.Render.Today;
        var days = weather.Forecast.Where(f => f.Day > today).Take(5).ToList();
        var column = (card.Width - 16) / 5;
        for (var i = 0; i < days.Count; i++)
        {
            var cx = card.Left + 8 + (column * (i + 0.5f));
            canvas.DrawText(days[i].Day.ToString("ddd", CultureInfo.InvariantCulture), cx, card.Top + 122, SKTextAlign.Center, dayFont, black);
            Icons.Weather(canvas, days[i].Condition, cx, card.Top + 156, 42);
            canvas.DrawText($"{Chrome.Temperature(days[i].High)}°", cx, card.Top + 196, SKTextAlign.Center, dayFont, black);
            canvas.DrawText($"{Chrome.Temperature(days[i].Low)}°", cx, card.Top + 214, SKTextAlign.Center, smallFont, black);
        }
    }

    private static string Pretty(string condition) => condition.ToLowerInvariant() switch
    {
        "clear-night" => "Clear",
        "partlycloudy" => "Partly cloudy",
        "lightning-rainy" => "Storms",
        "snowy-rainy" => "Sleet",
        "windy-variant" => "Windy",
        "" => "—",
        _ => char.ToUpperInvariant(condition[0]) + condition[1..],
    };
}
