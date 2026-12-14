using System.Buffers.Text;
using System.Text;
using KanbanE.BL.Aufgaben.Liste;

namespace KanbanE.BL.Tests.Aufgaben.Liste;

// B1459 (R00143, ADR-0097 Entscheidung 2; Angriffsmatrix I0035 F4, F6, M18): der Cursor trägt nur den Eingang der letzten gelieferten Zeile.
[TestFixture]
public sealed class AufgabencursorTests
{
    [TestCase(1L)]
    [TestCase(9_007_199_254_740_993L)]
    [TestCase(long.MaxValue)]
    [TestCase(0L)]
    [TestCase(-5L)]
    [TestCase(long.MinValue)]
    public void Wenn_ein_Eingang_ueber_Text_und_zurueck_laeuft_dann_bleibt_er_unveraendert(long eingang)
    {
        var text = new Aufgabencursor(eingang).AlsText();

        Assert.That(Aufgabencursor.AusText(text), Is.EqualTo(new Aufgabencursor(eingang)));
    }

    [Test]
    public void Der_Text_ist_Base64Url_ohne_Fuellzeichen_hoechstens_64_Zeichen_und_traegt_die_Version()
    {
        var text = new Aufgabencursor(long.MaxValue).AlsText();

        Assert.That(text, Does.Match("^[A-Za-z0-9_-]+$"));
        Assert.That(text.Length, Is.LessThanOrEqualTo(64));
        Assert.That(Encoding.ASCII.GetString(Base64Url.DecodeFromChars(text)), Is.EqualTo("1.9223372036854775807"), "Version 1, dann der Eingang — nichts sonst");
        Assert.That(new Aufgabencursor(long.MinValue).AlsText().Length, Is.LessThanOrEqualTo(64));
    }

    // M18 (Angriffsmatrix I0035 F4): die Form des Klartextes begrenzt die Zahl auf 19 Ziffern — das geklemmte Maximum ist gültig, eine Ziffer mehr und jeder lange Text sind es nicht.
    // Die Längengrenze von 64 Zeichen ist dahinter ein zweiter Riegel; ohne die Ziffernbegrenzung stünde nur noch sie vor beliebig langen Zahlen.
    [Test]
    public void Wenn_die_Zahl_mehr_als_19_Ziffern_hat_dann_ist_der_Cursor_ungueltig_und_mit_19_Ziffern_gueltig()
    {
        var neunzehn = Base64Url.EncodeToString(Encoding.ASCII.GetBytes("1." + new string('1', 19)));
        var zwanzig = Base64Url.EncodeToString(Encoding.ASCII.GetBytes("1." + new string('1', 20)));
        var lang = Base64Url.EncodeToString(Encoding.ASCII.GetBytes("1." + new string('1', 49)));

        Assert.That(Aufgabencursor.AusText(neunzehn), Is.EqualTo(new Aufgabencursor(1_111_111_111_111_111_111)), "Positivkontrolle: 19 Ziffern lesen");
        Assert.That(Aufgabencursor.AusText(zwanzig), Is.Null);
        Assert.That(lang, Has.Length.EqualTo(68));
        Assert.That(Aufgabencursor.AusText(lang), Is.Null);
    }

    [Test]
    public void Wenn_die_Zahl_ueber_long_hinausgeht_dann_gilt_die_Grenze_und_nichts_laeuft_ueber()
    {
        var gross = Base64Url.EncodeToString(Encoding.ASCII.GetBytes("1.9999999999999999999"));
        var klein = Base64Url.EncodeToString(Encoding.ASCII.GetBytes("1.-9999999999999999999"));

        Assert.That(Aufgabencursor.AusText(gross), Is.EqualTo(new Aufgabencursor(long.MaxValue)));
        Assert.That(Aufgabencursor.AusText(klein), Is.EqualTo(new Aufgabencursor(long.MinValue)));
    }

    [TestCase("", "leer")]
    [TestCase("!!!", "keine Base64Url-Zeichen")]
    [TestCase("MS4x+w", "Standard-Base64 mit Plus")]
    [TestCase("MS4x/w", "Standard-Base64 mit Schrägstrich")]
    [TestCase("MS4x=", "Füllzeichen")]
    [TestCase("MS4x ", "Leerraum")]
    [TestCase("MS4x\n", "Zeilenende")]
    [TestCase("MS4x%00", "kodierter Nullbyte")]
    [TestCase("ä", "Nicht-ASCII")]
    [TestCase("M", "Rest ohne ganzes Byte")]
    public void Wenn_der_Text_kein_lesbarer_Cursor_ist_dann_ist_er_ungueltig(string text, string grund)
    {
        Assert.That(Aufgabencursor.AusText(text), Is.Null, grund);
    }

    [TestCase("2.5", "falsche Version")]
    [TestCase("0.5", "Version null")]
    [TestCase("1.", "ohne Zahl")]
    [TestCase("1.05", "führende Null")]
    [TestCase("1.+5", "Pluszeichen")]
    [TestCase("1.-0", "negative Null")]
    [TestCase("1. 5", "Leerraum vor der Zahl")]
    [TestCase("1.5 ", "Leerraum nach der Zahl")]
    [TestCase("1.5x", "Text nach der Zahl")]
    [TestCase("1.1e3", "Exponent")]
    [TestCase("1.5.6", "zweiter Punkt")]
    [TestCase("1.10000000000000000000", "zwanzig Ziffern")]
    [TestCase("5", "ohne Version")]
    [TestCase("12.3.4", "Kartencursor-Form Spalte.Position")]
    [TestCase("1.١", "arabische Ziffer")]
    public void Wenn_der_Klartext_nicht_Version_eins_mit_kanonischer_Zahl_ist_dann_ist_der_Cursor_ungueltig(string klartext, string grund)
    {
        var text = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(klartext));

        Assert.That(Aufgabencursor.AusText(text), Is.Null, grund);
    }

    [Test]
    public void Wenn_der_Text_64_Zeichen_hat_dann_gilt_er_und_bei_65_ist_er_ungueltig()
    {
        // 48 Byte Klartext ergeben genau 64 Zeichen; ein Cursor dieser Länge ist nur mit Zahlen von höchstens 19 Ziffern lesbar, daher hier die Längenprüfung vor dem Lesen.
        var lang = new string('A', 65);
        var gerade = new string('A', 64);

        Assert.That(Aufgabencursor.AusText(lang), Is.Null, "65 Zeichen");
        Assert.That(Aufgabencursor.AusText(gerade), Is.Null, "64 Zeichen, aber kein Cursor — die Länge allein genügt nicht");
        Assert.That(Aufgabencursor.AusText(new Aufgabencursor(123456789).AlsText()), Is.Not.Null, "Positivkontrolle");
    }

    [Test]
    public void Wenn_ein_gueltiger_Cursor_ueber_64_Zeichen_aufgefuellt_wird_dann_ist_er_ungueltig_ohne_ihn_zu_dekodieren()
    {
        var gueltig = new Aufgabencursor(5).AlsText();

        Assert.That(Aufgabencursor.AusText(gueltig), Is.EqualTo(new Aufgabencursor(5)));
        Assert.That(Aufgabencursor.AusText(gueltig + new string('A', 65 - gueltig.Length)), Is.Null);
    }
}
