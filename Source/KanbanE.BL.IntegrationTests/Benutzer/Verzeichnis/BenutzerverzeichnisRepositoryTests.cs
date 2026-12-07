using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.IntegrationTests.Benutzer.Verzeichnis;

[TestFixture]
public class BenutzerverzeichnisRepositoryTests
{
    [Test]
    public async Task Wenn_in_Liste_und_Suche_Akzente_fehlen_dann_finden_beide_Mueller_und_der_Kuerzelrang_bleibt()
    {
        await using var datenbank = await Verzeichnisbestand.MitSuperadminAsync();
        await Verzeichnisbestand.LegeAnAsync(datenbank,
            [new("jm", "Jana Müller", "jmueller"), new("am", "Ada Jm", "ada")]);
        var repository = new BenutzerverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        foreach (var suchtext in new[] { "muller", "MULLER", "mül" })
        {
            var liste = await repository.LiesSeiteAsync(suchtext, 0, 40, CancellationToken.None);
            var suche = await repository.SucheAsync(suchtext, 21, CancellationToken.None);

            Assert.That(Zeilen.Von(liste).Select(zeile => zeile.Kuerzel), Is.EqualTo(new[] { "jm" }), suchtext);
            Assert.That(Zeilen.Von(suche).Select(zeile => zeile.Kuerzel), Is.EqualTo(new[] { "jm" }), suchtext);
        }

        var kuerzel = await repository.SucheAsync("jm", 21, CancellationToken.None);
        Assert.That(Zeilen.Von(kuerzel).Select(zeile => zeile.Kuerzel), Is.EqualTo(new[] { "jm", "am" }));
    }

    [Test]
    public async Task Wenn_45_benutzer_zu_40_je_seite_gelesen_werden_dann_teilen_sich_die_seiten_nach_name_und_gesamt_ist_ueberall_45()
    {
        await using var datenbank = await Verzeichnisbestand.MitSuperadminAsync();
        await Verzeichnisbestand.LegeAnAsync(datenbank, [new Bestandsbenutzer("jb", "Jonas Bauer", "jb", MussPasswortAendern: true)]);
        await Verzeichnisbestand.LegeAnAsync(datenbank, Verzeichnisbestand.Nummeriert("Nutzer", "n", 43));
        var repository = new BenutzerverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var seite1 = await repository.LiesSeiteAsync("", 0, 40, CancellationToken.None);
        var seite2 = await repository.LiesSeiteAsync("", 40, 40, CancellationToken.None);
        var seite3 = await repository.LiesSeiteAsync("", 80, 40, CancellationToken.None);

        var namen1 = Zeilen.Von(seite1).Select(zeile => zeile.Name).ToList();
        Assert.That(namen1, Is.EqualTo(new[] { "Jonas Bauer" }.Concat(Enumerable.Range(1, 39).Select(nummer => $"Nutzer {nummer:00}"))));
        Assert.That(Zeilen.Von(seite2).Select(zeile => zeile.Name), Is.EqualTo(new[] { "Nutzer 40", "Nutzer 41", "Nutzer 42", "Nutzer 43", "Superadmin" }));
        Assert.That(seite3.Zeilenanzahl, Is.EqualTo(0));
        Assert.That((seite1.Gesamt, seite2.Gesamt, seite3.Gesamt), Is.EqualTo((45, 45, 45)));
        var jb = Zeilen.Von(seite1).Single(zeile => zeile.Kuerzel == "jb");
        Assert.That(jb, Is.EqualTo(new Verzeichniszeile("jb", "Jonas Bauer", "jb", true, Verzeichnisbestand.AngelegtAm, jb.BenutzerId, null, false)));
        Assert.That(jb.BenutzerId, Is.GreaterThan(0), "die Id dient nur dem Nachlesen verwaister Boards, nie der Antwort");
        Assert.That(Zeilen.Von(seite2).Single(zeile => zeile.Kuerzel == "sa").MussPasswortAendern, Is.False);
    }

    [Test]
    public async Task Wenn_zwei_benutzer_gleich_heissen_dann_entscheidet_das_kuerzel_und_die_seiten_ueberlappen_nicht()
    {
        await using var datenbank = await Verzeichnisbestand.MitSuperadminAsync();
        await Verzeichnisbestand.LegeAnAsync(datenbank, [new Bestandsbenutzer("zb", "Gleich", "zb"), new Bestandsbenutzer("ab", "Gleich", "ab"),
            new Bestandsbenutzer("mb", "Gleich", "mb")]);
        var repository = new BenutzerverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var erste = await repository.LiesSeiteAsync("", 0, 2, CancellationToken.None);
        var zweite = await repository.LiesSeiteAsync("", 2, 2, CancellationToken.None);

        Assert.That(Zeilen.Von(erste).Select(zeile => zeile.Kuerzel).Concat(Zeilen.Von(zweite).Select(zeile => zeile.Kuerzel)), Is.EqualTo(new[] { "ab", "mb", "zb", "sa" }));
    }

    [TestCase("BAUER", "jb")]
    [TestCase("JB", "jb")]
    [TestCase("%", "pc")]
    [TestCase("_", "ul")]
    [TestCase("[", "kl")]
    [TestCase("geheim.LOGIN", "gh")]
    public async Task Wenn_der_suchtext_name_kuerzel_oder_anmeldename_trifft_dann_genau_dieser_benutzer_einmal(string suchtext, string kuerzel)
    {
        await using var datenbank = await Verzeichnisbestand.MitSuperadminAsync();
        await Verzeichnisbestand.LegeAnAsync(datenbank, Sonderzeichenbestand());
        var repository = new BenutzerverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var seite = await repository.LiesSeiteAsync(suchtext, 0, 100, CancellationToken.None);

        Assert.That(Zeilen.Von(seite).Select(zeile => zeile.Kuerzel), Is.EqualTo(new[] { kuerzel }));
        Assert.That(seite.Gesamt, Is.EqualTo(1));
    }

    [TestCase(1)]
    [TestCase(40)]
    [TestCase(100)]
    public async Task Wenn_eine_seite_gelesen_wird_dann_kostet_sie_genau_zwei_abfragen_unabhaengig_von_der_seitengroesse(int proSeite)
    {
        await using var datenbank = await Verzeichnisbestand.MitSuperadminAsync();
        await Verzeichnisbestand.LegeAnAsync(datenbank, Verzeichnisbestand.Nummeriert("Nutzer", "n", 120));
        var repository = new BenutzerverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var ohneSuche = await repository.LiesSeiteAsync("", 0, proSeite, CancellationToken.None);
        var mitSuche = await repository.LiesSeiteAsync("nutzer", 0, proSeite, CancellationToken.None);

        Assert.That(ohneSuche.Zeilenanzahl, Is.EqualTo(proSeite), "Positivkontrolle: die Seite ist voll");
        Assert.That(ohneSuche.Lesemass.Abfragen, Is.EqualTo(2));
        Assert.That(mitSuche.Lesemass.Abfragen, Is.EqualTo(2));
        Assert.That(ohneSuche.Lesemass.GelieferteZeilen, Is.EqualTo(proSeite + 1), "Seite plus eine Zeile Gesamtzahl");
    }

    [Test]
    public async Task Wenn_die_seite_weit_hinter_dem_ende_liegt_dann_ist_sie_leer_ohne_ueberlauf()
    {
        await using var datenbank = await Verzeichnisbestand.MitSuperadminAsync();
        var repository = new BenutzerverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var seite = await repository.LiesSeiteAsync("", (long)(int.MaxValue - 1) * 100, 100, CancellationToken.None);

        Assert.That((seite.Zeilenanzahl, seite.Gesamt), Is.EqualTo((0, 1)));
    }

    [Test]
    public async Task Wenn_nach_j_gesucht_wird_dann_kuerzel_praefix_oder_name_enthaelt_nach_name_und_nur_kuerzel_und_name()
    {
        await using var datenbank = await Verzeichnisbestand.MitSuperadminAsync();
        await Verzeichnisbestand.LegeAnAsync(datenbank, Suchbestand());
        var repository = new BenutzerverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var j = await repository.SucheAsync("j", 21, CancellationToken.None);
        var jbGross = await repository.SucheAsync("JB", 21, CancellationToken.None);
        var ma = await repository.SucheAsync("ma", 21, CancellationToken.None);
        var maGross = await repository.SucheAsync("MA", 21, CancellationToken.None);

        Assert.That(Zeilen.Von(j).Select(zeile => zeile.Kuerzel), Is.EqualTo(new[] { "jb", "jk", "ma" }));
        Assert.That(Zeilen.Von(j).First(), Is.EqualTo(new Suchzeile("jb", "Jonas Bauer")));
        Assert.That(Zeilen.Von(jbGross).Select(zeile => zeile.Kuerzel), Is.EqualTo(new[] { "jb" }));
        Assert.That(Zeilen.Von(ma).Select(zeile => zeile.Kuerzel), Is.EqualTo(new[] { "ma", "am" }));
        Assert.That(Zeilen.Von(maGross).Select(zeile => zeile.Kuerzel), Is.EqualTo(new[] { "ma", "am" }));
    }

    [Test]
    public async Task Wenn_der_suchtext_nur_im_anmeldenamen_oder_mitten_im_kuerzel_steht_dann_trifft_er_nicht()
    {
        await using var datenbank = await Verzeichnisbestand.MitSuperadminAsync();
        await Verzeichnisbestand.LegeAnAsync(datenbank, [new Bestandsbenutzer("gh", "Gerda Hanse", "geheim.login"),
            new Bestandsbenutzer("x1", "Zora Zett", "ab"), new Bestandsbenutzer("ab", "Yara Yps", "y2"),
            new Bestandsbenutzer("cb", "Uwe Ulm", "u1"), new Bestandsbenutzer("bx", "Vera Volk", "v1")]);
        await Verzeichnisbestand.LegeAnAsync(datenbank, Enumerable.Range(1, 21).Select(nummer => new Bestandsbenutzer($"w{nummer}", $"Wenzel {nummer:00}", $"zq{nummer}")));
        await Verzeichnisbestand.LegeAgentenAnAsync(datenbank, "jag", "Agent Jona");
        var repository = new BenutzerverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        Assert.That((await repository.SucheAsync("geheim", 21, CancellationToken.None)).Zeilenanzahl, Is.EqualTo(0));
        Assert.That((await repository.SucheAsync("geheim.login", 21, CancellationToken.None)).Zeilenanzahl, Is.EqualTo(0));
        Assert.That((await repository.SucheAsync(".login", 21, CancellationToken.None)).Zeilenanzahl, Is.EqualTo(0));
        Assert.That((await repository.SucheAsync("GEHEIM", 21, CancellationToken.None)).Zeilenanzahl, Is.EqualTo(0));
        Assert.That(Zeilen.Von(await repository.SucheAsync("ab", 21, CancellationToken.None)).Select(zeile => zeile.Kuerzel), Is.EqualTo(new[] { "ab" }));
        Assert.That(Zeilen.Von(await repository.SucheAsync("b", 21, CancellationToken.None)).Select(zeile => zeile.Kuerzel), Is.EqualTo(new[] { "bx" }));
        Assert.That((await repository.SucheAsync("zq", 21, CancellationToken.None)).Zeilenanzahl, Is.EqualTo(0));
        Assert.That((await repository.SucheAsync("jag", 21, CancellationToken.None)).Zeilenanzahl, Is.EqualTo(0), "eine Person ohne Benutzer ist kein Treffer");
        Assert.That(Zeilen.Von(await repository.SucheAsync("Gerda", 21, CancellationToken.None)).Select(zeile => zeile.Kuerzel), Is.EqualTo(new[] { "gh" }), "Positivkontrolle");
    }

    [TestCase("%", "pc")]
    [TestCase("_", "ul")]
    [TestCase("[", "kl")]
    [TestCase("!", "hx")]
    [TestCase("\\", "cw")]
    [TestCase("]", "kl")]
    public async Task Wenn_ein_like_zeichen_gesucht_wird_dann_trifft_es_woertlich(string suchtext, string kuerzel)
    {
        await using var datenbank = await Verzeichnisbestand.MitSuperadminAsync();
        await Verzeichnisbestand.LegeAnAsync(datenbank, Sonderzeichenbestand());
        var repository = new BenutzerverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var treffer = await repository.SucheAsync(suchtext, 21, CancellationToken.None);

        Assert.That(Zeilen.Von(treffer).Select(zeile => zeile.Kuerzel), Is.EqualTo(new[] { kuerzel }));
    }

    [TestCase("^")]
    [TestCase("\u2060")]
    [TestCase("\u200b")]
    [TestCase("\u00ad")]
    public async Task Wenn_der_suchtext_nur_aus_einem_unsichtbaren_zeichen_besteht_dann_ist_er_nicht_leer_und_trifft_nichts(string suchtext)
    {
        await using var datenbank = await Verzeichnisbestand.MitSuperadminAsync();
        await Verzeichnisbestand.LegeAnAsync(datenbank, Verzeichnisbestand.Nummeriert("Nutzer", "n", 30));
        var repository = new BenutzerverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var liste = await repository.LiesSeiteAsync(suchtext, 0, 100, CancellationToken.None);

        Assert.That(liste.Gesamt, Is.EqualTo(0), "nur der leere Suchtext listet alle");
        Assert.That((await repository.LiesSeiteAsync("", 0, 100, CancellationToken.None)).Gesamt, Is.EqualTo(31), "Positivkontrolle: leer listet alle");
    }

    [TestCase("[a-z]")]
    [TestCase("[^x]")]
    [TestCase("'")]
    [TestCase("\"")]
    [TestCase("';--")]
    [TestCase("' OR 1=1--")]
    [TestCase("%' OR '1'='1")]
    [TestCase("]%")]
    [TestCase("%%")]
    [TestCase("\uff05")]
    [TestCase("\uff3f")]
    [TestCase("\uff3b")]
    [TestCase("\uff05\uff05")]
    public async Task Wenn_ein_muster_oder_einschleusversuch_gesucht_wird_dann_trifft_nichts(string suchtext)
    {
        await using var datenbank = await Verzeichnisbestand.MitSuperadminAsync();
        await Verzeichnisbestand.LegeAnAsync(datenbank, Verzeichnisbestand.Nummeriert("Nutzer", "n", 30));
        var repository = new BenutzerverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var treffer = await repository.SucheAsync(suchtext, 21, CancellationToken.None);
        var liste = await repository.LiesSeiteAsync(suchtext, 0, 100, CancellationToken.None);

        Assert.That(treffer.Zeilenanzahl, Is.EqualTo(0));
        Assert.That(liste.Gesamt, Is.EqualTo(0));
        Assert.That((await repository.SucheAsync("Nutzer", 21, CancellationToken.None)).Zeilenanzahl, Is.EqualTo(21), "Positivkontrolle");
    }

    [TestCase(1, 1)]
    [TestCase(10, 10)]
    [TestCase(300, 21)]
    public async Task Wenn_viele_benutzer_passen_dann_liefert_die_suche_mit_einer_abfrage_hoechstens_21_zeilen(int passende, int gelieferte)
    {
        await using var datenbank = await Verzeichnisbestand.MitSuperadminAsync();
        await Verzeichnisbestand.LegeAnAsync(datenbank, Verzeichnisbestand.Nummeriert("Suchtest", "s", passende));
        var repository = new BenutzerverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var treffer = await repository.SucheAsync("Suchtest", 21, CancellationToken.None);

        Assert.That(treffer.Zeilenanzahl, Is.EqualTo(gelieferte));
        Assert.That(treffer.Lesemass, Is.EqualTo(new Lesemass(1, gelieferte)));
    }

    [Test]
    public async Task Wenn_mit_64_platzhaltern_gegen_300_benutzer_gesucht_wird_dann_hoechstens_21_zeilen_und_kein_treffer()
    {
        await using var datenbank = await Verzeichnisbestand.MitSuperadminAsync();
        await Verzeichnisbestand.LegeAnAsync(datenbank, Verzeichnisbestand.Nummeriert("Nutzer", "n", 300));
        var repository = new BenutzerverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        foreach (var zeichen in new[] { '%', '_', '[' })
        {
            var treffer = await repository.SucheAsync(new string(zeichen, 64), 21, CancellationToken.None);
            Assert.That(treffer.Lesemass.GelieferteZeilen, Is.LessThanOrEqualTo(21));
            Assert.That(treffer.Zeilenanzahl, Is.EqualTo(0));
        }
    }

    private static Bestandsbenutzer[] Suchbestand() =>
    [
        new("jb", "Jonas Bauer", "jb"), new("jk", "Julia Kern", "jk"), new("ma", "Maja Roth", "ma"), new("am", "Amara Hoff", "am")
    ];

    private static Bestandsbenutzer[] Sonderzeichenbestand() =>
    [
        new("jb", "Jonas Bauer", "jb"), new("pc", "50 % Rabatt", "pc"), new("ul", "Anna_Berg", "ul"), new("kl", "Max [Test]", "kl"),
        new("hx", "Hallo!", "hx"), new("cw", "C:\\Weg", "cw"), new("gh", "Gerda Hanse", "geheim.login")
    ];

    private static class Zeilen
    {
        public static List<Verzeichniszeile> Von(Benutzerverzeichnisseite seite)
        {
            var zeilen = new List<Verzeichniszeile>();
            foreach (var zeile in seite)
            {
                zeilen.Add(zeile);
            }

            return zeilen;
        }

        public static List<Suchzeile> Von(Benutzersuchzeilen suche)
        {
            var zeilen = new List<Suchzeile>();
            foreach (var zeile in suche)
            {
                zeilen.Add(zeile);
            }

            return zeilen;
        }
    }
}
