using KanbanE.BL.Abfragen;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.Tests.Personen.Verzeichnis;

[TestFixture]
public sealed class PersonenlistenpruefungTests
{
    [Test]
    public void Wenn_nichts_angegeben_ist_dann_gilt_seite_1_mit_40_eintraegen_beiden_arten_und_ohne_suchtext()
    {
        var ergebnis = Pruefe(null, null, null, null);

        Assert.That(ergebnis, Is.EqualTo(Personenlistenpruefergebnis.Zulaessig(new Personenlistenform("", null, 1, 40))));
    }

    [TestCase(" jb ", "jb")]
    [TestCase("bauer", "bauer")]
    [TestCase("", "")]
    [TestCase("   ", "")]
    [TestCase(" bau\u3000", "bau")]
    [TestCase("\u00a0bau", "bau")]
    [TestCase("\t", "")]
    [TestCase("\n", "")]
    [TestCase("\r", "")]
    [TestCase("a\u0085", "a")]
    [TestCase("\tbau\t", "bau")]
    [TestCase("50%_[x]", "50%_[x]")]
    public void Wenn_der_suchtext_randleerraum_hat_dann_wird_er_getrimmt_und_platzhalter_bleiben_woertlich(string roh, string suchtext)
    {
        var ergebnis = Pruefe(roh, null, "2", "20");

        Assert.That(ergebnis, Is.EqualTo(Personenlistenpruefergebnis.Zulaessig(new Personenlistenform(suchtext, null, 2, 20))));
    }

    [Test]
    public void Wenn_der_suchtext_64_utf16_einheiten_hat_dann_gueltig_mit_65_oder_66_ungueltig()
    {
        var vierundsechzig = new string('a', 64);
        var zweiUndDreissigEmoji = string.Concat(Enumerable.Repeat("\U0001F600", 32));

        Assert.That(Pruefe(vierundsechzig, null, null, null).Form?.Suchtext, Is.EqualTo(vierundsechzig));
        Assert.That(Pruefe(zweiUndDreissigEmoji, null, null, null).Form?.Suchtext, Is.EqualTo(zweiUndDreissigEmoji));
        Assert.That(Pruefe(" " + vierundsechzig + " ", null, null, null).Form?.Suchtext, Is.EqualTo(vierundsechzig));
        Assert.That(Pruefe(vierundsechzig + "a", null, null, null).Grund, Is.EqualTo(Personenlistenformgrund.Suche));
        Assert.That(Pruefe(zweiUndDreissigEmoji + "\U0001F600", null, null, null).Grund, Is.EqualTo(Personenlistenformgrund.Suche));
    }

    [TestCase("a\u0000b")]
    [TestCase("a\u0001")]
    [TestCase("a\u001bb")]
    [TestCase("a\u007fb")]
    [TestCase("a\nb")]
    [TestCase("a\rb")]
    [TestCase("a\u0085b")]
    [TestCase("a\tb")]
    [TestCase("\u0000")]
    public void Wenn_der_suchtext_ein_steuerzeichen_enthaelt_dann_ist_er_ungueltig(string roh)
    {
        Assert.That(Pruefe(roh, null, null, null).Grund, Is.EqualTo(Personenlistenformgrund.Suche));
    }

    [TestCase("human", Personenart.Mensch)]
    [TestCase("agent", Personenart.Agent)]
    public void Wenn_die_art_human_oder_agent_ist_dann_filtert_die_form_nach_ihr(string art, Personenart erwartet)
    {
        Assert.That(Pruefe(null, art, null, null).Form, Is.EqualTo(new Personenlistenform("", erwartet, 1, 40)));
    }

    [TestCase("Human")]
    [TestCase("AGENT")]
    [TestCase(" agent")]
    [TestCase("agent ")]
    [TestCase("")]
    [TestCase("agent,human")]
    [TestCase("agent\u0000")]
    [TestCase("\u0430gent")]
    [TestCase("all")]
    [TestCase("'")]
    [TestCase("1")]
    public void Wenn_die_art_nicht_genau_human_oder_agent_ist_dann_ist_sie_ungueltig(string art)
    {
        Assert.That(Pruefe(null, art, null, null), Is.EqualTo(Personenlistenpruefergebnis.Ungueltig(Personenlistenformgrund.Art)));
    }

    // Matrix L1 (Angriffsmatrix-I0233): „filter= leer / alle“ liefert alle Personen, wie ohne Angabe.
    [TestCase(null)]
    [TestCase("")]
    [TestCase("alle")]
    public void Wenn_kein_filter_leer_oder_alle_angegeben_ist_dann_gilt_alle(string? filter)
    {
        Assert.That(PruefeMitFilter(null, filter).Form?.Filter, Is.EqualTo(Personenfilter.Alle));
    }

    [TestCase("Alle")]
    [TestCase("ALLE")]
    [TestCase(" alle")]
    [TestCase("alle ")]
    public void Wenn_alle_anders_geschrieben_ist_dann_ist_der_filter_ungueltig(string filter)
    {
        Assert.That(PruefeMitFilter(null, filter), Is.EqualTo(Personenlistenpruefergebnis.Ungueltig(Personenlistenformgrund.Filter)));
    }

    [TestCase("mit-anmeldung", Personenfilter.MitAnmeldung)]
    [TestCase("ohne-anmeldung", Personenfilter.OhneAnmeldung)]
    [TestCase("agenten", Personenfilter.Agenten)]
    [TestCase("stillgelegte", Personenfilter.Stillgelegte)]
    public void Wenn_der_filter_ein_bekannter_wert_ist_dann_traegt_die_form_ihn_und_keine_art(string filter, Personenfilter erwartet)
    {
        Assert.That(PruefeMitFilter(null, filter).Form, Is.EqualTo(new Personenlistenform("", null, 1, 40, erwartet)));
    }

    [TestCase("Agenten")]
    [TestCase("AGENTEN")]
    [TestCase("x")]
    [TestCase(" agenten")]
    [TestCase("agenten ")]
    [TestCase("agent")]
    [TestCase("mit_anmeldung")]
    [TestCase("agenten,stillgelegte")]
    [TestCase("agenten\u0000")]
    [TestCase("\u0430genten")]
    [TestCase("'")]
    public void Wenn_der_filter_kein_bekannter_wert_ist_dann_ist_er_ungueltig(string filter)
    {
        Assert.That(PruefeMitFilter(null, filter), Is.EqualTo(Personenlistenpruefergebnis.Ungueltig(Personenlistenformgrund.Filter)));
    }

    [Test]
    public void Wenn_der_filter_65_zeichen_hat_dann_ist_er_ungueltig()
    {
        Assert.That(PruefeMitFilter(null, new string('a', 65)).Grund, Is.EqualTo(Personenlistenformgrund.Filter));
    }

    [TestCase("agent", "agenten")]
    [TestCase("human", "mit-anmeldung")]
    [TestCase("agent", "stillgelegte")]
    [TestCase("agent", "alle")]
    [TestCase("human", "")]
    public void Wenn_filter_und_art_zusammen_kommen_dann_ist_der_filter_ungueltig_weil_eine_anfrage_eine_lesart_hat(string art, string filter)
    {
        Assert.That(PruefeMitFilter(art, filter), Is.EqualTo(Personenlistenpruefergebnis.Ungueltig(Personenlistenformgrund.Filter)));
    }

    [Test]
    public void Wenn_der_filter_mehrfach_kommt_dann_ist_er_ungueltig()
    {
        var ergebnis = Personenlistenpruefung.Pruefe(Abfragewert.Aus([]), Abfragewert.Aus([]), Abfragewert.Aus(["agenten", "agenten"]),
            Abfragewert.Aus([]), Abfragewert.Aus([]));

        Assert.That(ergebnis.Grund, Is.EqualTo(Personenlistenformgrund.Filter));
    }

    [Test]
    public void Wenn_art_und_filter_ungueltig_sind_dann_gilt_die_rangfolge_art_vor_filter_vor_seite()
    {
        Assert.That(PruefeMitFilter("x", "y").Grund, Is.EqualTo(Personenlistenformgrund.Art));
        Assert.That(Personenlistenpruefung.Pruefe(Abfragewert.Aus([]), Abfragewert.Aus([]), Abfragewert.Aus(["y"]),
            Abfragewert.Aus(["0"]), Abfragewert.Aus([])).Grund,
            Is.EqualTo(Personenlistenformgrund.Filter));
    }

    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("01")]
    [TestCase("1.5")]
    [TestCase("1e1")]
    [TestCase("abc")]
    [TestCase("")]
    [TestCase(" 1")]
    [TestCase("+1")]
    [TestCase("1,2")]
    [TestCase("\uff12")]
    [TestCase("99999999999999999999")]
    [TestCase("2147483648")]
    [TestCase("-2147483648")]
    public void Wenn_die_seite_keine_kanonische_zahl_von_1_bis_int_max_ist_dann_ist_sie_ungueltig(string seite)
    {
        Assert.That(Pruefe(null, null, seite, null), Is.EqualTo(Personenlistenpruefergebnis.Ungueltig(Personenlistenformgrund.Seite)));
    }

    [TestCase("1", 1)]
    [TestCase("1000", 1000)]
    [TestCase("1001", 1001)]
    [TestCase("2147483647", int.MaxValue)]
    [TestCase("999", 999)]
    public void Wenn_die_seite_zwischen_1_und_int_max_liegt_dann_gilt_sie(string seite, int erwartet)
    {
        Assert.That(Pruefe(null, null, seite, null).Form?.Seite, Is.EqualTo(erwartet));
    }

    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("101")]
    [TestCase("abc")]
    [TestCase("")]
    [TestCase("1e1")]
    [TestCase(" 5")]
    [TestCase("5,6")]
    public void Wenn_pro_seite_keine_zahl_von_1_bis_100_ist_dann_ist_sie_ungueltig(string proSeite)
    {
        Assert.That(Pruefe(null, null, null, proSeite), Is.EqualTo(Personenlistenpruefergebnis.Ungueltig(Personenlistenformgrund.ProSeite)));
    }

    [TestCase("1", 1)]
    [TestCase("40", 40)]
    [TestCase("100", 100)]
    public void Wenn_pro_seite_zwischen_1_und_100_liegt_dann_gilt_sie(string proSeite, int erwartet)
    {
        Assert.That(Pruefe(null, null, null, proSeite).Form?.ProSeite, Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_ein_parameter_mehrfach_kommt_dann_ist_er_ungueltig_auch_wenn_ein_wert_leer_ist()
    {
        Assert.That(PruefeMehrfach(["a", "b"], [], [], []).Grund, Is.EqualTo(Personenlistenformgrund.Suche));
        Assert.That(PruefeMehrfach(["a", ""], [], [], []).Grund, Is.EqualTo(Personenlistenformgrund.Suche));
        Assert.That(PruefeMehrfach([], ["agent", "human"], [], []).Grund, Is.EqualTo(Personenlistenformgrund.Art));
        Assert.That(PruefeMehrfach([], [], ["1", "2"], []).Grund, Is.EqualTo(Personenlistenformgrund.Seite));
        Assert.That(PruefeMehrfach([], [], [], ["5", "5"]).Grund, Is.EqualTo(Personenlistenformgrund.ProSeite));
    }

    [Test]
    public void Wenn_alle_vier_werte_ungueltig_sind_dann_gilt_die_feste_rangfolge_suche_art_seite_pro_seite()
    {
        var zuLang = new string('a', 65);

        Assert.That(Pruefe(zuLang, "x", "0", "101").Grund, Is.EqualTo(Personenlistenformgrund.Suche));
        Assert.That(Pruefe("ok", "x", "0", "101").Grund, Is.EqualTo(Personenlistenformgrund.Art));
        Assert.That(Pruefe("ok", "agent", "0", "101").Grund, Is.EqualTo(Personenlistenformgrund.Seite));
        Assert.That(Pruefe("ok", "agent", "1", "101").Grund, Is.EqualTo(Personenlistenformgrund.ProSeite));
    }

    [Test]
    public void Wenn_seite_1000_mit_100_je_seite_gelesen_wird_dann_ueberspringt_die_form_99900_zeilen_ohne_ueberlauf()
    {
        var form = Pruefe(null, null, "1000", "100").Form;

        Assert.That(form?.Ueberspringen, Is.EqualTo(99_900L));
    }

    private static Personenlistenpruefergebnis Pruefe(string? q, string? art, string? seite, string? proSeite) =>
        Personenlistenpruefung.Pruefe(Wert(q), Wert(art), Wert(null), Wert(seite), Wert(proSeite));

    private static Personenlistenpruefergebnis PruefeMitFilter(string? art, string? filter) =>
        Personenlistenpruefung.Pruefe(Wert(null), Wert(art), Wert(filter), Wert(null), Wert(null));

    private static Personenlistenpruefergebnis PruefeMehrfach(string[] q, string[] art, string[] seite, string[] proSeite) =>
        Personenlistenpruefung.Pruefe(Abfragewert.Aus(q), Abfragewert.Aus(art), Abfragewert.Aus([]),
            Abfragewert.Aus(seite), Abfragewert.Aus(proSeite));

    private static Abfragewert Wert(string? text)
    {
        if (text is null)
        {
            return Abfragewert.Aus([]);
        }

        return Abfragewert.Aus([text]);
    }
}
