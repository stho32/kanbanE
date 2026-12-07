using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Oberflaeche;

[TestFixture]
[Category("Akzeptanz")]
public sealed partial class SpaltenlistenInventarTests
{
    [Test]
    public void Wenn_wwwroot_eine_Spaltenliste_definiert_dann_hat_sie_einen_Abtastweg()
    {
        var dateien = Oberflaechenquellen.JavascriptUndMarkup();
        var inventar = FindeSpaltenlisten(dateien);
        Assert.That(inventar, Does.Contain("markdown.js: <table>"), "Markdown-Tabellen haben keinen Spaltenumbruch, sondern einen waagrechten Scrollbereich.");
        var abgetasteteListen = Anmeldeseite.Spaltenlistenkennungen.Select(kennung => $"index.html: {kennung}");
        Assert.That(inventar, Is.EquivalentTo(abgetasteteListen.Append("markdown.js: <table>")), "Neue Spaltenliste ohne Browserweg oder Zuordnung ohne Liste");
    }

    [Test]
    public void Wenn_eine_Spaltenliste_in_Markup_oder_Skript_dazukommt_dann_meldet_das_Inventar_ihren_Ort()
    {
        (string Name, string Inhalt)[] dateien =
        [
            ("dialog.html", "<div\n  id='neu' role='table'></div>"),
            ("ansicht.js", """html`<table class="neu">`"""),
            ("dom.mjs", """document.createElement ( 'table' ); kopf.setAttribute('role', 'table');"""),
            ("liste.html", """<div role="list"></div>""")
        ];
        Assert.That(FindeSpaltenlisten(dateien), Is.EquivalentTo(new[] { "dialog.html: #neu", "ansicht.js: .neu", "dom.mjs: erzeugte Tabelle", "dom.mjs: erzeugte Tabelle" }));
    }

    private static string[] FindeSpaltenlisten(IEnumerable<(string Name, string Inhalt)> dateien)
    {
        var inventar = new List<string>();
        foreach (var datei in dateien)
        {
            foreach (Match treffer in Tabellenmarkup().Matches(datei.Inhalt))
            {
                inventar.Add($"{datei.Name}: {Kennung(treffer.Value)}");
            }

            foreach (Match _ in Tabellenskript().Matches(datei.Inhalt))
            {
                inventar.Add($"{datei.Name}: erzeugte Tabelle");
            }
        }

        return inventar.ToArray();
    }

    private static string Kennung(string tag)
    {
        var id = Attribut("id").Match(tag);
        if (id.Success)
        {
            return "#" + id.Groups[1].Value;
        }

        var klassen = Attribut("class").Match(tag);
        if (klassen.Success)
        {
            return "." + klassen.Groups[1].Value.Split(' ')[0];
        }

        return tag;
    }

    private static Regex Attribut(string name) => new($"""\s{name}\s*=\s*['"]([^'"]+)['"]""", RegexOptions.IgnoreCase);

    [GeneratedRegex("""<table\b[^>]*>|<[a-z][\w-]*\s+[^>]*\brole\s*=\s*(?:["']table["']|table(?=\s|>))[^>]*>""", RegexOptions.IgnoreCase)]
    private static partial Regex Tabellenmarkup();

    [GeneratedRegex("""\.createElement\s*\(\s*['"`]table['"`]|\.setAttribute\s*\(\s*['"`]role['"`]\s*,\s*['"`]table['"`]|\.role\s*=\s*['"`]table['"`]""")]
    private static partial Regex Tabellenskript();
}
