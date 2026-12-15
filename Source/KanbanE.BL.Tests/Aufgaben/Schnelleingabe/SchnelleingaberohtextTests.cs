using System.Diagnostics;
using KanbanE.BL.Aufgaben.Schnelleingabe;

namespace KanbanE.BL.Tests.Aufgaben.Schnelleingabe;

[TestFixture]
public sealed class SchnelleingaberohtextTests
{
    private static readonly string Lachen = char.ConvertFromUtf32(0x1F600);

    [Test]
    public void Wenn_der_Rohtext_2000_Codepunkte_hat_dann_gilt_er_und_bei_2001_ist_er_zu_lang()
    {
        Assert.That(Schnelleingaberohtext.Pruefe(new string('a', 2000)).Ausgang, Is.EqualTo(Rohtextausgang.Gueltig));
        Assert.That(Schnelleingaberohtext.Pruefe(new string('a', 2001)).Ausgang, Is.EqualTo(Rohtextausgang.ZuLang));
    }

    [Test]
    public void Wenn_die_Codepunkte_ausserhalb_der_Grundebene_liegen_dann_zaehlen_Codepunkte_und_nicht_UTF16_Einheiten()
    {
        Assert.That(Schnelleingaberohtext.Pruefe(string.Concat(Enumerable.Repeat(Lachen, 1001))).Ausgang, Is.EqualTo(Rohtextausgang.Gueltig));
        Assert.That(Schnelleingaberohtext.Pruefe(string.Concat(Enumerable.Repeat(Lachen, 2000))).Ausgang, Is.EqualTo(Rohtextausgang.Gueltig));
        Assert.That(Schnelleingaberohtext.Pruefe(string.Concat(Enumerable.Repeat(Lachen, 2001))).Ausgang, Is.EqualTo(Rohtextausgang.ZuLang));
    }

    [Test]
    public void Wenn_NFC_den_Text_dehnt_dann_zaehlt_die_Speicherform()
    {
        var gedehnt = string.Concat(Enumerable.Repeat("\u0958", 1001));
        var gleichlang = string.Concat(Enumerable.Repeat("\u212B", 2000));

        Assert.That(Schnelleingaberohtext.Pruefe(gedehnt).Ausgang, Is.EqualTo(Rohtextausgang.ZuLang));
        Assert.That(Schnelleingaberohtext.Pruefe(gleichlang).Ausgang, Is.EqualTo(Rohtextausgang.Gueltig));
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("Login\u202ereparieren")]
    [TestCase("a\u200Bb")]
    [TestCase("a\tb")]
    [TestCase("a\nb")]
    [TestCase("\u3164")]
    public void Wenn_der_Rohtext_leer_ist_oder_ein_verbotenes_Zeichen_traegt_dann_ist_er_ungueltig(string roh)
    {
        Assert.That(Schnelleingaberohtext.Pruefe(roh).Ausgang, Is.EqualTo(Rohtextausgang.Ungueltig));
    }

    [Test]
    public void Wenn_der_Rohtext_ein_einzelnes_Ersatzzeichen_traegt_dann_ist_er_ungueltig_und_wirft_nie()
    {
        Assert.That(Schnelleingaberohtext.Pruefe("a\ud800b").Ausgang, Is.EqualTo(Rohtextausgang.Ungueltig));
        Assert.That(Schnelleingaberohtext.Pruefe("a\udc00b").Ausgang, Is.EqualTo(Rohtextausgang.Ungueltig));
    }

    [Test]
    public void Wenn_der_Text_ein_Nichtzeichen_traegt_dann_wirft_die_Normalisierung_nicht()
    {
        Assert.DoesNotThrow(() => Schnelleingaberohtext.Pruefe("Login \uFFFE @jb"));
    }

    // Matrix L4: die Rohtextzerlegung ist linear. Verhältnis der Laufzeiten bei doppelter Länge (kleinste von 15, damit eine belastete Maschine das Ergebnis nicht verfälscht), nie eine Wanduhr.
    [TestCase("@a ")]
    [TestCase("label:\"")]
    [TestCase("a:")]
    [TestCase("\\")]
    [TestCase("@")]
    [TestCase("due:")]
    [TestCase("x ")]
    [TestCase("\u0301")]
    public void Wenn_der_Text_pathologisch_ist_dann_waechst_die_Laufzeit_hoechstens_etwa_linear(string baustein)
    {
        var klein = Wiederhole(baustein, 4000);
        var gross = Wiederhole(baustein, 8000);

        var verhaeltnis = Kleinste(gross) / Math.Max(Kleinste(klein), 0.01);

        Assert.That(verhaeltnis, Is.LessThan(3.5));
    }

    private static string Wiederhole(string baustein, int codepunkte)
    {
        var text = string.Concat(Enumerable.Repeat(baustein, (codepunkte / baustein.Length) + 1));
        return text[..Math.Min(text.Length, codepunkte)];
    }

    private static double Kleinste(string text)
    {
        var zeiten = new List<double>();
        for (var lauf = 0; lauf < 15; lauf++)
        {
            var uhr = Stopwatch.StartNew();
            for (var wiederholung = 0; wiederholung < 200; wiederholung++)
            {
                Schnelleingabezerlegung.Zerlege(text);
            }

            zeiten.Add(uhr.Elapsed.TotalMilliseconds);
        }

        return zeiten.Min();
    }
}
