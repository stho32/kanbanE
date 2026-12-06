using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.IntegrationTests.Personen.Verzeichnis;

// B0913, Angriffsmatrix I0233 S1, S2, S3, S5, S6: der Anmeldename trifft nur im Suchbereich des Superadmin; sonst ist die Antwort die eines Suchtexts ohne Treffer.
[TestFixture]
public class PersonenverzeichnisAnmeldenamensucheTests
{
    [TestCase("jbauer", new[] { "jb" })]
    [TestCase("JBAUER", new[] { "jb" })]
    [TestCase("ｊｂａｕｅｒ", new[] { "jb" })]
    [TestCase("alind", new[] { "al" })]
    [TestCase("jbau", new[] { "jb" })]
    [TestCase("bauer", new[] { "jb" })]
    [TestCase("%", new string[0])]
    [TestCase("_", new string[0])]
    [TestCase("[", new string[0])]
    public async Task Wenn_der_suchbereich_den_anmeldenamen_einschliesst_dann_trifft_der_suchtext_auch_ihn(string suchtext, string[] erwartet)
    {
        await using var datenbank = await Personenbestand.MitDenSechsPersonenUndIhrenAnmeldungenAsync();
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var seite = await repository.LiesSeiteAsync(Form(suchtext, Suchbereich.NameKuerzelUndAnmeldename), CancellationToken.None);

        Assert.That(seite.PersonIds, Has.Count.EqualTo(erwartet.Length));
        Assert.That(Kuerzel(seite), Is.EqualTo(erwartet));
        Assert.That(seite.Gesamt, Is.EqualTo(erwartet.Length));
    }

    [TestCase("jbauer", "qqqqqq")]
    [TestCase("alind", "qqqqq")]
    [TestCase("jbau", "qqqq")]
    [TestCase("JBAUER", "QQQQQQ")]
    [TestCase("ｊｂａｕｅｒ", "qqqqqq")]
    public async Task Wenn_der_suchbereich_name_und_kuerzel_ist_dann_gleicht_ein_anmeldename_einem_suchtext_ohne_treffer(string anmeldename, string ohneTreffer)
    {
        await using var datenbank = await Personenbestand.MitDenSechsPersonenUndIhrenAnmeldungenAsync();
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        foreach (var filter in Enum.GetValues<Personenfilter>())
        {
            var gesucht = await repository.LiesSeiteAsync(Form(anmeldename, Suchbereich.NameUndKuerzel, filter), CancellationToken.None);
            var leer = await repository.LiesSeiteAsync(Form(ohneTreffer, Suchbereich.NameUndKuerzel, filter), CancellationToken.None);

            Assert.That((gesucht.Zeilenanzahl, gesucht.Gesamt, gesucht.Lesezaehlung), Is.EqualTo((0, 0, leer.Lesezaehlung)), filter.ToString());
            Assert.That(leer.Zeilenanzahl, Is.Zero, "Positivkontrolle: der Suchtext ohne Treffer");
        }
    }

    [Test]
    public async Task Wenn_der_name_oder_das_kuerzel_gesucht_wird_dann_finden_beide_suchbereiche_dieselbe_person()
    {
        await using var datenbank = await Personenbestand.MitDenSechsPersonenUndIhrenAnmeldungenAsync();
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        foreach (var suchtext in new[] { "bauer", "jb", "Jonas" })
        {
            var eng = await repository.LiesSeiteAsync(Form(suchtext, Suchbereich.NameUndKuerzel), CancellationToken.None);
            var weit = await repository.LiesSeiteAsync(Form(suchtext, Suchbereich.NameKuerzelUndAnmeldename), CancellationToken.None);

            Assert.That(Kuerzel(eng), Is.EqualTo(new[] { "jb" }), suchtext);
            Assert.That(Kuerzel(weit), Is.EqualTo(Kuerzel(eng)), suchtext);
        }
    }

    [Test]
    public async Task Wenn_die_seite_gelesen_wird_dann_gehoert_zu_jeder_zeile_ihre_person_id_in_derselben_reihenfolge_und_es_bleibt_bei_zwei_abfragen()
    {
        await using var datenbank = await Personenbestand.MitDenSechsPersonenUndIhrenAnmeldungenAsync();
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        foreach (var bereich in Enum.GetValues<Suchbereich>())
        {
            var seite = await repository.LiesSeiteAsync(Form("", bereich), CancellationToken.None);

            Assert.That(seite.Lesezaehlung.Abfragen, Is.EqualTo(2), bereich.ToString());
            Assert.That(seite.PersonIds, Is.Unique.And.Count.EqualTo(6));
        }
    }

    [Test]
    public async Task Wenn_drei_personen_denselben_namen_tragen_dann_bestimmen_name_und_kuerzel_die_reihenfolge_und_nie_der_anmeldename()
    {
        await using var datenbank = await Personenbestand.MitSaUndMiAsync();
        await Personenbestand.LegeAnAsync(datenbank, [new Bestandsperson("jb3", "Jonas Bauer", Personenbestand.Mensch, "aaa"), new Bestandsperson("jb", "Jonas Bauer",
            Personenbestand.Mensch, "mmm"), new Bestandsperson("jb2", "Jonas Bauer", Personenbestand.Mensch, "zzz")]);
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        foreach (var bereich in Enum.GetValues<Suchbereich>())
        {
            var seite = await repository.LiesSeiteAsync(Form("jonas", bereich), CancellationToken.None);

            Assert.That(Kuerzel(seite), Is.EqualTo(new[] { "jb", "jb2", "jb3" }), bereich.ToString());
        }
    }

    [Test]
    public async Task Wenn_der_suchbereich_unbekannt_ist_dann_bricht_das_lesen_ab_statt_den_anmeldenamen_zu_oeffnen()
    {
        await using var datenbank = await Personenbestand.MitDenSechsPersonenUndIhrenAnmeldungenAsync();
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => repository.LiesSeiteAsync(Form("jbauer", (Suchbereich)99), CancellationToken.None));
    }

    private static Personenlistenform Form(string suchtext, Suchbereich bereich, Personenfilter filter = Personenfilter.Alle) =>
        new(suchtext, null, 1, 100, filter, bereich);

    private static List<string> Kuerzel(Personenseite seite)
    {
        var kuerzel = new List<string>();
        foreach (var zeile in seite)
        {
            kuerzel.Add(zeile.Kuerzel);
        }

        return kuerzel;
    }
}
