using KanbanE.BL.Aufgaben.Kommentare;

namespace KanbanE.BL.Tests.Aufgaben.Kommentare;

// B0571 (R00049 K2; Angriffsmatrix I0105 D1–D3, D5): leer heißt nur White_Space und Cf je Codepunkt — dieselbe Tabelle prüft der
// Browser-Test der Leer-Regel (KommentareImBrowserTests.D1_…) gegen aufgabe-kommentare.js.
[TestFixture]
public sealed class KommentarpruefungTests
{
    public static readonly string[] Leere =
    [
        "", "   ", "\n\t ", " 　", "​", "­", "﻿", "‏", "᠎", "\u0085", " ",
        "\U000E0020\U000E0020\U000E0020", "\U0001D173", "‮"
    ];

    public static readonly string[] NichtLeere = [".", "ㅤ", "⠀", "͏", "️", "a​"];

    [TestCaseSource(nameof(Leere))]
    public void D1_Wenn_nur_Leerraum_oder_Formatzeichen_kommen_dann_ist_der_Kommentar_leer(string text)
    {
        var ergebnis = Kommentarpruefung.Pruefe(text);

        Assert.That(ergebnis, Is.EqualTo(new Kommentarpruefergebnis.KommentarUngueltig(Kommentargrund.Leer)));
    }

    [TestCaseSource(nameof(NichtLeere))]
    public void D1_Wenn_ein_Zeichen_weder_Leerraum_noch_Formatzeichen_ist_dann_gilt_der_Kommentar(string text)
    {
        var ergebnis = Kommentarpruefung.Pruefe(text);

        Assert.That(ergebnis, Is.EqualTo(new Kommentarpruefergebnis.KommentarGueltig(new Kommentartext(text, text.EnumerateRunes().Count()))));
    }

    [TestCase("a", 20_000, true)]
    [TestCase("a", 20_001, false)]
    [TestCase("😀", 20_000, true)]
    [TestCase("😀", 20_001, false)]
    [TestCase("é", 10_000, true)]
    [TestCase("é", 10_001, false)]
    public void D2_Wenn_der_Text_an_der_Grenze_liegt_dann_zaehlen_Codepunkte(string baustein, int wiederholungen, bool istGueltig)
    {
        var text = string.Concat(Enumerable.Repeat(baustein, wiederholungen));

        var ergebnis = Kommentarpruefung.Pruefe(text);

        if (istGueltig)
        {
            Assert.That(ergebnis, Is.TypeOf<Kommentarpruefergebnis.KommentarGueltig>());
            return;
        }

        Assert.That(ergebnis, Is.EqualTo(new Kommentarpruefergebnis.KommentarUngueltig(Kommentargrund.ZuLang)));
    }

    [Test]
    public void D2_Wenn_Zeilenenden_CRLF_sind_dann_zaehlt_die_Laenge_nach_der_Vereinheitlichung()
    {
        var text = string.Concat(Enumerable.Repeat("a\r\n", 10_000));

        var ergebnis = Kommentarpruefung.Pruefe(text);

        var gueltig = (Kommentarpruefergebnis.KommentarGueltig)ergebnis;
        Assert.That(gueltig.Kommentar.Laenge, Is.EqualTo(20_000));
        Assert.That(gueltig.Kommentar.Text, Does.Not.Contain("\r"));
    }

    // Als Quelle, nicht als Attribut: ein unpaariges Ersatzzeichen überlebt die Metadaten eines Attributs nicht (wird U+FFFD).
    public static readonly string[] Ungueltige = ["a\u0000b", "\ud83d", "a\ude00", "\ude00\ud83d", "\u0000"];

    [TestCaseSource(nameof(Ungueltige))]
    public void D3_Wenn_ein_Nullzeichen_oder_ein_unpaariges_Ersatzzeichen_kommt_dann_ist_der_Text_ungueltig(string text)
    {
        var ergebnis = Kommentarpruefung.Pruefe(text);

        Assert.That(ergebnis, Is.EqualTo(new Kommentarpruefergebnis.KommentarUngueltig(Kommentargrund.Ungueltig)));
    }

    [TestCase("a\r\nb", "a\nb")]
    [TestCase("a\rb", "a\nb")]
    [TestCase("    code", "    code")]
    [TestCase("\n\nText", "\n\nText")]
    [TestCase("Text  \n", "Text  \n")]
    public void D5_Wenn_Zeilenenden_und_Einrueckung_kommen_dann_wird_nur_das_Zeilenende_vereinheitlicht(string roh, string gespeichert)
    {
        var ergebnis = Kommentarpruefung.Pruefe(roh);

        Assert.That(((Kommentarpruefergebnis.KommentarGueltig)ergebnis).Kommentar.Text, Is.EqualTo(gespeichert));
    }
}
