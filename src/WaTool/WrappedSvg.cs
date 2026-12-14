using System.Text;
using SkiaSharp;
using Svg.Skia;

namespace WaTool;

/// <summary>
/// What the cards (WrappedCard.cs) and charts (WrappedCharts.cs) share: their font, measuring text in it, the SVG's
/// frame and small print, writing SVG text, and saving each SVG with the PNG drawn from it.
/// </summary>
static partial class Wrapped
{
    // Fredoka, built into the exe (fonts\): in each SVG as @font-face, and given to Skia for the PNG. Arial for a
    // character it lacks.
    const string Font = "Fredoka, Arial, sans-serif";

    /// <summary>The PNG beside each SVG at twice its size, so a card is 1,688 px wide: sharp on a phone when shared.</summary>
    const float PngScale = 2;

    /// <summary>A card or chart as a PNG, drawn from its SVG by Skia (no browser needed), at <see cref="PngScale"/> times its size.</summary>
    static byte[] Png(string svg)
    {
        using var image = new SKSvg();
        image.Settings.TypefaceProviders!.Insert(0, new FredokaFaces());
        var picture = image.FromSvg(svg) ?? throw new InvalidOperationException(S.Errors.CardDidntLoad);
        var size = picture.CullRect;
        using var bitmap = new SKBitmap((int)Math.Ceiling(size.Width * PngScale), (int)Math.Ceiling(size.Height * PngScale));
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.White);
            canvas.Scale(PngScale);
            canvas.DrawPicture(picture);
        }
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    static SKTypeface? regularFace, boldFace;
    static SKTypeface RegularFace => regularFace ??= Typeface("Fredoka-Regular.ttf");
    static SKTypeface BoldFace => boldFace ??= Typeface("Fredoka-Bold.ttf");

    static SKTypeface Typeface(string file) =>
        SKTypeface.FromStream(typeof(Wrapped).Assembly.GetManifestResourceStream($"fonts/{file}")
                              ?? throw new InvalidOperationException(S.Errors.FontMissing(file)))
        ?? throw new InvalidOperationException(S.Errors.FontDidntLoad(file));

    /// <summary>The size, or smaller when the plain text would be wider than <paramref name="width"/>.</summary>
    static double Fit(string text, double size, double width) =>
        Math.Min(size, Math.Floor(size * width / Width(text, size, false) * 10) / 10);

    /// <summary>How wide a text is in the cards' and charts' font at this size.</summary>
    static double Width(string text, double size, bool bold)
    {
        using var font = new SKFont(bold ? BoldFace : RegularFace, (float)size);
        return font.MeasureText(text);
    }

    static string? fontFaces;

    /// <summary>The @font-face rules that put Fredoka inside each SVG, so a browser shows it without it installed.</summary>
    static string FontFaces => fontFaces ??= string.Concat(new[] { ("Regular", 400), ("Bold", 700) }.Select(f =>
    {
        using var stream = typeof(Wrapped).Assembly.GetManifestResourceStream($"fonts/Fredoka-{f.Item1}.woff2")
                           ?? throw new InvalidOperationException(S.Errors.FontMissing($"Fredoka-{f.Item1}.woff2"));
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return $"@font-face {{ font-family: Fredoka; font-weight: {f.Item2}; src: url(data:font/woff2;base64,{Convert.ToBase64String(bytes.ToArray())}) format('woff2'); }}\n";
    }));

    /// <summary>Fredoka for Skia, Bold for bold text; any other family is left to the next provider.</summary>
    sealed class FredokaFaces : Svg.Skia.TypefaceProviders.ITypefaceProvider
    {
        public SKTypeface? FromFamilyName(string family, SKFontStyleWeight weight, SKFontStyleWidth width, SKFontStyleSlant slant) =>
            family.Equals("Fredoka", StringComparison.OrdinalIgnoreCase) ? weight >= SKFontStyleWeight.SemiBold ? BoldFace : RegularFace : null;
    }

    /// <summary>The dark green of the small print, subtitles and rules, on the cards, charts and page.</summary>
    const string SecondaryInk = "#2f4f2f";

    static readonly UTF8Encoding Utf8NoBom = new(false);

    /// <summary>
    /// Writes an SVG and the PNG drawn from it into the folder (or its <paramref name="subfolder"/>), and returns it as
    /// the page lists it.
    /// </summary>
    /// <param name="pngSvg">Another version to draw the PNG from, such as one without a script; else the SVG itself.</param>
    static PageSvg SaveSvg(string folder, string name, string svg, string? pngSvg = null, string? subfolder = null)
    {
        string dir = subfolder is null ? folder : Path.Combine(folder, subfolder);
        File.WriteAllText(Path.Combine(dir, name + ".svg"), svg, Utf8NoBom);
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), Png(pngSvg ?? svg));
        return Sized(subfolder is null ? $"{name}.svg" : $"{subfolder}/{name}.svg", svg);
    }

    /// <summary>
    /// A whole card or chart: the SVG element with its title, the fonts and any more CSS, the background, then the
    /// body.
    /// </summary>
    static string SvgDocument(int width, int height, string title, string css, string body) => $"""
        <svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" viewBox="0 0 {width} {height}">
        <title>{Esc(title)}</title>
        <defs><style>
        {FontFaces}{css}</style></defs>
        <rect width="100%" height="100%" fill="{Background}"/>
        {body}</svg>

        """;

    /// <summary>A block of colour with round corners, drawn under the text and charts on it.</summary>
    static string Panel(int x0, int y0, int x1, int y1, string colour) =>
        $"""<rect x="{x0}" y="{y0}" width="{x1 - x0}" height="{y1 - y0}" rx="10" fill="{colour}"/>""" + "\n";

    /// <summary>
    /// The small print at the bottom of a card or chart, on its own block: what was counted, then where it was made.
    /// </summary>
    /// <returns>Where the block ends.</returns>
    static int SmallPrint(StringBuilder s, int top, int width, string counted, string mine)
    {
        string madeOn = S.Wrapped.MadeOn(mine);
        s.Append(Text(40, top + 20, counted, Font, Fit(counted, 11, width - 80), fill: SecondaryInk));
        s.Append(Text(40, top + 36, madeOn, Font, Fit(madeOn, 11, width - 80), fill: SecondaryInk));
        return top + 48;
    }

    /// <summary>A line of text, escaped.</summary>
    static string Text(int x, int y, string text, string font, double size, bool bold = false, string fill = "#000",
                       string anchor = "start") =>
        $"""<text x="{x}" y="{y}" font-family="{font}" font-size="{F(size)}"{(bold ? " font-weight=\"bold\"" : "")} fill="{fill}"{(anchor == "start" ? "" : $" text-anchor=\"{anchor}\"")}>{Esc(text)}</text>""" + "\n";

    /// <summary>The text, cut to at most <paramref name="max"/> characters with "…" where it was cut.</summary>
    static string Shorten(string text, int max) => text.Length <= max ? text : text[..(max - 1)].TrimEnd() + "…";

    /// <summary>A count on a card or chart: no thousands separators.</summary>
    static string Plain(long n) => n.ToString(En);

    /// <summary>A coordinate or size in SVG: at most one decimal.</summary>
    static string F(double v) => v.ToString("0.#", En);

    /// <summary>Text escaped for SVG and HTML, in elements and attributes.</summary>
    static string Esc(string text) =>
        text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
}
