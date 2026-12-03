using System.Text.RegularExpressions;
using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.BL.Tests.Klassenvorgabe;

public sealed class KlassenwertTests
{
    [TestCase("bug", null)]
    [TestCase("feature", null)]
    [TestCase("a", null)]
    [TestCase("a12345678901234567890123", null)]
    [TestCase("a123456789012345678901234", "klasse.schluessel-ungueltig")]
    [TestCase("Bug", "klasse.schluessel-ungueltig")]
    [TestCase("1a", "klasse.schluessel-ungueltig")]
    [TestCase("a-", "klasse.schluessel-ungueltig")]
    [TestCase("a\n", "klasse.schluessel-ungueltig")]
    [TestCase("none", "klasse.schluessel-reserviert")]
    public void Schluessel_hat_eine_feste_Form_und_none_ist_reserviert(string text, string? code)
    {
        Assert.That(Klassenschluessel.Pruefe(text), Is.EqualTo(code));
    }

    [TestCase("  Fehler  ", "Fehler")]
    [TestCase("a", "a")]
    [TestCase("", null)]
    [TestCase("   ", null)]
    [TestCase("Vor\nNach", null)]
    [TestCase("Vor\u2028Nach", null)]
    [TestCase("Vor\u2029Nach", null)]
    [TestCase("\tRand", null)]
    [TestCase("<b>x</b>", "<b>x</b>")]
    [TestCase("a\u202Eb", null)]
    [TestCase("a\u200Bb", null)]
    [TestCase("Alt\u202Ewert", null)]
    [TestCase("\u200DFehler", null)]
    [TestCase("Al\u200Dpha", "Al\u200Dpha")]
    [TestCase(" Rene\u0301 ", "Ren\u00E9")]
    public void Bezeichnung_trimmt_und_erlaubt_weder_Steuerzeichen_noch_Zeilenumbruch(string text, string? erwartet)
    {
        Assert.That(Klassenbezeichnung.GueltigerWert(text), Is.EqualTo(erwartet));
    }

    [Test]
    public void Bezeichnung_passt_in_die_Speicherspalte()
    {
        var maximum = new string('a', 60);
        Assert.That(Klassenbezeichnung.GueltigerWert(maximum), Is.EqualTo(maximum));
        Assert.That(Klassenbezeichnung.GueltigerWert(maximum + "a"), Is.Null);
    }

    [TestCase("#abc")]
    [TestCase("#12345")]
    [TestCase("#1234567")]
    [TestCase("lila")]
    [TestCase("rgb(0,0,0)")]
    [TestCase("#ff0000;x")]
    [TestCase("#１２３４５６")]
    [TestCase("")]
    [TestCase("#b04a8c\n")]
    [TestCase(" #b04a8c")]
    [TestCase("RED")]
    [TestCase("red;background:url(x)")]
    [TestCase("blue;color:red")]
    [TestCase("red ")]
    public void Ungueltige_Farben_haben_keinen_Wert(string farbe)
    {
        var ergebnis = Klassenfarbe.Pruefe(farbe, Klassenthemen.Instanz);

        Assert.That(ergebnis, Is.EqualTo(((string?)null, "klasse.farbe-ungueltig")));
    }

    [Test]
    public void Freie_Farbe_wird_klein_und_bei_schlechtem_Kontrast_abgewiesen()
    {
        var instanz = Klassenthemen.Instanz;
        var themen = new Klassenthemen(instanz.Hell with { Anteil = 1 }, instanz.Dunkel with { Anteil = 1 });

        Assert.That(Klassenfarbe.Pruefe("#B04A8C", instanz), Is.EqualTo(("#b04a8c", (string?)null)));
        Assert.That(Klassenfarbe.Pruefe("#808080", themen), Is.EqualTo(((string?)null, "klasse.farbe-kontrast")));
    }

    [Test]
    public void Jede_Css_Palettenfarbe_wird_ohne_die_Probe_fuer_freie_Farben_angenommen()
    {
        var css = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "kd-tokens.css"));
        var farben = Regex.Matches(css, @"--kd-c-([a-z]+):").Select(treffer => treffer.Groups[1].Value).Distinct().ToArray();
        var schwarz = Srgb.AusHex("#000000");
        var thema = new Klassenthema(schwarz, schwarz, 0);

        Assert.That(farben, Has.Length.EqualTo(16));
        foreach (var farbe in farben)
        {
            Assert.That(Klassenfarbe.Pruefe(farbe, new(thema, thema)), Is.EqualTo((farbe, (string?)null)));
        }
    }
}
