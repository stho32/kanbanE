using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// B1630 (R00157, Angriffsmatrix I0043 D4, M10): die Abfrage der Spaltenwechsel liest nur dbo.Spaltenwechsel, und kein Wert des Aufrufers gelangt als Text in sie. Die Bedingungen sind feste
// Textliterale ohne Interpolation, jeder Wert ist ein Parameter; der Text hängt nur davon ab, WELCHE Filter gesetzt sind. Der Wächter liest den Quelltext des Repositories.
[TestFixture]
public sealed class WechselSqlTests
{
    private static readonly Regex Bedingung = new(@"bedingungen\.Add\((?<ausdruck>.*)\);", RegexOptions.CultureInvariant);
    private static readonly Regex ErlaubterAusdruck = new(@"^""[^""{}$+]*""$", RegexOptions.CultureInvariant);
    private readonly Quelltext _quelle = Quelltext.Finde();

    [Test]
    public void D4_Jede_Bedingung_der_Seitenabfrage_ist_ein_festes_Textliteral()
    {
        var ausdruecke = Bedingung.Matches(Repository()).Select(treffer => treffer.Groups["ausdruck"].Value.Trim()).ToArray();

        Assert.That(ausdruecke, Has.Length.EqualTo(5), "Positivkontrolle: der Wächter sieht die fünf Bedingungen (Cursor, Aufgabe, Ab, Bis, Zielspalte); die erste ist ein Literal der Liste");
        Assert.That(ausdruecke.Where(ausdruck => !ErlaubterAusdruck.IsMatch(ausdruck)), Is.Empty);
    }

    [Test]
    public void D4_Das_Repository_formatiert_und_verkettet_keinen_Wert_in_SQL_und_liest_nur_die_Tabelle_der_Wechsel()
    {
        var text = Repository();

        Assert.That(text, Does.Not.Contain("string.Format").And.Not.Contain("String.Format"));
        Assert.That(Regex.IsMatch(text, @"""\s*\+\s*(abfrage|werte|wert|benutzer)\b|\b(abfrage|werte|wert)\.[A-Za-z]+\s*\+\s*"""), Is.False, "Verkettung mit einem Wert");
        var interpolationen = Regex.Matches(text, @"\{\{(?<ausdruck>[^{}]+)\}\}").Select(treffer => treffer.Groups["ausdruck"].Value.Trim()).ToArray();
        Assert.That(interpolationen, Is.EqualTo(new[] { "string.Join(\"\\n               AND \", bedingungen)" }), "nur die festen Bedingungen werden eingesetzt");
        var tabellen = Regex.Matches(text, @"\bdbo\.(?<tabelle>[A-Za-z]+)").Select(treffer => treffer.Groups["tabelle"].Value).Distinct().ToArray();
        Assert.That(tabellen, Is.EqualTo(new[] { "Spaltenwechsel" }), "R4: nur die eigene Tabelle");
    }

    [TestCase("bedingungen.Add(\"w.Zeitpunkt >= \" + abfrage.Ab);")]
    [TestCase("bedingungen.Add($\"w.AufgabeId = '{abfrage.Aufgabe}'\");")]
    [TestCase("bedingungen.Add(abfrage.Aufgabe);")]
    public void D4_Der_Waechter_erkennt_eine_Bedingung_mit_einem_Wert(string zeile)
    {
        var ausdruck = Bedingung.Match(zeile).Groups["ausdruck"].Value.Trim();

        Assert.That(ErlaubterAusdruck.IsMatch(ausdruck), Is.False);
    }

    private string Repository() => File.ReadAllText(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Spaltenwechsel", "WechselRepository.cs"));
}
