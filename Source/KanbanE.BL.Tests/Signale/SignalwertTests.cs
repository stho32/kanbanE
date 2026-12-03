using System.Text.RegularExpressions;
using KanbanE.BL.Farben;
using KanbanE.BL.Signale;

namespace KanbanE.BL.Tests.Signale;

[TestFixture]
public sealed class SignalwertTests
{
    [TestCase("fragen", null)]
    [TestCase("a", null)]
    [TestCase("abcdefghijklmno-12345678", null)]
    [TestCase("abcdefghijklmnopqrstuvwxy", "signal.schluessel-ungueltig")]
    [TestCase("Fragen", "signal.schluessel-ungueltig")]
    [TestCase("1a", "signal.schluessel-ungueltig")]
    [TestCase("a-", "signal.schluessel-ungueltig")]
    [TestCase("a\n", "signal.schluessel-ungueltig")]
    [TestCase("due", "signal.schluessel-reserviert")]
    [TestCase("any", "signal.schluessel-reserviert")]
    public void Schluessel_hat_eine_feste_Form_und_reservierte_Werte(string text, string? fehler)
    {
        Assert.That(Signalschluessel.Pruefe(text), Is.EqualTo(fehler));
    }

    [TestCase("  Ich habe Fragen  ", "Ich habe Fragen")]
    [TestCase(" a ", "a")]
    [TestCase("  ", null)]
    [TestCase("\tHallo", null)]
    [TestCase("Hallo\nWelt", null)]
    [TestCase("Hallo \u2028", null)]
    [TestCase("Hallo\u2029Welt", null)]
    [TestCase("a\u200Bb", null)]
    [TestCase("a\u202Eb", null)]
    [TestCase("Fragen\u200E", null)]
    [TestCase(" Rene\u0301 ", "Ren\u00E9")]
    public void Bezeichnung_trimmt_Leerraum_ohne_Steuerzeichen_zuzulassen(string text, string? erwartet)
    {
        Assert.That(Signalbezeichnung.GueltigerWert(text), Is.EqualTo(erwartet));
    }

    [Test]
    public void Bezeichnung_passt_in_die_vorgesehene_Spalte()
    {
        var maximum = new string('a', 60);
        Assert.That(Signalbezeichnung.GueltigerWert(maximum), Is.EqualTo(maximum));
        Assert.That(Signalbezeichnung.GueltigerWert(maximum + "a"), Is.Null);
    }

    [Test]
    public void Farbpalette_entspricht_den_16_Palettennamen_der_Oberflaeche()
    {
        var css = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "kd-tokens.css"));
        var namen = Regex.Matches(css, @"--kd-c-([a-z]+):").Select(treffer => treffer.Groups[1].Value).Distinct().ToArray();
        Assert.That(namen, Has.Length.EqualTo(16));
        Assert.That(Farbpalette.Namen, Is.EquivalentTo(namen));
        Assert.That(namen.All(Signalfarbe.IstGueltig), Is.True);
    }

    [TestCase("lila")]
    [TestCase("#ff0000")]
    [TestCase("Violet")]
    [TestCase(" violet")]
    public void Freie_oder_falsch_geschriebene_Farben_sind_ungueltig(string farbe)
    {
        Assert.That(Signalfarbe.IstGueltig(farbe), Is.False);
    }
}
