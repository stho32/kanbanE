using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Verzeichnis;
using KanbanE.BL.Personen.Zustand;

namespace KanbanE.BL.IntegrationTests.Personen.Verzeichnis;

[TestFixture]
public class PersonenverzeichnisRepositoryTests
{
    [Test]
    public async Task Wenn_Personennamen_ohne_Akzente_gelesen_werden_dann_finden_Liste_und_Suche_die_Personen()
    {
        await using var datenbank = await Personenbestand.MitSaUndMiAsync();
        await Personenbestand.LegeAnAsync(datenbank,
            [new("jm", "Jana Müller", Personenbestand.Mensch, "jmueller"),
             new("zh", "Zoë Hart", Personenbestand.Mensch),
             new("aj", "Ada Jm", Personenbestand.Mensch)]);
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        foreach (var (suchtext, erwartet) in new[] { ("muller", "jm"), ("MULLER", "jm"), ("Müller", "jm"), ("zoe", "zh") })
        {
            var liste = await repository.LiesSeiteAsync(Form(suchtext: suchtext), CancellationToken.None);
            var suche = await repository.SucheAsync(suchtext, 21, CancellationToken.None);

            Assert.That(Kuerzel(liste), Is.EqualTo(new[] { erwartet }), suchtext);
            Assert.That(Suchkuerzel(suche), Is.EqualTo(new[] { erwartet }), suchtext);
        }

        var mitKuerzel = await repository.SucheAsync("JM", 21, CancellationToken.None);
        Assert.That(Suchkuerzel(mitKuerzel), Is.EqualTo(new[] { "jm", "aj" }));
    }

    private static IReadOnlyList<string> Suchkuerzel(Personensuchzeilen treffer)
    {
        var kuerzel = new List<string>();
        foreach (var zeile in treffer)
        {
            kuerzel.Add(zeile.Kuerzel);
        }
        return kuerzel;
    }

    [Test]
    public async Task Wenn_45_personen_zu_40_je_seite_gelesen_werden_dann_teilen_sich_die_seiten_nach_name_und_gesamt_ist_ueberall_45()
    {
        await using var datenbank = await Personenbestand.Mit45PersonenAsync();
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var seite1 = await repository.LiesSeiteAsync(Form(seite: 1, proSeite: 40), CancellationToken.None);
        var seite2 = await repository.LiesSeiteAsync(Form(seite: 2, proSeite: 40), CancellationToken.None);
        var seite3 = await repository.LiesSeiteAsync(Form(seite: 3, proSeite: 40), CancellationToken.None);

        var erwarteteSeite1 = new[] { "Architekt", "Entwickler", "Mira Imhof" }.Concat(Enumerable.Range(1, 37).Select(nummer => $"Person {nummer:00}"));
        Assert.That(Namen(seite1), Is.EqualTo(erwarteteSeite1));
        Assert.That(Namen(seite2), Is.EqualTo(new[] { "Person 38", "Person 39", "Person 40", "Planer", "Superadmin" }));
        Assert.That(seite3.Zeilenanzahl, Is.Zero);
        Assert.That((seite1.Gesamt, seite2.Gesamt, seite3.Gesamt), Is.EqualTo((45, 45, 45)));
        var alle = Zeilen(seite1).Concat(Zeilen(seite2)).ToList();
        Assert.That(alle.Select(zeile => zeile.Kuerzel).Distinct().Count(), Is.EqualTo(45), "jede Person genau einmal");
        Assert.That(alle.Where(zeile => zeile.MitBenutzer).Select(zeile => zeile.Kuerzel).Order(), Is.EqualTo(new[] { "mi", "sa" }));
        Assert.That(alle.Count(zeile => !zeile.MitBenutzer), Is.EqualTo(43));
        Assert.That(alle.Single(zeile => zeile.Kuerzel == "entw"), Is.EqualTo(new Personenzeile("entw", "Entwickler", Personenart.Agent, false, Personenzustand.Aktiv)));
        Assert.That(alle.Single(zeile => zeile.Kuerzel == "mi"), Is.EqualTo(new Personenzeile("mi", "Mira Imhof", Personenart.Mensch, true, Personenzustand.Aktiv)));
        Assert.That(alle.Single(zeile => zeile.Kuerzel == "p1"), Is.EqualTo(new Personenzeile("p1", "Person 01", Personenart.Mensch, false, Personenzustand.Aktiv)));
    }

    [TestCase(Personenfilter.Alle, new[] { "al", "entw", "jb", "mi", "pk", "sa" })]
    [TestCase(Personenfilter.MitAnmeldung, new[] { "jb", "mi", "sa" })]
    [TestCase(Personenfilter.OhneAnmeldung, new[] { "pk" })]
    [TestCase(Personenfilter.Agenten, new[] { "entw" })]
    [TestCase(Personenfilter.Stillgelegte, new[] { "al" })]
    public async Task Wenn_nach_dem_filter_gelesen_wird_dann_kommen_genau_die_personen_des_filters_und_gesamt_stimmt(Personenfilter filter, string[] erwartet)
    {
        await using var datenbank = await Personenbestand.MitDenSechsPersonenAsync();
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var seite = await repository.LiesSeiteAsync(Form(filter: filter, proSeite: 100), CancellationToken.None);

        Assert.That(Kuerzel(seite).Order(), Is.EqualTo(erwartet));
        Assert.That(seite.Gesamt, Is.EqualTo(erwartet.Length));
    }

    [Test]
    public async Task Wenn_die_vier_filter_gelesen_werden_dann_ergeben_sie_zusammen_alle_sechs_personen_je_genau_einmal()
    {
        await using var datenbank = await Personenbestand.MitDenSechsPersonenAsync();
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var zerlegung = new List<string>();
        foreach (var filter in new[] { Personenfilter.MitAnmeldung, Personenfilter.OhneAnmeldung, Personenfilter.Agenten, Personenfilter.Stillgelegte })
        {
            zerlegung.AddRange(Kuerzel(await repository.LiesSeiteAsync(Form(filter: filter, proSeite: 100), CancellationToken.None)));
        }

        var alle = await repository.LiesSeiteAsync(Form(proSeite: 100), CancellationToken.None);
        Assert.That(zerlegung, Has.Count.EqualTo(6).And.Unique, "6 = 3 + 1 + 1 + 1, keine Person doppelt");
        Assert.That(zerlegung.Order(), Is.EqualTo(Kuerzel(alle).Order()));
    }

    [Test]
    public async Task Wenn_ein_filter_mit_suchtext_und_seiten_gelesen_wird_dann_filtert_der_server_vor_dem_blaettern()
    {
        await using var datenbank = await Personenbestand.MitDenSechsPersonenAsync();
        await Personenbestand.LegeAnAsync(datenbank, [new Bestandsperson("a2", "Agent Zwei", Personenbestand.Agent),
            new Bestandsperson("a3", "Agent Drei", Personenbestand.Agent), new Bestandsperson("a4", "Agent Vier", Personenbestand.Agent)]);
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var erste = await repository.LiesSeiteAsync(Form(filter: Personenfilter.Agenten, proSeite: 2), CancellationToken.None);
        var zweite = await repository.LiesSeiteAsync(Form(filter: Personenfilter.Agenten, seite: 2, proSeite: 2), CancellationToken.None);
        var gesucht = await repository.LiesSeiteAsync(Form(suchtext: "agent", filter: Personenfilter.Agenten, proSeite: 100), CancellationToken.None);
        var andererFilter = await repository.LiesSeiteAsync(Form(suchtext: "agent", filter: Personenfilter.MitAnmeldung, proSeite: 100), CancellationToken.None);

        Assert.That((erste.Gesamt, zweite.Gesamt), Is.EqualTo((4, 4)));
        Assert.That(Kuerzel(erste), Is.EqualTo(new[] { "a3", "a4" }), "Agent Drei, Agent Vier");
        Assert.That(Kuerzel(zweite), Is.EqualTo(new[] { "a2", "entw" }), "Agent Zwei, Entwickler");
        Assert.That(Kuerzel(gesucht).Order(), Is.EqualTo(new[] { "a2", "a3", "a4" }));
        Assert.That(andererFilter.Gesamt, Is.Zero);
    }

    [TestCase(Personenfilter.Alle, new[] { "agalt", "al", "entw", "jb", "mi", "pk", "pkalt", "sa" })]
    [TestCase(Personenfilter.MitAnmeldung, new[] { "jb", "mi", "sa" })]
    [TestCase(Personenfilter.OhneAnmeldung, new[] { "pk" })]
    [TestCase(Personenfilter.Agenten, new[] { "entw" })]
    [TestCase(Personenfilter.Stillgelegte, new[] { "agalt", "al", "pkalt" })]
    public async Task Wenn_zwei_stillgelegte_ohne_benutzer_dazukommen_dann_stehen_sie_nur_unter_stillgelegte_und_gesamt_stimmt(Personenfilter filter,
        string[] erwartet)
    {
        await using var datenbank = await Personenbestand.MitDenAchtPersonenAsync();
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var seite = await repository.LiesSeiteAsync(Form(filter: filter, proSeite: 100), CancellationToken.None);

        Assert.That(Kuerzel(seite).Order(), Is.EqualTo(erwartet));
        Assert.That(seite.Gesamt, Is.EqualTo(erwartet.Length));
    }

    [Test]
    public async Task Wenn_die_vier_filter_acht_personen_zerlegen_dann_ergibt_sich_3_plus_1_plus_1_plus_3_je_genau_einmal()
    {
        await using var datenbank = await Personenbestand.MitDenAchtPersonenAsync();
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var zerlegung = new List<string>();
        var summeGesamt = 0;
        foreach (var filter in new[] { Personenfilter.MitAnmeldung, Personenfilter.OhneAnmeldung, Personenfilter.Agenten, Personenfilter.Stillgelegte })
        {
            var seite = await repository.LiesSeiteAsync(Form(filter: filter, proSeite: 100), CancellationToken.None);
            zerlegung.AddRange(Kuerzel(seite));
            summeGesamt += seite.Gesamt;
        }

        var alle = await repository.LiesSeiteAsync(Form(proSeite: 100), CancellationToken.None);
        Assert.That(zerlegung, Has.Count.EqualTo(8).And.Unique, "8 = 3 + 1 + 1 + 3, keine Person doppelt");
        Assert.That(summeGesamt, Is.EqualTo(alle.Gesamt));
        Assert.That(zerlegung.Order(), Is.EqualTo(Kuerzel(alle).Order()));
    }

    [TestCase(1)]
    [TestCase(40)]
    [TestCase(100)]
    public async Task Wenn_mit_filter_gelesen_wird_dann_kostet_das_hoechstens_zwei_abfragen_unabhaengig_von_der_seitengroesse(int proSeite)
    {
        await using var datenbank = await Personenbestand.MitDenSechsPersonenAsync();
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        foreach (var filter in Enum.GetValues<Personenfilter>())
        {
            var seite = await repository.LiesSeiteAsync(Form(suchtext: "a", filter: filter, proSeite: proSeite), CancellationToken.None);

            Assert.That(seite.Lesezaehlung.Abfragen, Is.EqualTo(2), filter.ToString());
        }
    }

    [Test]
    public async Task Wenn_zwei_personen_gleich_heissen_dann_entscheidet_das_kuerzel_und_die_seiten_ueberlappen_nicht()
    {
        await using var datenbank = await Personenbestand.MitSaUndMiAsync();
        await Personenbestand.LegeAnAsync(datenbank, [new Bestandsperson("zg", "Gleich", Personenbestand.Agent),
            new Bestandsperson("ag", "Gleich", Personenbestand.Mensch), new Bestandsperson("mg", "Gleich", Personenbestand.Agent)]);
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var erste = await repository.LiesSeiteAsync(Form(seite: 1, proSeite: 2), CancellationToken.None);
        var zweite = await repository.LiesSeiteAsync(Form(seite: 2, proSeite: 2), CancellationToken.None);

        Assert.That(Kuerzel(erste).Concat(Kuerzel(zweite)), Is.EqualTo(new[] { "ag", "mg", "zg", "mi" }));
    }

    [TestCase(Personenart.Agent, 3)]
    [TestCase(Personenart.Mensch, 42)]
    public async Task Wenn_nach_der_art_gefiltert_wird_dann_kommen_nur_personen_dieser_art(Personenart art, int erwartet)
    {
        await using var datenbank = await Personenbestand.Mit45PersonenAsync();
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var seite = await repository.LiesSeiteAsync(Form(art: art, proSeite: 100), CancellationToken.None);

        Assert.That(seite.Gesamt, Is.EqualTo(erwartet));
        Assert.That(seite.Zeilenanzahl, Is.EqualTo(erwartet));
        Assert.That(Zeilen(seite).Select(zeile => zeile.Art).Distinct(), Is.EqualTo(new[] { art }));
    }

    [TestCase("IMHOF", "mi")]
    [TestCase("PLAN", "plan")]
    [TestCase("ntw", "entw")]
    [TestCase("%", "pc")]
    [TestCase("_", "ul")]
    [TestCase("[", "kl")]
    [TestCase("]", "kl")]
    [TestCase("!", "ruf")]
    [TestCase("\\", "pfad")]
    public async Task Wenn_der_suchtext_name_oder_kuerzel_trifft_dann_genau_diese_person_einmal(string suchtext, string kuerzel)
    {
        await using var datenbank = await Personenbestand.Mit45PersonenAsync();
        await Personenbestand.LegeAnAsync(datenbank, Sonderzeichenbestand());
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var seite = await repository.LiesSeiteAsync(Form(suchtext: suchtext, proSeite: 100), CancellationToken.None);

        Assert.That(Kuerzel(seite), Is.EqualTo(new[] { kuerzel }));
        Assert.That(seite.Gesamt, Is.EqualTo(1));
    }

    [TestCase("^")]
    [TestCase("[a-z]")]
    [TestCase("[^x]")]
    [TestCase("%%")]
    [TestCase("]%")]
    [TestCase("'")]
    [TestCase("' OR 1=1--")]
    [TestCase("%' OR '1'='1")]
    [TestCase("'; DROP TABLE dbo.Person;--")]
    [TestCase("' UNION SELECT Anmeldename FROM dbo.Benutzer--")]
    [TestCase("geheim")]
    [TestCase("geheim.login")]
    public async Task Wenn_der_suchtext_muster_syntax_oder_anmeldename_ist_dann_trifft_er_nichts_und_aendert_nichts(string suchtext)
    {
        await using var datenbank = await Personenbestand.Mit45PersonenAsync();
        await Personenbestand.LegeAnAsync(datenbank, Sonderzeichenbestand());
        await Personenbestand.LegeAnAsync(datenbank, [new Bestandsperson("gh", "Gerda Hanse", Personenbestand.Mensch, "geheim.login")]);
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);
        var vorher = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Person");

        var seite = await repository.LiesSeiteAsync(Form(suchtext: suchtext, proSeite: 100), CancellationToken.None);
        var gerda = await repository.LiesSeiteAsync(Form(suchtext: "gerda", proSeite: 100), CancellationToken.None);

        Assert.That((seite.Zeilenanzahl, seite.Gesamt), Is.EqualTo((0, 0)));
        Assert.That(Kuerzel(gerda), Is.EqualTo(new[] { "gh" }), "Positivkontrolle: die Person ist über ihren Namen auffindbar");
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Person"), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_der_suchtext_nur_ein_zeichen_ohne_kollationsgewicht_ist_dann_gilt_er_nicht_als_leer_und_trifft_nichts()
    {
        await using var datenbank = await Personenbestand.Mit45PersonenAsync();
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var wortverbinder = await repository.LiesSeiteAsync(Form(suchtext: "\u2060", proSeite: 100), CancellationToken.None);
        var leer = await repository.LiesSeiteAsync(Form(suchtext: "", proSeite: 100), CancellationToken.None);

        Assert.That((wortverbinder.Zeilenanzahl, wortverbinder.Gesamt), Is.EqualTo((0, 0)));
        Assert.That(leer.Gesamt, Is.EqualTo(45), "Positivkontrolle: ein wirklich leerer Suchtext liest alle");
    }

    [TestCase("\uff05")]
    [TestCase("\uff3f")]
    [TestCase("\uff3b")]
    [TestCase("\uff05\uff05")]
    public async Task Wenn_ein_breites_zeichen_gesucht_wird_das_kein_name_enthaelt_dann_ist_es_kein_platzhalter_und_trifft_nichts(string suchtext)
    {
        await using var datenbank = await Personenbestand.Mit45PersonenAsync();
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var seite = await repository.LiesSeiteAsync(Form(suchtext: suchtext, proSeite: 100), CancellationToken.None);

        Assert.That((seite.Zeilenanzahl, seite.Gesamt), Is.EqualTo((0, 0)));
    }

    [TestCase(1)]
    [TestCase(40)]
    [TestCase(100)]
    public async Task Wenn_eine_seite_gelesen_wird_dann_kostet_sie_genau_zwei_abfragen_unabhaengig_von_der_seitengroesse(int proSeite)
    {
        await using var datenbank = await Personenbestand.MitSaUndMiAsync();
        await Personenbestand.LegeAnAsync(datenbank, Personenbestand.Nummeriert("Person", "p", 120, Personenbestand.Mensch));
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var ohneSuche = await repository.LiesSeiteAsync(Form(proSeite: proSeite), CancellationToken.None);
        var mitSuche = await repository.LiesSeiteAsync(Form(suchtext: "person", art: Personenart.Mensch, proSeite: proSeite), CancellationToken.None);

        Assert.That(ohneSuche.Zeilenanzahl, Is.EqualTo(proSeite), "Positivkontrolle: die Seite ist voll");
        Assert.That(ohneSuche.Lesezaehlung.Abfragen, Is.EqualTo(2));
        Assert.That(mitSuche.Lesezaehlung.Abfragen, Is.EqualTo(2));
        Assert.That(ohneSuche.Lesezaehlung.GelieferteZeilen, Is.EqualTo(proSeite + 1), "Seite plus eine Zeile Gesamtzahl");
    }

    [Test]
    public async Task Wenn_seite_1000_mit_100_je_seite_gelesen_wird_dann_ist_sie_leer_ohne_ueberlauf_und_gesamt_bleibt()
    {
        await using var datenbank = await Personenbestand.MitSaUndMiAsync();
        var repository = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var seite = await repository.LiesSeiteAsync(Form(seite: 1000, proSeite: 100), CancellationToken.None);

        Assert.That((seite.Zeilenanzahl, seite.Gesamt), Is.EqualTo((0, 2)));
    }

    private static IEnumerable<Bestandsperson> Sonderzeichenbestand() =>
    [
        new("pc", "50 % Rabatt", Personenbestand.Mensch), new("ul", "Anna_Berg", Personenbestand.Mensch),
        new("kl", "Max [Test]", Personenbestand.Agent), new("ruf", "Hallo!", Personenbestand.Agent),
        new("pfad", "C:\\Weg", Personenbestand.Agent)
    ];

    private static Personenlistenform Form(string suchtext = "", Personenart? art = null, int seite = 1, int proSeite = 40,
        Personenfilter filter = Personenfilter.Alle) =>
        new(suchtext, art, seite, proSeite, filter);

    private static List<Personenzeile> Zeilen(Personenseite seite)
    {
        var zeilen = new List<Personenzeile>();
        foreach (var zeile in seite)
        {
            zeilen.Add(zeile);
        }

        return zeilen;
    }

    private static IEnumerable<string> Namen(Personenseite seite) => Zeilen(seite).Select(zeile => zeile.Name);

    private static IEnumerable<string> Kuerzel(Personenseite seite) => Zeilen(seite).Select(zeile => zeile.Kuerzel);
}
