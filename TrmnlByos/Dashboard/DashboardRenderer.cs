using System.Globalization;
using SkiaSharp;

namespace TrmnlByos.Dashboard;

/// <summary>Who the image is for and when, shown in the header bar.</summary>
public sealed record RenderContext(string DeviceName, DateTimeOffset Now, TimeZoneInfo Zone, double? BatteryVolts, int? WifiRssi);

/// <summary>
/// Draws a dashboard on an 800×480 canvas and encodes it as a 1-bit PNG for TRMNL.
/// Layout <c>home</c> follows the phone dashboard (hero timer, daily bars, weather, home sensors);
/// layout <c>schnorbit</c> shows service health, the pack from immich-dog-tagger and Floppy Schnauzer scores.
/// </summary>
public sealed class DashboardRenderer : IDisposable
{
    public const int Width = 800;
    public const int Height = 480;

    private const float s_margin = 10;
    private const float s_gap = 10;
    private const float s_headerHeight = 34;
    private const float s_radius = 14;
    private const float s_border = 2;

    private readonly SKTypeface m_regular;
    private readonly SKTypeface m_semiBold;
    private readonly SKTypeface m_bold;
    private readonly SKTypeface m_italic;

    public DashboardRenderer()
    {
        m_regular = LoadFont("Inter-Regular.otf");
        m_semiBold = LoadFont("Inter-SemiBold.otf");
        m_bold = LoadFont("Inter-Bold.otf");
        m_italic = LoadFont("Inter-Italic.otf");
    }

    public byte[] RenderPng(DashboardSnapshot snapshot, string layout, RenderContext context)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(Width, Height, SKColorType.Rgba8888, SKAlphaType.Unpremul));
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.White);
            DrawHeader(canvas, context);

            if (string.Equals(layout, DashboardLayouts.Schnorbit, StringComparison.OrdinalIgnoreCase))
            {
                DrawSchnorbitLayout(canvas, snapshot, context);
            }
            else
            {
                DrawHomeLayout(canvas, snapshot, context);
            }
        }

        return MonochromePng.Encode(bitmap.GetPixelSpan(), Width, Height);
    }

    public void Dispose()
    {
        m_regular.Dispose();
        m_semiBold.Dispose();
        m_bold.Dispose();
        m_italic.Dispose();
    }

    // ---- Layouts ----

    private void DrawHomeLayout(SKCanvas canvas, DashboardSnapshot data, RenderContext context)
    {
        var top = s_headerHeight + s_gap;
        var bottom = Height - s_margin;
        const float leftWidth = 470;
        var left = SKRect.Create(s_margin, top, leftWidth, 0);
        var rightX = s_margin + leftWidth + s_gap;
        var rightWidth = Width - s_margin - rightX;

        var hero = SKRect.Create(left.Left, top, leftWidth, 150);
        var bars = new SKRect(left.Left, hero.Bottom + s_gap, left.Left + leftWidth, bottom);
        var weather = SKRect.Create(rightX, top, rightWidth, 230);
        var home = new SKRect(rightX, weather.Bottom + s_gap, rightX + rightWidth, bottom);

        DrawHero(canvas, hero, data.Hero);
        DrawDailyBars(canvas, bars, data.Hero, context);
        DrawWeather(canvas, weather, data.Weather, context);
        DrawHome(canvas, home, data, context);
    }

    private void DrawSchnorbitLayout(SKCanvas canvas, DashboardSnapshot data, RenderContext context)
    {
        var top = s_headerHeight + s_gap;
        var bottom = Height - s_margin;
        const float leftWidth = 370;
        var services = new SKRect(s_margin, top, s_margin + leftWidth, bottom);
        var rightX = s_margin + leftWidth + s_gap;
        var pack = new SKRect(rightX, top, Width - s_margin, top + 250);
        var scores = new SKRect(rightX, pack.Bottom + s_gap, Width - s_margin, bottom);

        DrawServices(canvas, services, data.Services);
        DrawPack(canvas, pack, data.Pack);
        DrawScores(canvas, scores, data.WeeklyScores, data.Note, context);
    }

    // ---- Header ----

    private void DrawHeader(SKCanvas canvas, RenderContext context)
    {
        using var black = Icons.Fill(Icons.Black);
        canvas.DrawRect(0, 0, Width, s_headerHeight, black);

        var local = TimeZoneInfo.ConvertTime(context.Now, context.Zone);
        using var nameFont = Font(m_bold, 18);
        using var textFont = Font(m_semiBold, 16);
        using var white = Icons.Fill(Icons.White);

        canvas.DrawText(context.DeviceName, s_margin + 6, 24, SKTextAlign.Left, nameFont, white);
        canvas.DrawText(local.ToString("dddd, MMMM d", CultureInfo.InvariantCulture), Width / 2f, 24, SKTextAlign.Center, textFont, white);

        var status = $"Updated {local.ToString("h:mm tt", CultureInfo.InvariantCulture)}";
        var rightEdge = Width - s_margin - 6;
        if (context.BatteryVolts is > 0 and var volts)
        {
            var percent = DashboardMath.BatteryPercent(volts);
            var batteryText = $"{percent}%";
            canvas.DrawText(batteryText, rightEdge, 24, SKTextAlign.Right, textFont, white);
            var textWidth = textFont.MeasureText(batteryText);
            DrawBattery(canvas, rightEdge - textWidth - 34, 10, percent);
            rightEdge -= textWidth + 46;
        }

        canvas.DrawText(status, rightEdge, 24, SKTextAlign.Right, textFont, white);
    }

    private static void DrawBattery(SKCanvas canvas, float x, float y, int percent)
    {
        using var stroke = Icons.Stroke(Icons.White, 2);
        using var fill = Icons.Fill(Icons.White);
        canvas.DrawRect(SKRect.Create(x, y, 26, 14), stroke);
        canvas.DrawRect(SKRect.Create(x + 26, y + 4, 3, 6), fill);
        canvas.DrawRect(SKRect.Create(x + 3, y + 3, 20 * percent / 100f, 8), fill);
    }

    // ---- Home layout cards ----

    private void DrawHero(SKCanvas canvas, SKRect card, HeroMetric? hero)
    {
        DrawCard(canvas, card);
        using var labelFont = Font(m_semiBold, 20);
        using var valueFont = Font(m_bold, 56);
        using var black = Icons.Fill(Icons.Black);

        if (hero is null)
        {
            canvas.DrawText("Hero metric", card.Left + 18, card.Top + 32, SKTextAlign.Left, labelFont, black);
            DrawMuted(canvas, "Set Dashboard:HomeAssistant:Hero", card.Left + 18, card.Top + 92);
            return;
        }

        canvas.DrawText(hero.Label, card.Left + 18, card.Top + 32, SKTextAlign.Left, labelFont, black);
        Icons.Glyph(canvas, "clock", card.Right - 30, card.Top + 26, 26);
        var value = hero.IsDuration ? DashboardMath.FormatDuration(hero.Value) : DashboardMath.FormatNumber(hero.Value);
        if (!hero.IsDuration && !string.IsNullOrEmpty(hero.Unit))
        {
            value += " " + hero.Unit;
        }

        canvas.DrawText(value, card.Left + 16, card.Top + 92, SKTextAlign.Left, valueFont, black);

        // Sparkline across the bottom of the card: the last 24 hours, like the phone view.
        var area = new SKRect(card.Left + s_border, card.Top + 104, card.Right - s_border, card.Bottom - 8);
        DrawSparkline(canvas, area, hero.Trend);
    }

    private static void DrawSparkline(SKCanvas canvas, SKRect area, IReadOnlyList<double> values)
    {
        var finite = values.Where(double.IsFinite).ToList();
        if (finite.Count < 2)
        {
            return;
        }

        var min = finite.Min();
        var max = finite.Max();
        var range = max - min < 1e-9 ? 1 : max - min;
        var points = new SKPoint[finite.Count];
        for (var i = 0; i < finite.Count; i++)
        {
            points[i] = new SKPoint(
                area.Left + 10 + (area.Width - 20) * i / (finite.Count - 1),
                area.Bottom - (float)((finite[i] - min) / range) * area.Height);
        }

        using var lineBuilder = new SKPathBuilder();
        lineBuilder.AddPoly(points, close: false);
        using var line = lineBuilder.Detach();

        using var fillBuilder = new SKPathBuilder();
        fillBuilder.AddPoly([.. points, new SKPoint(area.Right - 10, area.Bottom), new SKPoint(area.Left + 10, area.Bottom)], close: true);
        using var fillPath = fillBuilder.Detach();
        using var fill = Icons.Fill(Icons.Light);
        canvas.DrawPath(fillPath, fill);
        using var stroke = Icons.Stroke(Icons.Black, 3);
        canvas.DrawPath(line, stroke);
    }

    private void DrawDailyBars(SKCanvas canvas, SKRect card, HeroMetric? hero, RenderContext context)
    {
        DrawCard(canvas, card);
        using var titleFont = Font(m_semiBold, 16);
        using var axisFont = Font(m_regular, 13);
        using var valueFont = Font(m_semiBold, 13);
        using var black = Icons.Fill(Icons.Black);

        if (hero is null || hero.Daily.Count == 0 || hero.Daily.All(d => !double.IsFinite(d.Value)))
        {
            canvas.DrawText("Daily history", card.Left + 18, card.Top + 28, SKTextAlign.Left, titleFont, black);
            DrawMuted(canvas, "No history yet", card.Left + 18, card.Top + 60);
            return;
        }

        var aggregateLabel = hero.Aggregate.ToLowerInvariant() switch
        {
            "mean" or "avg" or "average" => "daily average",
            "last" => "end of day",
            _ => "daily max",
        };
        var unitLabel = hero.IsDuration ? "min" : hero.Unit ?? "";
        canvas.DrawText($"{hero.Label} · {aggregateLabel}" + (unitLabel.Length > 0 ? $" ({unitLabel})" : ""), card.Left + 18, card.Top + 28, SKTextAlign.Left, titleFont, black);

        var plot = new SKRect(card.Left + 48, card.Top + 56, card.Right - 18, card.Bottom - 32);
        var max = hero.Daily.Where(d => double.IsFinite(d.Value)).Max(d => d.Value);
        var step = DashboardMath.NiceStep(max);
        var axisMax = Math.Ceiling(max / step) * step;
        if (axisMax <= 0)
        {
            axisMax = 1;
        }

        // Gridlines and y labels, from a zero baseline so bar heights compare honestly.
        using var grid = Icons.Stroke(Icons.Mid, 1);
        for (var tick = 0.0; tick <= axisMax + step / 2; tick += step)
        {
            var y = plot.Bottom - (float)(tick / axisMax) * plot.Height;
            canvas.DrawLine(plot.Left, y, plot.Right, y, grid);
            canvas.DrawText(DashboardMath.FormatNumber(tick), plot.Left - 8, y + 4, SKTextAlign.Right, axisFont, black);
        }

        using var baseline = Icons.Stroke(Icons.Black, 2);
        canvas.DrawLine(plot.Left, plot.Bottom, plot.Right, plot.Bottom, baseline);

        var count = hero.Daily.Count;
        var slot = plot.Width / count;
        var barWidth = Math.Min(44, slot * 0.68f);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(context.Now, context.Zone).DateTime);
        using var barFill = Icons.Fill(Icons.Mid);
        using var todayFill = Icons.Fill(Icons.Black);
        using var barStroke = Icons.Stroke(Icons.Black, 2);
        for (var i = 0; i < count; i++)
        {
            var day = hero.Daily[i];
            var cx = plot.Left + slot * (i + 0.5f);
            var label = count <= 7
                ? day.Day.ToString("ddd", CultureInfo.InvariantCulture)
                : day.Day.ToString("MMM d", CultureInfo.InvariantCulture);
            if (count <= 7 || i % 2 == count % 2 - 1 || i == count - 1)
            {
                canvas.DrawText(day.Day == today ? "Today" : label, cx, plot.Bottom + 20, SKTextAlign.Center, axisFont, black);
            }

            if (!double.IsFinite(day.Value))
            {
                continue;
            }

            var height = (float)(day.Value / axisMax) * plot.Height;
            var bar = new SKRect(cx - barWidth / 2, plot.Bottom - height, cx + barWidth / 2, plot.Bottom);
            using var shape = new SKRoundRect();
            shape.SetRectRadii(bar, [new SKPoint(6, 6), new SKPoint(6, 6), SKPoint.Empty, SKPoint.Empty]);
            canvas.DrawRoundRect(shape, day.Day == today ? todayFill : barFill);
            canvas.DrawRoundRect(shape, barStroke);

            var valueText = hero.IsDuration ? Math.Round(day.Value).ToString(CultureInfo.InvariantCulture) : DashboardMath.FormatNumber(day.Value);
            canvas.DrawText(valueText, cx, bar.Top - 6, SKTextAlign.Center, valueFont, black);
        }
    }

    private void DrawWeather(SKCanvas canvas, SKRect card, WeatherInfo? weather, RenderContext context)
    {
        DrawCard(canvas, card);
        using var conditionFont = Font(m_semiBold, 24);
        using var subFont = Font(m_regular, 15);
        using var tempFont = Font(m_bold, 38);
        using var dayFont = Font(m_semiBold, 14);
        using var smallFont = Font(m_regular, 13);
        using var black = Icons.Fill(Icons.Black);

        if (weather is null)
        {
            canvas.DrawText("Weather", card.Left + 18, card.Top + 32, SKTextAlign.Left, conditionFont, black);
            DrawMuted(canvas, "Set WeatherEntity", card.Left + 18, card.Top + 60);
            return;
        }

        Icons.Weather(canvas, weather.Condition, card.Left + 50, card.Top + 56, 72);
        canvas.DrawText(PrettyCondition(weather.Condition), card.Left + 96, card.Top + 50, SKTextAlign.Left, conditionFont, black);
        canvas.DrawText(Ellipsize(weather.Location, subFont, 110), card.Left + 96, card.Top + 72, SKTextAlign.Left, subFont, black);

        var degree = weather.Unit.StartsWith('°') ? "°" : " " + weather.Unit;
        canvas.DrawText(FormatTemp(weather.Temperature) + degree, card.Right - 16, card.Top + 52, SKTextAlign.Right, tempFont, black);
        canvas.DrawText($"{FormatTemp(weather.High)}° / {FormatTemp(weather.Low)}°", card.Right - 16, card.Top + 76, SKTextAlign.Right, subFont, black);

        using var divider = Icons.Stroke(Icons.Black, 1);
        canvas.DrawLine(card.Left + 14, card.Top + 98, card.Right - 14, card.Top + 98, divider);

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(context.Now, context.Zone).DateTime);
        var days = weather.Forecast.Where(f => f.Day > today).Take(5).ToList();
        if (days.Count == 0)
        {
            days = weather.Forecast.Take(5).ToList();
        }

        var column = (card.Width - 16) / 5;
        for (var i = 0; i < days.Count; i++)
        {
            var cx = card.Left + 8 + column * (i + 0.5f);
            canvas.DrawText(days[i].Day.ToString("ddd", CultureInfo.InvariantCulture), cx, card.Top + 122, SKTextAlign.Center, dayFont, black);
            Icons.Weather(canvas, days[i].Condition, cx, card.Top + 156, 42);
            canvas.DrawText($"{FormatTemp(days[i].High)}°", cx, card.Top + 196, SKTextAlign.Center, dayFont, black);
            canvas.DrawText($"{FormatTemp(days[i].Low)}°", cx, card.Top + 214, SKTextAlign.Center, smallFont, black);
        }
    }

    private void DrawHome(SKCanvas canvas, SKRect card, DashboardSnapshot data, RenderContext context)
    {
        DrawCard(canvas, card);
        using var titleFont = Font(m_semiBold, 18);
        using var rowFont = Font(m_regular, 16);
        using var valueFont = Font(m_semiBold, 16);
        using var quoteFont = Font(m_italic, 14);
        using var black = Icons.Fill(Icons.Black);

        Icons.Glyph(canvas, "house", card.Left + 26, card.Top + 22, 22);
        canvas.DrawText("Home", card.Left + 44, card.Top + 28, SKTextAlign.Left, titleFont, black);

        const float rowHeight = 28;
        var y = card.Top + 40;
        var rows = data.Sensors.Take(data.Activity is null ? 4 : 3).ToList();
        foreach (var sensor in rows)
        {
            Icons.Glyph(canvas, sensor.Icon, card.Left + 26, y + rowHeight / 2, 18);
            canvas.DrawText(Ellipsize(sensor.Label, rowFont, 150), card.Left + 44, y + 19, SKTextAlign.Left, rowFont, black);
            canvas.DrawText(sensor.Value, card.Right - 16, y + 19, SKTextAlign.Right, valueFont, black);
            y += rowHeight;
        }

        if (data.Activity is { } activity)
        {
            Icons.Glyph(canvas, "door", card.Left + 26, y + rowHeight / 2, 18);
            canvas.DrawText(Ellipsize(activity.Label, rowFont, 150), card.Left + 44, y + 19, SKTextAlign.Left, rowFont, black);
            canvas.DrawText(DashboardMath.FormatAgo(activity.LastChanged, context.Now), card.Right - 16, y + 19, SKTextAlign.Right, valueFont, black);
            y += rowHeight;
        }

        if (rows.Count == 0 && data.Activity is null)
        {
            DrawMuted(canvas, "Add sensors in Dashboard:HomeAssistant", card.Left + 18, y + 20);
        }

        // A fresh doorbell compliment (or any pushed note) gets the last line.
        if (data.Note is { } note && context.Now - note.ReceivedAt < TimeSpan.FromHours(12) && y + 24 < card.Bottom)
        {
            var text = $"“{note.Text}”";
            canvas.DrawText(Ellipsize(text, quoteFont, card.Width - 32), card.Left + 16, card.Bottom - 12, SKTextAlign.Left, quoteFont, black);
        }
    }

    // ---- Schnorbit layout cards ----

    private void DrawServices(SKCanvas canvas, SKRect card, IReadOnlyList<ServiceStatus> services)
    {
        DrawCard(canvas, card);
        using var titleFont = Font(m_semiBold, 20);
        using var countFont = Font(m_semiBold, 16);
        using var rowFont = Font(m_regular, 17);
        using var valueFont = Font(m_semiBold, 15);
        using var black = Icons.Fill(Icons.Black);

        canvas.DrawText("Schnorbit", card.Left + 18, card.Top + 32, SKTextAlign.Left, titleFont, black);
        if (services.Count == 0)
        {
            DrawMuted(canvas, "Add checks in Dashboard:Services", card.Left + 18, card.Top + 64);
            return;
        }

        var up = services.Count(s => s.IsUp);
        canvas.DrawText($"{up} of {services.Count} up", card.Right - 18, card.Top + 32, SKTextAlign.Right, countFont, black);

        using var divider = Icons.Stroke(Icons.Black, 1);
        canvas.DrawLine(card.Left + 14, card.Top + 46, card.Right - 14, card.Top + 46, divider);

        var rowHeight = Math.Min(40f, (card.Height - 60) / Math.Max(1, services.Count));
        var y = card.Top + 52;
        using var upFill = Icons.Fill(Icons.Black);
        using var white = Icons.Fill(Icons.White);
        using var downStroke = Icons.Stroke(Icons.White, 2);
        // Down services first, as solid black bands, so a problem is readable across the room.
        foreach (var service in services.OrderBy(s => s.IsUp).Take((int)((card.Height - 60) / rowHeight)))
        {
            var cy = y + rowHeight / 2;
            var text = black;
            if (service.IsUp)
            {
                canvas.DrawCircle(card.Left + 28, cy, 7, upFill);
            }
            else
            {
                canvas.DrawRoundRect(new SKRect(card.Left + 8, y + 2, card.Right - 8, y + rowHeight - 2), 8, 8, black);
                canvas.DrawCircle(card.Left + 28, cy, 7, downStroke);
                canvas.DrawLine(card.Left + 23, cy - 5, card.Left + 33, cy + 5, downStroke);
                text = white;
            }

            canvas.DrawText(Ellipsize(service.Name, rowFont, card.Width - 150), card.Left + 46, cy + 6, SKTextAlign.Left, rowFont, text);
            var status = service.IsUp ? $"{service.LatencyMs} ms" : "DOWN";
            canvas.DrawText(status, card.Right - 18, cy + 6, SKTextAlign.Right, valueFont, text);
            y += rowHeight;
        }
    }

    private void DrawPack(SKCanvas canvas, SKRect card, PackStats? pack)
    {
        DrawCard(canvas, card);
        using var titleFont = Font(m_semiBold, 20);
        using var subFont = Font(m_regular, 15);
        using var nameFont = Font(m_semiBold, 16);
        using var valueFont = Font(m_regular, 15);
        using var black = Icons.Fill(Icons.Black);

        Icons.Glyph(canvas, "paw", card.Left + 28, card.Top + 25, 24);
        canvas.DrawText("The pack", card.Left + 48, card.Top + 32, SKTextAlign.Left, titleFont, black);
        if (pack is null)
        {
            DrawMuted(canvas, "Set Dashboard:DogTaggerUrl", card.Left + 18, card.Top + 64);
            return;
        }

        var percent = pack.Detected == 0 ? 0 : (int)Math.Round(100.0 * pack.Identified / pack.Detected);
        canvas.DrawText($"{pack.Identified:N0} of {pack.Detected:N0} named ({percent}%)", card.Right - 18, card.Top + 32, SKTextAlign.Right, subFont, black);

        if (pack.TopPets.Count == 0)
        {
            DrawMuted(canvas, "No named pets yet", card.Left + 18, card.Top + 70);
            return;
        }

        var maxPhotos = Math.Max(1, pack.TopPets.Max(p => p.Photos));
        const float nameWidth = 96;
        const float valueWidth = 64;
        var barLeft = card.Left + 18 + nameWidth;
        var barRight = card.Right - 18 - valueWidth;
        var rowHeight = (card.Height - 60) / 5;
        var y = card.Top + 52;
        using var barFill = Icons.Fill(Icons.Mid);
        using var barStroke = Icons.Stroke(Icons.Black, 2);
        foreach (var pet in pack.TopPets)
        {
            var cy = y + rowHeight / 2;
            canvas.DrawText(Ellipsize(pet.Name, nameFont, nameWidth - 8), card.Left + 18, cy + 6, SKTextAlign.Left, nameFont, black);
            var width = Math.Max(4, (barRight - barLeft) * pet.Photos / maxPhotos);
            var bar = SKRect.Create(barLeft, cy - 10, width, 20);
            canvas.DrawRoundRect(bar, 4, 4, barFill);
            canvas.DrawRoundRect(bar, 4, 4, barStroke);
            canvas.DrawText(pet.Photos.ToString("N0", CultureInfo.InvariantCulture), card.Right - 18, cy + 6, SKTextAlign.Right, valueFont, black);
            y += rowHeight;
        }
    }

    private void DrawScores(SKCanvas canvas, SKRect card, IReadOnlyList<ScoreRow> scores, VisitorNote? note, RenderContext context)
    {
        DrawCard(canvas, card);
        using var titleFont = Font(m_semiBold, 20);
        using var rankFont = Font(m_bold, 16);
        using var nameFont = Font(m_regular, 18);
        using var scoreFont = Font(m_bold, 22);
        using var quoteFont = Font(m_italic, 14);
        using var black = Icons.Fill(Icons.Black);
        using var white = Icons.Fill(Icons.White);

        canvas.DrawText("Floppy Schnauzer · this week", card.Left + 18, card.Top + 32, SKTextAlign.Left, titleFont, black);
        var y = card.Top + 48;
        if (scores.Count == 0)
        {
            DrawMuted(canvas, "No scores yet this week. Go flap!", card.Left + 18, y + 24);
        }

        for (var i = 0; i < scores.Count; i++)
        {
            var cy = y + 16 + i * 30;
            canvas.DrawCircle(card.Left + 30, cy - 6, 12, black);
            canvas.DrawText((i + 1).ToString(CultureInfo.InvariantCulture), card.Left + 30, cy, SKTextAlign.Center, rankFont, white);
            canvas.DrawText(Ellipsize(scores[i].Name, nameFont, card.Width - 140), card.Left + 52, cy, SKTextAlign.Left, nameFont, black);
            canvas.DrawText(scores[i].Score.ToString(CultureInfo.InvariantCulture), card.Right - 18, cy + 2, SKTextAlign.Right, scoreFont, black);
        }

        if (note is not null && context.Now - note.ReceivedAt < TimeSpan.FromHours(12))
        {
            var prefix = note.Title is null ? "" : note.Title + ": ";
            canvas.DrawText(Ellipsize($"{prefix}“{note.Text}”", quoteFont, card.Width - 32), card.Left + 16, card.Bottom - 12, SKTextAlign.Left, quoteFont, black);
        }
    }

    // ---- Drawing helpers ----

    private static void DrawCard(SKCanvas canvas, SKRect rect)
    {
        using var fill = Icons.Fill(Icons.White);
        using var stroke = Icons.Stroke(Icons.Black, s_border);
        var inset = new SKRect(rect.Left + s_border / 2, rect.Top + s_border / 2, rect.Right - s_border / 2, rect.Bottom - s_border / 2);
        canvas.DrawRoundRect(inset, s_radius, s_radius, fill);
        canvas.DrawRoundRect(inset, s_radius, s_radius, stroke);
    }

    private void DrawMuted(SKCanvas canvas, string text, float x, float y)
    {
        using var font = Font(m_italic, 15);
        using var black = Icons.Fill(Icons.Black);
        canvas.DrawText(text, x, y, SKTextAlign.Left, font, black);
    }

    private static SKFont Font(SKTypeface typeface, float size) => new(typeface, size)
    {
        // Crisp, un-smoothed glyph edges: anti-aliasing turns into speckles on a 1-bit panel.
        Edging = SKFontEdging.Alias,
        Hinting = SKFontHinting.Full,
        Subpixel = false,
    };

    private static string Ellipsize(string text, SKFont font, float maxWidth)
    {
        if (font.MeasureText(text) <= maxWidth)
        {
            return text;
        }

        for (var length = text.Length - 1; length > 0; length--)
        {
            var candidate = text[..length].TrimEnd() + "…";
            if (font.MeasureText(candidate) <= maxWidth)
            {
                return candidate;
            }
        }

        return "…";
    }

    private static string FormatTemp(double? value) =>
        value is { } v && double.IsFinite(v) ? v.ToString("0.#", CultureInfo.InvariantCulture) : "—";

    private static string PrettyCondition(string condition) => condition.ToLowerInvariant() switch
    {
        "clear-night" => "Clear",
        "partlycloudy" => "Partly cloudy",
        "lightning-rainy" => "Storms",
        "lightning" => "Lightning",
        "snowy-rainy" => "Sleet",
        "windy-variant" => "Windy",
        "exceptional" => "Alert",
        "" => "—",
        _ => char.ToUpperInvariant(condition[0]) + condition[1..],
    };

    private static SKTypeface LoadFont(string fileName)
    {
        var assembly = typeof(DashboardRenderer).Assembly;
        var resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith(fileName, StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(resource)!;
        return SKTypeface.FromStream(stream) ?? throw new InvalidOperationException($"Could not load font {fileName}.");
    }
}
