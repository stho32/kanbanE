using System.Text.Json;
using KanbanE.BL.Boards.Info;

namespace KanbanE.BL.Tests.Boards.Info;

[TestFixture]
public sealed class InfotextpruefungTests
{
    [Test]
    public void Wenn_der_Text_fehlt_oder_ungueltig_ist_dann_wird_er_abgewiesen()
    {
        Assert.That(Infotextpruefung.PruefeText(null, out _, out _), Is.EqualTo("info.text-ungueltig"));
        Assert.That(Infotextpruefung.PruefeText("a\0b", out _, out _), Is.EqualTo("info.text-ungueltig"));
        Assert.That(Infotextpruefung.PruefeText("\ud83d", out _, out _), Is.EqualTo("info.text-ungueltig"));
        Assert.That(Infotextpruefung.PruefeText("\ude00\ud83d", out _, out _), Is.EqualTo("info.text-ungueltig"));
    }

    [Test]
    public void Wenn_Zeilenenden_gemischt_sind_dann_wird_auf_LF_vereinheitlicht_und_als_ein_Zeichen_gezaehlt()
    {
        var fehler = Infotextpruefung.PruefeText("a\r\nb\rc\nd", out var text, out var laenge);

        Assert.That(fehler, Is.Null);
        Assert.That(text, Is.EqualTo("a\nb\nc\nd"));
        Assert.That(laenge, Is.EqualTo(7));
    }

    [Test]
    public void Wenn_ein_Zeichen_ausserhalb_der_BMP_vorkommt_dann_zaehlt_es_als_ein_Codepunkt()
    {
        var fehler = Infotextpruefung.PruefeText("😀ä", out _, out var laenge);

        Assert.That(fehler, Is.Null);
        Assert.That(laenge, Is.EqualTo(2));
    }

    [TestCase(10_000, null)]
    [TestCase(10_001, "info.text-zu-lang")]
    public void Wenn_der_Text_an_der_Grenze_liegt_dann_gelten_hoechstens_zehntausend_Codepunkte(int anzahl, string? erwartet)
    {
        var text = string.Concat(Enumerable.Repeat("😀", anzahl));

        Assert.That(Infotextpruefung.PruefeText(text, out _, out var laenge), Is.EqualTo(erwartet));
        Assert.That(laenge, Is.GreaterThanOrEqualTo(10_000));
    }

    [Test]
    public void Wenn_der_Text_nur_nach_dem_Vereinheitlichen_kurz_genug_ist_dann_wird_er_angenommen()
    {
        var text = string.Concat(Enumerable.Repeat("\r\n", 10_000));

        Assert.That(Infotextpruefung.PruefeText(text, out _, out var laenge), Is.Null);
        Assert.That(laenge, Is.EqualTo(10_000));
    }

    [Test]
    public void Wenn_keine_Version_gesendet_wird_dann_gilt_der_Text_ohne_Versionspruefung()
    {
        Assert.That(Infotextpruefung.LiesVersion(null, out var version), Is.True);
        Assert.That(version, Is.Null);
    }

    [TestCase("0", 0)]
    [TestCase("7", 7)]
    [TestCase("2147483647", int.MaxValue)]
    public void Wenn_die_Version_eine_nichtnegative_ganze_Zahl_ist_dann_wird_sie_gelesen(string json, int erwartet)
    {
        Assert.That(Infotextpruefung.LiesVersion(Element(json), out var version), Is.True);
        Assert.That(version, Is.EqualTo(erwartet));
    }

    [TestCase("null")]
    [TestCase("-1")]
    [TestCase("\"1\"")]
    [TestCase("1.5")]
    [TestCase("1e3")]
    [TestCase("true")]
    [TestCase("2147483648")]
    [TestCase("{}")]
    public void Wenn_die_Version_keine_nichtnegative_ganze_Zahl_ist_dann_wird_sie_abgewiesen(string json)
    {
        Assert.That(Infotextpruefung.LiesVersion(Element(json), out var version), Is.False);
        Assert.That(version, Is.Null);
    }

    private static JsonElement Element(string json) => JsonDocument.Parse(json).RootElement.Clone();
}
