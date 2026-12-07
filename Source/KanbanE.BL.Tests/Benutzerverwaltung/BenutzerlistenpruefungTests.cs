using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzerverwaltung;

namespace KanbanE.BL.Tests.Benutzerverwaltung;

[TestFixture]
public sealed class BenutzerlistenpruefungTests
{
    [Test]
    public void Wenn_nichts_angegeben_ist_dann_gilt_seite_1_mit_40_eintraegen_ohne_suchtext()
    {
        var ergebnis = Pruefe(null, null, null);

        Assert.That(ergebnis, Is.EqualTo(Benutzerlistenpruefergebnis.Gueltig(new Benutzerlistenform("", 1, 40))));
    }

    [TestCase(" bau ", "bau")]
    [TestCase("bauer", "bauer")]
    [TestCase("", "")]
    [TestCase("   ", "")]
    [TestCase(" bau　", "bau")]
    [TestCase("50%_[x]", "50%_[x]")]
    public void Wenn_der_suchtext_randleerraum_hat_dann_wird_er_getrimmt_und_platzhalter_bleiben_woertlich(string roh, string suchtext)
    {
        var ergebnis = Pruefe(roh, "2", "20");

        Assert.That(ergebnis, Is.EqualTo(Benutzerlistenpruefergebnis.Gueltig(new Benutzerlistenform(suchtext, 2, 20))));
    }

    [Test]
    public void Wenn_der_suchtext_64_utf16_einheiten_hat_dann_gueltig_mit_65_ungueltig()
    {
        var vierundsechzig = new string('a', 64);
        var zweiUndDreissigEmoji = string.Concat(Enumerable.Repeat("\U0001F600", 32));

        Assert.That(Pruefe(vierundsechzig, null, null).Form, Is.EqualTo(new Benutzerlistenform(vierundsechzig, 1, 40)));
        Assert.That(Pruefe(zweiUndDreissigEmoji, null, null).Form, Is.EqualTo(new Benutzerlistenform(zweiUndDreissigEmoji, 1, 40)));
        Assert.That(Pruefe(vierundsechzig + "a", null, null).Grund, Is.EqualTo(Benutzerlistenformgrund.Suche));
        Assert.That(Pruefe(zweiUndDreissigEmoji + "\U0001F600", null, null).Grund, Is.EqualTo(Benutzerlistenformgrund.Suche));
    }

    [TestCase("a\u0000b")]
    [TestCase("a\u0001")]
    [TestCase("a\u001bb")]
    [TestCase("a\u007fb")]
    [TestCase("a\nb")]
    [TestCase("a\rb")]
    [TestCase("a\u0085b")]
    public void Wenn_der_suchtext_ein_steuerzeichen_enthaelt_dann_ist_er_ungueltig(string roh)
    {
        Assert.That(Pruefe(roh, null, null).Grund, Is.EqualTo(Benutzerlistenformgrund.Suche));
    }

    [TestCase("0")]
    [TestCase("01")]
    [TestCase("-1")]
    [TestCase("1.5")]
    [TestCase("1e1")]
    [TestCase("abc")]
    [TestCase("")]
    [TestCase(" 1")]
    [TestCase("２")]
    [TestCase("+1")]
    [TestCase("2147483648")]
    [TestCase("99999999999999999999")]
    public void Wenn_die_seite_keine_zahl_ab_1_ist_dann_ist_sie_ungueltig(string seite)
    {
        Assert.That(Pruefe(null, seite, null).Grund, Is.EqualTo(Benutzerlistenformgrund.Seite));
    }

    [TestCase("1", 1)]
    [TestCase("2", 2)]
    [TestCase("2147483647", int.MaxValue)]
    public void Wenn_die_seite_eine_zahl_ab_1_ist_dann_gilt_sie(string seite, int erwartet)
    {
        Assert.That(Pruefe(null, seite, null).Form, Is.EqualTo(new Benutzerlistenform("", erwartet, 40)));
    }

    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("101")]
    [TestCase("040")]
    [TestCase("abc")]
    [TestCase("")]
    public void Wenn_pro_seite_ausserhalb_1_bis_100_liegt_dann_ist_sie_ungueltig(string proSeite)
    {
        Assert.That(Pruefe(null, null, proSeite).Grund, Is.EqualTo(Benutzerlistenformgrund.ProSeite));
    }

    [TestCase("1", 1)]
    [TestCase("40", 40)]
    [TestCase("100", 100)]
    public void Wenn_pro_seite_zwischen_1_und_100_liegt_dann_gilt_sie(string proSeite, int erwartet)
    {
        Assert.That(Pruefe(null, null, proSeite).Form, Is.EqualTo(new Benutzerlistenform("", 1, erwartet)));
    }

    [Test]
    public void Wenn_ein_parameter_doppelt_kommt_dann_ist_er_ungueltig_auch_wenn_jeder_wert_fuer_sich_gilt()
    {
        var doppelt = Abfragewert.Aus(["a", "b"]);

        var suche = Benutzerlistenpruefung.Pruefe(doppelt, Abfragewert.Aus([]), Abfragewert.Aus([]));
        var seite = Benutzerlistenpruefung.Pruefe(Abfragewert.Aus([]), Abfragewert.Aus(["1", "1"]), Abfragewert.Aus([]));
        var proSeite = Benutzerlistenpruefung.Pruefe(Abfragewert.Aus([]), Abfragewert.Aus([]), Abfragewert.Aus(["40", "40"]));

        Assert.That(suche.Grund, Is.EqualTo(Benutzerlistenformgrund.Suche));
        Assert.That(seite.Grund, Is.EqualTo(Benutzerlistenformgrund.Seite));
        Assert.That(proSeite.Grund, Is.EqualTo(Benutzerlistenformgrund.ProSeite));
    }

    [Test]
    public void Wenn_mehrere_Parameter_ungueltig_sind_dann_gewinnt_die_suche_vor_seite_vor_pro_seite()
    {
        var zuLang = new string('a', 65);

        Assert.That(Pruefe(zuLang, "0", "101").Grund, Is.EqualTo(Benutzerlistenformgrund.Suche));
        Assert.That(Pruefe(zuLang, "1", "101").Grund, Is.EqualTo(Benutzerlistenformgrund.Suche));
        Assert.That(Pruefe("bauer", "0", "101").Grund, Is.EqualTo(Benutzerlistenformgrund.Seite));
        Assert.That(Pruefe("bauer", "1", "101").Grund, Is.EqualTo(Benutzerlistenformgrund.ProSeite));
    }

    [Test]
    public void Wenn_die_letzte_seite_bei_hoechster_seitenzahl_gerechnet_wird_dann_laeuft_der_versatz_nicht_ueber()
    {
        var form = Pruefe(null, "2147483647", "100").Form!;

        Assert.That(form.Ueberspringen, Is.EqualTo(2147483646L * 100));
    }

    private static Benutzerlistenpruefergebnis Pruefe(string? q, string? seite, string? proSeite)
    {
        return Benutzerlistenpruefung.Pruefe(Wert(q), Wert(seite), Wert(proSeite));
    }

    private static Abfragewert Wert(string? text)
    {
        if (text is null)
        {
            return Abfragewert.Aus([]);
        }

        return Abfragewert.Aus([text]);
    }
}
