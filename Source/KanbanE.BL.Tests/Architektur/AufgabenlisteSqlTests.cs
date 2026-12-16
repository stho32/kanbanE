using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// B1462 (R00143, Angriffsmatrix I0035 D10): kein Wert des Aufrufers gelangt als Text in eine Abfrage der Liste. Die Abfragen werden aus festen Bausteinen zusammengesetzt, die nur
// davon abhängen, WELCHE Filter gesetzt sind; jeder Wert ist ein Parameter. Der Wächter liest den Quelltext des Repositories: jede Bedingung, die zur WHERE-Klausel kommt, ist ein
// Textliteral ohne Interpolation oder ein Aufruf eines der Bausteine mit festen Argumenten; kein string.Format, keine Verkettung, kein $"…" mit einem Wert.
[TestFixture]
public sealed class AufgabenlisteSqlTests
{
    private static readonly Regex Bedingung = new(@"bedingungen\.Add\((?<ausdruck>.*)\);", RegexOptions.CultureInvariant);
    private static readonly Regex ErlaubterAusdruck = new(@"^(""[^""{}$+]*""|Aufgabensichtbarkeit\.(AufSichtbarenBoard\(""a\.Id""\)|OhneBoardSicht\(""a""\)|AufBoard\(""a\.Id"", abfrage\.Spalte is not null\)))$", RegexOptions.CultureInvariant);
    private readonly Quelltext _quelle = Quelltext.Finde();

    [Test]
    public void D10_Jede_Bedingung_der_Seitenabfrage_ist_ein_festes_Textliteral_oder_ein_Baustein_mit_festen_Argumenten()
    {
        var text = Repository();

        var ausdruecke = Bedingung.Matches(text).Select(treffer => treffer.Groups["ausdruck"].Value.Trim()).ToArray();

        Assert.That(ausdruecke, Has.Length.GreaterThanOrEqualTo(8), "Positivkontrolle: der Wächter sieht die Bedingungen");
        Assert.That(ausdruecke.Where(ausdruck => !ErlaubterAusdruck.IsMatch(ausdruck)), Is.Empty);
    }

    [Test]
    public void D10_Das_Repository_formatiert_und_verkettet_keinen_Wert_in_SQL()
    {
        var text = Repository();

        Assert.That(text, Does.Not.Contain("string.Format").And.Not.Contain("String.Format"));
        Assert.That(Regex.IsMatch(text, @"""\s*\+\s*(abfrage|werte|wert|benutzer)\b|\b(abfrage|werte|wert)\.[A-Za-z]+\s*\+\s*"""), Is.False, "Verkettung mit einem Wert");
        var interpolationen = Regex.Matches(text, @"\{\{(?<ausdruck>[^{}]+)\}\}").Select(treffer => treffer.Groups["ausdruck"].Value.Trim()).ToArray();
        Assert.That(interpolationen, Is.Not.Empty);
        Assert.That(interpolationen, Is.All.Matches(@"^(Boardzustand\.Aktiv\(""s?b""\)|WirksameKlassen\.Bekannt\(""@Klasse""\)|Sichtbarkeitsfilter\.BoardBIstSichtbar|Aufgabensichtbarkeit\.(AufSichtbarenBoard\(""a\.Id""\)|OhneBoardSicht\(""a""\))|Kartenfelder\.Teilabfragen\(""a\.Id""\)|Kreissichtbarkeit\.Spalte\(""n"", ""(n\.Kennung|a\.Nummer|n\.Art)""\)|Fortschrittszuordnung|string\.Join\(""\\n *(AND |UNION ALL\\n *|OR )?"", (bedingungen|mengen|zweige(\.Select\(zweig => (zweig\.Trim\(\)|\$""\(\{zweig\}\)""\))\))?)\))$"));
    }

    [TestCase("bedingungen.Add(\"a.Eingang < \" + abfrage.Nach);")]
    [TestCase("bedingungen.Add($\"fl.Faltschluessel = N'{abfrage.Label}'\");")]
    [TestCase("bedingungen.Add(abfrage.Label);")]
    public void D10_Der_Waechter_erkennt_eine_Bedingung_mit_einem_Wert(string zeile)
    {
        var ausdruck = Bedingung.Match(zeile).Groups["ausdruck"].Value.Trim();

        Assert.That(ErlaubterAusdruck.IsMatch(ausdruck), Is.False);
    }

    private string Repository() => File.ReadAllText(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Aufgaben", "Liste", "AufgabenlisteRepository.cs"));
}
