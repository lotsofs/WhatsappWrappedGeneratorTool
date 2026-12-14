using System.Text;
using System.Text.RegularExpressions;

namespace WaTool;

/// <summary>
/// "WhatsApp Wrapped 2026.html" in the Wrapped folder: one page with every SVG, the year charts first and then the
/// people's cards by rank. Each SVG is in a frame scaled to fit, so tooltips work and the race plays on the page; the
/// cards load as they're scrolled to.
/// </summary>
static partial class Wrapped
{
    /// <summary>An SVG on the page: its path from the page, as written, and its size.</summary>
    sealed record PageSvg(string Src, int Width, int Height);

    static PageSvg Sized(string src, string svg)
    {
        var m = Regex.Match(svg, """<svg [^>]*width="(\d+)" height="(\d+)" """);
        return new PageSvg(src, int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));
    }

    static string Page(Period p, string mine, List<PageSvg> charts, List<PageSvg> people)
    {
        string Url(string src) => string.Join("/", src.Split('/').Select(Uri.EscapeDataString));
        string Embed(PageSvg svg, bool lazy) =>
            $"""<div class="fit" style="aspect-ratio: {svg.Width} / {svg.Height}; max-width: {svg.Width}px" data-w="{svg.Width}"><iframe src="{Esc(Url(svg.Src))}" width="{svg.Width}" height="{svg.Height}" scrolling="no"{(lazy ? " loading=\"lazy\"" : "")} title="{Esc(Path.GetFileNameWithoutExtension(svg.Src))}"></iframe></div>""";

        var s = new StringBuilder();
        s.Append($$"""
            <!DOCTYPE html>
            <html lang="{{S.LanguageTag}}">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{{Esc(S.Page.Title(p.AllTime, p.Year))}}</title>
            <style>
            {{FontFaces}}body { margin: 0; background: {{Background}}; font-family: {{Font}}; color: #000; }
            main { max-width: 1240px; margin: 0 auto; padding: 24px 20px 40px; }
            h1 { font-size: 40px; margin: 8px 0 4px; }
            h2 { font-size: 26px; margin: 36px 0 12px; }
            p { margin: 0 0 16px; color: #2f4f2f; }
            .charts { display: grid; gap: 20px; }
            .people { display: grid; gap: 16px; grid-template-columns: repeat(auto-fill, minmax(300px, 1fr)); }
            .fit { position: relative; width: 100%; margin: 0 auto; overflow: hidden; border-radius: 10px; }
            .fit iframe { position: absolute; left: 0; top: 0; border: 0; transform-origin: 0 0; }
            </style>
            </head>
            <body>
            <main>
            <h1>{{Esc(S.Page.Title(p.AllTime, p.Year))}}</h1>
            <p>{{Esc(S.Page.Intro(mine))}}</p>
            <h2>{{Esc(S.Page.Charts(p.AllTime, p.Start))}}</h2>
            <div class="charts">

            """);
        foreach (var chart in charts) s.Append(Embed(chart, lazy: false)).Append('\n');
        s.Append($"</div>\n<h2>{Esc(S.Page.People)}</h2>\n<div class=\"people\">\n");
        foreach (var card in people) s.Append(Embed(card, lazy: true)).Append('\n');
        s.Append("""
            </div>
            </main>
            <script>
            // Each frame shows its SVG at full size, scaled down to the frame's width.
            function fit() {
              for (const box of document.querySelectorAll(".fit"))
                box.firstElementChild.style.transform = "scale(" + box.clientWidth / box.dataset.w + ")";
            }
            fit();
            addEventListener("resize", fit);
            </script>
            </body>
            </html>

            """);
        return s.ToString();
    }
}
