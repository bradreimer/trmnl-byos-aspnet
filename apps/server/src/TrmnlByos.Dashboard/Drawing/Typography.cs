// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using SkiaSharp;

namespace TrmnlByos.Dashboard.Drawing;

/// <summary>The embedded Inter faces, loaded once, and fonts set up for a 1-bit panel.</summary>
internal static class Typography
{
    private static readonly Lazy<SKTypeface> s_regular = new(() => Load("Inter-Regular.otf"));
    private static readonly Lazy<SKTypeface> s_semiBold = new(() => Load("Inter-SemiBold.otf"));
    private static readonly Lazy<SKTypeface> s_bold = new(() => Load("Inter-Bold.otf"));
    private static readonly Lazy<SKTypeface> s_italic = new(() => Load("Inter-Italic.otf"));

    public static SKFont Regular(float size) => Create(s_regular.Value, size);

    public static SKFont SemiBold(float size) => Create(s_semiBold.Value, size);

    public static SKFont Bold(float size) => Create(s_bold.Value, size);

    public static SKFont Italic(float size) => Create(s_italic.Value, size);

    /// <summary>Shortens text with an ellipsis until it fits <paramref name="maxWidth"/>.</summary>
    public static string Ellipsize(string text, SKFont font, float maxWidth)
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

    private static SKFont Create(SKTypeface typeface, float size) => new(typeface, size)
    {
        // Crisp glyph edges: anti-aliasing turns into speckles on a 1-bit panel.
        Edging = SKFontEdging.Alias,
        Hinting = SKFontHinting.Full,
        Subpixel = false,
    };

    private static SKTypeface Load(string fileName)
    {
        var assembly = typeof(Typography).Assembly;
        var resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith(fileName, StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(resource)!;
        return SKTypeface.FromStream(stream) ?? throw new InvalidOperationException($"Could not load font {fileName}.");
    }
}
