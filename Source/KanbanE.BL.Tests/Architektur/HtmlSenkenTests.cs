using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

[TestFixture]
public sealed partial class HtmlSenkenTests
{
    [Test]
    public void R9_nur_die_eine_Markdown_Senke_und_das_feste_SVG_setzen_HTML()
    {
        var wurzel = Quelltext.Finde().Wurzel.FullName;
        var wwwroot = Path.Combine(wurzel, "KanbanE.Web", "wwwroot");
        var funde = Directory.EnumerateFiles(wwwroot, "*.js", SearchOption.AllDirectories)
            .SelectMany(pfad => File.ReadLines(pfad)
                .Where(zeile => GepruefteSenke().IsMatch(zeile))
                .Select(zeile => (Datei: Path.GetRelativePath(wwwroot, pfad), Zeile: zeile.Trim())));
        Assert.That(funde, Is.EquivalentTo(new[]
        {
            ("board-sicht.js", """plusDomElement.innerHTML = '<svg viewBox="0 0 14 14" aria-hidden="true" focusable="false"><path d="M7 2v10M2 7h10"/></svg>';"""),
            ("board-sicht.js", """window.location.replace("#/board/" + encodeURIComponent(boards[0].slug));"""),
            ("board-sicht.js", "window.location.hash = ziel;"),
            ("board-sicht.js", """rechteLinkDomElement.href = "#/board/" + encodeURIComponent(board.slug) + "/rechte";"""),
            ("board-sicht.js", """window.location.replace("#/board/" + encodeURIComponent(slugDesGezeigtenBoards));"""),
            ("board-sicht.js", """linkDomElement.href = "#/board/" + encodeURIComponent(slug) + "/aufgabe/" + aufgabe;"""),
            ("board-rechte.js", """boardDomElement.href = "#/board/" + encodeURIComponent(kontext.slug);"""),
            ("board-rechte.js", """window.location.hash = "#/";"""),
            ("board-anlegen.js", "window.location.hash = ziel;"),
            ("board-sicht.js", "window.location.hash = gewuenscht;"),
            ("markdown-senke.js", "zielDomElement.innerHTML = window.markdownHtml(text, ueberschriftstufe);")
        }));
    }

    [GeneratedRegex("""
        \b(?:innerHTML|outerHTML|insertAdjacentHTML|createContextualFragment|DOMParser|parseFromString|setHTMLUnsafe|srcdoc)\b|\bdocument\s*\.\s*writeln?\b|\blocation\s*(?:(?:\s*\.\s*\w+)?\s*=(?!=)|\.\s*(?:assign|replace)\s*\()|\bwindow\s*\.\s*open\s*\(|\.\s*href\s*=(?!=)|\bsetAttribute\s*\(\s*["']href["']
        """, RegexOptions.CultureInvariant)]
    private static partial Regex GepruefteSenke();
}
