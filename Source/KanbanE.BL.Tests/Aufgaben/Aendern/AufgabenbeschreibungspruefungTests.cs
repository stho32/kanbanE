using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Tests.Aufgaben.Aendern;

// B0493 (R00043 K9, Angriffsmatrix I0102 D1–D3): dieselbe Tabelle prüft der Zähler im Browser (aufgabe-beschreibung.js).
[TestFixture]
public sealed class AufgabenbeschreibungspruefungTests
{
    [TestCase("a", 20_000, 20_000)]
    [TestCase("😀", 20_000, 20_000)]
    [TestCase("é", 10_000, 20_000)]
    public void Wenn_der_Text_genau_20000_Codepunkte_hat_dann_ist_er_gueltig(string baustein, int wiederholungen, int erwarteteLaenge)
    {
        var text = string.Concat(Enumerable.Repeat(baustein, wiederholungen));

        var ergebnis = Aufgabenbeschreibungspruefung.Pruefe(text);

        Assert.That(ergebnis, Is.EqualTo(new Beschreibungsergebnis.BeschreibungGueltig(new Aufgabenbeschreibung(text, erwarteteLaenge))));
    }

    [TestCase("a")]
    [TestCase("😀")]
    public void Wenn_der_Text_20001_Codepunkte_hat_dann_ist_er_zu_lang(string baustein)
    {
        var text = string.Concat(Enumerable.Repeat(baustein, 20_001));

        var ergebnis = Aufgabenbeschreibungspruefung.Pruefe(text);

        Assert.That(ergebnis, Is.EqualTo(new Beschreibungsergebnis.BeschreibungUngueltig(Beschreibungsgrund.ZuLang)));
    }

    // Einzelne Ersatzzeichen überleben weder Attribut noch Testnamen, deshalb benannt und im Test gebaut.
    [TestCase("U+0000", "a\0b")]
    [TestCase("hohes allein", "\\ud83d")]
    [TestCase("tiefes allein", "\\ude00")]
    [TestCase("vertauschtes Paar", "\\ude00\\ud83d")]
    [TestCase("hohes zwischen Text", "x\\ud83dy")]
    public void Wenn_der_Text_U0000_oder_ein_unpaariges_Ersatzzeichen_enthaelt_dann_ist_er_ungueltig(string variante, string maskiert)
    {
        var text = System.Text.RegularExpressions.Regex.Unescape(maskiert);

        var ergebnis = Aufgabenbeschreibungspruefung.Pruefe(text);

        Assert.That(ergebnis, Is.EqualTo(new Beschreibungsergebnis.BeschreibungUngueltig(Beschreibungsgrund.UngueltigesZeichen)));
    }

    [TestCase("a\r\nb", "a\nb", 3)]
    [TestCase("a\rb", "a\nb", 3)]
    [TestCase("a\n\rb", "a\n\nb", 4)]
    public void Wenn_Zeilenenden_gemischt_sind_dann_wird_auf_LF_vereinheitlicht(string roh, string erwartet, int laenge)
    {
        var ergebnis = Aufgabenbeschreibungspruefung.Pruefe(roh);

        Assert.That(ergebnis, Is.EqualTo(new Beschreibungsergebnis.BeschreibungGueltig(new Aufgabenbeschreibung(erwartet, laenge))));
    }

    [Test]
    public void Wenn_20000_Zeichen_mit_CRLF_ankommen_dann_wird_nach_der_Vereinheitlichung_gezaehlt()
    {
        var roh = string.Concat(Enumerable.Repeat("\r\n", 10_000)) + string.Concat(Enumerable.Repeat("a", 10_000));

        var ergebnis = Aufgabenbeschreibungspruefung.Pruefe(roh);

        Assert.That(ergebnis, Is.TypeOf<Beschreibungsergebnis.BeschreibungGueltig>());
        Assert.That(((Beschreibungsergebnis.BeschreibungGueltig)ergebnis).Beschreibung.Laenge, Is.EqualTo(20_000));
    }

    [TestCase("", 0)]
    [TestCase(" ", 1)]
    [TestCase("￾￿‮\u0007", 4)]
    public void Wenn_der_Text_leer_Leerraum_oder_ein_Nichtzeichen_ist_dann_bleibt_er_wie_geschrieben(string text, int laenge)
    {
        var ergebnis = Aufgabenbeschreibungspruefung.Pruefe(text);

        Assert.That(ergebnis, Is.EqualTo(new Beschreibungsergebnis.BeschreibungGueltig(new Aufgabenbeschreibung(text, laenge))));
    }
}
