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
            // Nur interne Hash-Ziele; das Menü prüft das Präfix, die Einrichtung kodiert den Slug.
            ("menue.js", "knopfDomElement.href = eintrag.href;"),
            ("navigation.js", "else window.location.hash = adresse(ziel);"),
            ("board-titel.js", """linkDomElement.href = "#/board/" + encodeURIComponent(slug) + "/" + ziel;"""),
            // Der Link zur Karte setzt nur ein Hash-Ziel mit kodiertem Slug und der GUID aus der Leseantwort.
            ("board-reservierungen.js", """linkDomElement.setAttribute("href", "#/board/" + encodeURIComponent(sicht.slug) + "/aufgabe/" + zeile.aufgabe);"""),
            ("spalten-menue.js", """aktion: () => { window.location.hash = "#/board/" + encodeURIComponent(lage.slug) + "/spalten"; }"""),
            ("board-allgemein.js", """element("zum-board").href = "#/board/" + encodeURIComponent(kontext.slug);"""),
            ("board-spalten.js", """element("zum-board").href = "#/board/" + encodeURIComponent(kontext.slug);"""),
            ("board-klassen.js", """element("zum-board").href = "#/board/" + encodeURIComponent(kontext.slug);"""),
            ("board-berichte.js", """element("zum-board").href = "#/board/" + encodeURIComponent(kontext.slug);"""),
            ("board-termine.js", """element("zum-board").href = "#/board/" + encodeURIComponent(kontext.slug);"""),
            ("board-anwendungen.js", """element("zum-board").href = "#/board/" + encodeURIComponent(kontext.slug);"""),
            ("board-transkripte.js", """element("zum-board").href = "#/board/" + encodeURIComponent(kontext.slug);"""),
            ("board-sicht.js", """window.location.replace("#/board/" + encodeURIComponent(slugDesGezeigtenBoards));"""),
            ("board-sicht.js", """linkDomElement.href = "#/board/" + encodeURIComponent(slug) + "/aufgabe/" + aufgabe;"""),
            ("aufgabe-fenster.js", """quelleLinkDomElement.href = "#/board/" + encodeURIComponent(slug) + "/aufgabe/" + kennung;"""),
            // Nur ein Hash-Ziel auf eine Aufgabe des gezeigten Boards: der Slug stammt aus der geprüften Fensteradresse, die Kennung aus pruefeKennung.
            ("aufgabe-verlauf.js", """verweisDomElement.href = "#/board/" + treffer[1] + "/aufgabe/" + kennung;"""),
            ("aufgabe-teilaufgaben.js", "verweisDomElement.href = hinweis.verweis;"),
            ("board-rechte.js", """boardDomElement.href = "#/board/" + encodeURIComponent(kontext.slug);"""),
            ("board-rechte.js", """window.location.hash = "#/";"""),
            ("board-anlegen.js", "window.location.hash = ziel;"),
            ("board-sicht.js", "window.location.hash = gewuenscht;"),
            ("boards.js", "if (ziel) titelDomElement.href = ziel;"),
            // Nur Zeilen mit geprüftem Slug haben ein Menü. 201-Antworten prüft istGueltigesBoard vor der Übergabe.
            ("boards.js", """case "Öffnen": location.hash = ziel; break;"""),
            ("boards.js", """case "Einrichten": location.hash = ziel + "/allgemein"; break;"""),
            ("boards.js", """location.hash = "#/board/" + board.slug;"""),
            ("board-duplizieren.js", """element("link").href = "#/board/" + board.slug;"""),
            ("boards.js", """linkDomElement.href = "#/board/" + encodeURIComponent(board.slug);"""),
            ("archiv.js", """location.hash = "#/";"""),
            ("archiv.js", """location.hash = "#/";"""),
            ("markdown-senke.js", "zielDomElement.innerHTML = window.markdownHtml(text, ueberschriftstufe);"),
            ("markdown-senke.js", "zielDomElement.innerHTML = window.markdownInline(text);")
        }));
    }

    // Das Teilaufgabenmodul ruft nur die Senke mit Rohtext (R00051, Angriffsmatrix I0104 G2): nie den Renderer selbst, nie HTML bauen.
    [Test]
    public void R9b_das_Teilaufgabenmodul_ruft_den_Renderer_nie_selbst()
    {
        var wurzel = Quelltext.Finde().Wurzel.FullName;
        var modul = File.ReadAllText(Path.Combine(wurzel, "KanbanE.Web", "wwwroot", "aufgabe-teilaufgaben.js"));

        Assert.That(modul, Does.Contain("markdownSenke.zeigeZeile(").And.Contain("markdownSenke.klartext("), "Positivkontrolle: das Modul nutzt die Senke");
        Assert.That(modul, Does.Not.Contain("markdownInline").And.Not.Contain("markdownHtml").And.Not.Contain("markdownOhneMarken"));
    }

    [GeneratedRegex("""
        \b(?:innerHTML|outerHTML|insertAdjacentHTML|createContextualFragment|DOMParser|parseFromString|setHTMLUnsafe|srcdoc)\b|\bdocument\s*\.\s*writeln?\b|\blocation\s*(?:(?:\s*\.\s*\w+)?\s*=(?!=)|\.\s*(?:assign|replace)\s*\()|\bwindow\s*\.\s*open\s*\(|\.\s*href\s*=(?!=)|\bsetAttribute\s*\(\s*["']href["']
        """, RegexOptions.CultureInvariant)]
    private static partial Regex GepruefteSenke();
}
