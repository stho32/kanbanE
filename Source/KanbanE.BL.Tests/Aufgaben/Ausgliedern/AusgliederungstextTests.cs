using System.Text;
using System.Text.Json;
using KanbanE.BL.Aufgaben.Ausgliedern;
using KanbanE.BL.Aufgaben.Teilaufgaben;

namespace KanbanE.BL.Tests.Aufgaben.Ausgliedern;

// B0855 (R00088 K6; Angriffsmatrix I0229 T1–T4, M10): Titel und Beschreibung aus dem Teilaufgabentext, gezählt in Codepunkten.
[TestFixture]
public sealed class AusgliederungstextTests
{
    [TestCase(1)]
    [TestCase(199)]
    [TestCase(200)]
    public void T1_Wenn_der_Text_hoechstens_200_Codepunkte_hat_dann_ist_er_der_Titel_und_es_gibt_keine_Beschreibung(int laenge)
    {
        foreach (var baustein in new[] { "a", "😀" })
        {
            var text = string.Concat(Enumerable.Repeat(baustein, laenge));

            var ergebnis = Ausgliederungstext.Bilde(text);

            Assert.That(ergebnis, Is.EqualTo(new Ausgliederungstext(text, null)), $"{laenge} × {baustein}");
        }
    }

    [TestCase(201)]
    [TestCase(500)]
    public void T1_Rechenbeispiel_Wenn_der_Text_201_oder_500_Codepunkte_hat_dann_ist_der_Titel_199_plus_Auslassung_gleich_200_und_die_Beschreibung_der_volle_Text(int laenge)
    {
        foreach (var baustein in new[] { "a", "😀" })
        {
            var text = string.Concat(Enumerable.Repeat(baustein, laenge));

            var ergebnis = Ausgliederungstext.Bilde(text)!;

            Assert.That(ergebnis.Titel, Is.EqualTo(string.Concat(Enumerable.Repeat(baustein, 199)) + "…"), $"{laenge} × {baustein}");
            Assert.That(ergebnis.Titel.EnumerateRunes().Count(), Is.EqualTo(200));
            Assert.That(ergebnis.Beschreibung, Is.EqualTo(text), "byte-gleich, nichts abgeschnitten");
        }
    }

    [Test]
    public void T2_Wenn_ein_Ersatzpaar_an_Stelle_199_und_200_liegt_dann_wird_es_nie_getrennt_und_der_Titel_ist_gueltiges_UTF_16()
    {
        foreach (var vorlauf in new[] { 197, 198, 199 })
        {
            var text = new string('a', vorlauf) + "😀😀😀😀😀";

            var ergebnis = Ausgliederungstext.Bilde(text)!;

            var titel = ergebnis.Titel;
            Assert.That(() => new UTF8Encoding(false, true).GetBytes(titel), Throws.Nothing, $"gültig bei {vorlauf}");
            Assert.That(titel.EnumerateRunes().Count(), Is.EqualTo(200), $"199 Codepunkte + „…“ bei {vorlauf}");
            Assert.That(titel.TrimEnd('…').EnumerateRunes().Count(), Is.EqualTo(199));
        }
    }

    [Test]
    public void T3_Wenn_vor_der_Schnittstelle_Leerraum_steht_dann_steht_kein_Leerraum_vor_der_Auslassung()
    {
        var langerLeerraum = "a" + new string(' ', 250) + "b";
        var anDerGrenze = new string('x', 196) + "   " + "yyyy" + new string('z', 50);
        var gemischt = new string('x', 197) + "  　" + new string('y', 10);

        var langer = Ausgliederungstext.Bilde(langerLeerraum)!;
        var grenze = Ausgliederungstext.Bilde(anDerGrenze)!;
        var gemischter = Ausgliederungstext.Bilde(gemischt)!;

        Assert.That(langer.Titel, Is.EqualTo("a…"), "nie ein Titel nur aus Leerraum und Auslassung");
        Assert.That(langer.Beschreibung, Is.EqualTo(langerLeerraum));
        Assert.That(grenze.Titel, Is.EqualTo(new string('x', 196) + "…"), "die ersten 199 Codepunkte enden mit drei Leerzeichen, sie entfallen");
        Assert.That(gemischter.Titel, Is.EqualTo(new string('x', 197) + "…"), "Leerzeichen, geschütztes und ideographisches Leerzeichen entfallen");
        Assert.That(gemischter.Beschreibung, Is.EqualTo(gemischt));
    }

    [Test]
    public void T3_Wenn_die_Teilaufgabentextregel_einen_Text_annimmt_dann_nimmt_ihn_die_Ausgliederung_an_fuer_jede_Zeile_der_gemeinsamen_Tabelle()
    {
        var pfad = Path.Combine(AppContext.BaseDirectory, "Textregelfaelle.json");
        var faelle = JsonSerializer.Deserialize<List<Fall>>(File.ReadAllText(pfad), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        var gueltige = faelle.Where(fall => fall.Gueltig).ToList();

        Assert.That(gueltige, Has.Count.GreaterThanOrEqualTo(8), "Positivkontrolle: die Tabelle ist geladen");
        foreach (var fall in gueltige)
        {
            var text = Teilaufgabentextregel.Pruefe(fall.Text)!;
            var ergebnis = Ausgliederungstext.Bilde(text);
            Assert.That(ergebnis, Is.Not.Null, $"{fall.Name}: dieselben Zeichenklassen, nie ein Grund für 400");
            Assert.That(ergebnis!.Titel.EnumerateRunes().Count(), Is.InRange(1, 200), fall.Name);
        }
    }

    [Test]
    public void T4_Wenn_der_Text_Markup_oder_SQL_trägt_dann_steht_er_byte_gleich_in_Titel_und_Beschreibung()
    {
        string[] fremd =
        [
            "<img src=x onerror=\"window.__x=1\">", "[x](javascript:window.__x=1)", "![](https://fremd.example/x.png)", "**fett** `code` &amp; {{ ${ <!--",
            "'; DROP TABLE dbo.Aufgabe; --"
        ];
        foreach (var roh in fremd)
        {
            var kurz = Ausgliederungstext.Bilde(roh)!;
            var lang = Ausgliederungstext.Bilde(roh + new string('.', 300))!;

            Assert.That(kurz.Titel, Is.EqualTo(roh));
            Assert.That(lang.Beschreibung, Is.EqualTo(roh + new string('.', 300)));
            Assert.That(lang.Titel, Does.StartWith(roh));
        }
    }

    [Test]
    public void Wenn_der_Altbestand_ein_Zeichen_traegt_das_die_heutige_Regel_abweist_dann_ist_das_Ergebnis_null_statt_einer_Ausnahme()
    {
        Assert.That(Ausgliederungstext.Bilde("zwei\nZeilen"), Is.Null);
        Assert.That(Ausgliederungstext.Bilde("a\0b"), Is.Null);
        Assert.That(Ausgliederungstext.Bilde(new string('x', 250) + "\0"), Is.Null, "die Beschreibungsregel weist ein NUL in einem langen Text ab");
    }

    private sealed record Fall(string Name, string Text, bool Gueltig, int? Laenge);
}
