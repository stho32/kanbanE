using System.Buffers.Text;
using System.Text;
using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Tests.Abfragen;

// B1627 (R00157, ADR-0111): die Hülle der versionierten Cursor nimmt Version, Base64Url, Längengrenze und kanonische Ganzzahlen einmal; Aufgaben- und Wechselcursor benutzen sie.
[TestFixture]
public sealed class CursortextTests
{
    private static string Kodiert(string klartext) => Base64Url.EncodeToString(Encoding.ASCII.GetBytes(klartext));

    [Test]
    public void Wenn_Zahlen_ueber_Text_und_zurueck_laufen_dann_bleiben_sie_gleich_und_der_Klartext_traegt_nur_Version_und_Zahlen()
    {
        var text = Cursortext.Kodiere(1, 639_000_000_000_000_000L, long.MaxValue);

        Assert.That(Encoding.ASCII.GetString(Base64Url.DecodeFromChars(text)), Is.EqualTo("1.639000000000000000.9223372036854775807"));
        Assert.That(text, Does.Match("^[A-Za-z0-9_-]+$"));
        Assert.That(Cursortext.Lies(text, 1, 2), Is.EqualTo(new[] { 639_000_000_000_000_000L, long.MaxValue }));
    }

    [TestCase(0L)]
    [TestCase(-5L)]
    [TestCase(long.MinValue)]
    public void Wenn_eine_Zahl_null_oder_negativ_ist_dann_laeuft_sie_unveraendert_durch_und_der_Text_bleibt_unter_64_Zeichen(long zahl)
    {
        var text = Cursortext.Kodiere(1, zahl, zahl);

        Assert.That(text.Length, Is.LessThanOrEqualTo(64));
        Assert.That(Cursortext.Lies(text, 1, 2), Is.EqualTo(new[] { zahl, zahl }));
    }

    [Test]
    public void Wenn_die_Laenge_65_erreicht_und_der_Klartext_sonst_gueltig_waere_dann_greift_die_Laengengrenze()
    {
        // 64 Zeichen Base64Url tragen 48 Bytes; ein gültiger Klartext mit 49 Bytes (auf 19 Ziffern je Zahl begrenzt) ist nur über viele Felder möglich.
        var viele = string.Join('.', Enumerable.Repeat("1", 25));
        var text = Kodiert(viele);

        Assert.That(text.Length, Is.GreaterThan(64));
        Assert.That(Cursortext.Lies(text, 1, 24), Is.Null, "65 oder mehr Zeichen");
        Assert.That(Cursortext.Lies(Kodiert(string.Join('.', Enumerable.Repeat("1", 24))), 1, 23), Is.Not.Null, "Positivkontrolle: 47 Bytes, 64 Zeichen");
    }

    [Test]
    public void Wenn_die_Zahl_ueber_long_hinausgeht_dann_gilt_die_Grenze_und_nichts_laeuft_ueber()
    {
        Assert.That(Cursortext.Lies(Kodiert("1.9999999999999999999"), 1, 1), Is.EqualTo(new[] { long.MaxValue }));
        Assert.That(Cursortext.Lies(Kodiert("1.-9999999999999999999"), 1, 1), Is.EqualTo(new[] { long.MinValue }));
    }

    [TestCase("", "leer")]
    [TestCase("!!!", "keine Base64Url-Zeichen")]
    [TestCase("MS4x+w", "Standard-Base64 mit Plus")]
    [TestCase("MS4x/w", "Standard-Base64 mit Schrägstrich")]
    [TestCase("MS4x=", "Füllzeichen")]
    [TestCase("MS4x ", "Leerraum")]
    [TestCase("MS4x\n", "Zeilenende")]
    [TestCase("ä", "Nicht-ASCII")]
    [TestCase("M", "Rest ohne ganzes Byte")]
    public void Wenn_der_Text_kein_Base64Url_ist_dann_ist_er_ungueltig(string text, string grund)
    {
        Assert.That(Cursortext.Lies(text, 1, 1), Is.Null, grund);
    }

    [TestCase("2.5", "falsche Version")]
    [TestCase("0.5", "Version null")]
    [TestCase("01.5", "Version mit führender Null")]
    [TestCase("1.", "ohne Zahl")]
    [TestCase("1.05", "führende Null")]
    [TestCase("1.+5", "Pluszeichen")]
    [TestCase("1.-0", "negative Null")]
    [TestCase("1.5.6", "mehr Felder als verlangt")]
    [TestCase("1.5x", "Rest hinter der Zahl")]
    [TestCase("1.5\n", "Zeilenende")]
    [TestCase("1.٥", "fremde Ziffer")]
    [TestCase("1.12345678901234567890", "20 Ziffern")]
    [TestCase("1,5", "falsches Trennzeichen")]
    public void Wenn_der_Klartext_nicht_kanonisch_ist_dann_ist_der_Cursor_ungueltig(string klartext, string grund)
    {
        Assert.That(Cursortext.Lies(Kodiert(klartext), 1, 1), Is.Null, grund);
    }

    [Test]
    public void Wenn_weniger_Felder_stehen_als_verlangt_dann_ist_der_Cursor_ungueltig()
    {
        Assert.That(Cursortext.Lies(Kodiert("1.5"), 1, 2), Is.Null);
        Assert.That(Cursortext.Lies(Kodiert("1.5.6"), 1, 2), Is.EqualTo(new[] { 5L, 6L }), "Positivkontrolle");
    }
}
