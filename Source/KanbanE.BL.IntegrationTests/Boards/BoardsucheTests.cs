using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Ansicht;

namespace KanbanE.BL.IntegrationTests.Boards;

[TestFixture]
public sealed class BoardsucheTests
{
    [Test]
    public async Task Wenn_21_Boards_passen_dann_traegt_nur_die_erste_Seite_eine_Fortsetzung_und_liefert_21_Zeilen()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var letzterTreffer = await welt.MiLegtAnAsync("Entwurf 21");
        for (var nummer = 20; nummer >= 1; nummer--)
        {
            await welt.MiLegtAnAsync($"Entwurf {nummer:D2}");
        }

        var lesen = new SichtbareBoardsLesen(welt.Verbindung);
        var erste = await SucheAsync(lesen, welt.Mi, "ent", "1", "20");
        var zweite = await SucheAsync(lesen, welt.Mi, "ent", "2", "20");

        Assert.That(erste.Auswahl.Boardanzahl, Is.EqualTo(20));
        Assert.That(erste.Auswahl.HatWeitere, Is.True);
        Assert.That(erste.GelieferteZeilen, Is.EqualTo(21));
        Assert.That(zweite.Auswahl.HatWeitere, Is.False);
        Assert.That(zweite.GelieferteZeilen, Is.EqualTo(1));
        Assert.That(Slugs(erste).Concat(Slugs(zweite)), Is.EqualTo(Enumerable.Range(1, 21).Select(nummer => $"entwurf-{nummer:D2}")));

        await welt.LoescheBoardAsync(letzterTreffer);
        var genau20 = await SucheAsync(lesen, welt.Mi, "ent", "1", "20");
        Assert.That(genau20.Auswahl.Boardanzahl, Is.EqualTo(20));
        Assert.That(genau20.GelieferteZeilen, Is.EqualTo(20));
        Assert.That(genau20.Auswahl.HatWeitere, Is.False);
    }

    [Test]
    public async Task Wenn_30_Boards_passen_dann_liefert_jeder_Aufruf_hoechstens_proSeite_plus_1_Zeilen()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        for (var nummer = 30; nummer >= 1; nummer--)
        {
            await welt.MiLegtAnAsync($"Entwurf {nummer:D2}");
        }

        var lesen = new SichtbareBoardsLesen(welt.Verbindung);
        foreach (var benutzer in new[] { welt.Mi, welt.Superadmin })
        {
            var seite1 = await SucheAsync(lesen, benutzer, "ent", "1", "20");
            var seite2 = await SucheAsync(lesen, benutzer, "ent", "2", "20");
            var einzeln = await SucheAsync(lesen, benutzer, "ent", "1", "1");
            var zehn = await SucheAsync(lesen, benutzer, "ent", "3", "10");
            Assert.That(seite1.GelieferteZeilen, Is.EqualTo(21), "Seite 1, proSeite 20");
            Assert.That(seite1.Auswahl.HatWeitere, Is.True, "Seite 1, proSeite 20");
            Assert.That(seite2.GelieferteZeilen, Is.EqualTo(10), "Seite 2, proSeite 20");
            Assert.That(seite2.Auswahl.HatWeitere, Is.False, "Seite 2, proSeite 20");
            Assert.That(einzeln.GelieferteZeilen, Is.EqualTo(2), "Seite 1, proSeite 1");
            Assert.That(einzeln.Auswahl.HatWeitere, Is.True, "Seite 1, proSeite 1");
            Assert.That(zehn.GelieferteZeilen, Is.EqualTo(10), "Seite 3, proSeite 10");
            Assert.That(zehn.Auswahl.HatWeitere, Is.False, "Seite 3, proSeite 10");
        }
    }

    [Test]
    public async Task Wenn_Titel_oder_Adresse_mit_dem_Suchtext_beginnen_dann_kommen_sie_vor_den_uebrigen_Treffern()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Aufgabe Entwicklung");
        await welt.MiLegtAnAsync("Entwicklung");
        await welt.MiLegtAnAsync("Alpha Kaese");
        await welt.MiLegtAnAsync("Käse");
        var lesen = new SichtbareBoardsLesen(welt.Verbindung);

        foreach (var benutzer in new[] { welt.Mi, welt.Superadmin })
        {
            var titelanfang = await SucheAsync(lesen, benutzer, "ent");
            var adressanfang = await SucheAsync(lesen, benutzer, "kae");
            Assert.That(Slugs(titelanfang), Is.EqualTo(new[] { "entwicklung", "aufgabe-entwicklung" }), "Titelanfang");
            Assert.That(Slugs(adressanfang), Is.EqualTo(new[] { "kaese", "alpha-kaese" }), "Adressanfang");
        }
    }

    [Test]
    public async Task Wenn_nur_der_Titel_mit_dem_Suchtext_beginnt_nicht_die_Adresse_dann_kommt_er_zuerst()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Alpha Käse");
        await welt.MiLegtAnAsync("Käse & Öl");
        var lesen = new SichtbareBoardsLesen(welt.Verbindung);

        foreach (var benutzer in new[] { welt.Mi, welt.Superadmin })
        {
            var ergebnis = await SucheAsync(lesen, benutzer, "käse");
            Assert.That(Slugs(ergebnis), Is.EqualTo(new[] { "kaese-oel", "alpha-kaese" }));
        }
    }

    [Test]
    public async Task Wenn_nach_Umlauten_und_Zeichen_gesucht_wird_dann_gelten_Kollation_und_woertliche_Teilwoerter()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var kaese = await welt.MiLegtAnAsync("Käse & Öl");
        var coeur = await welt.MiLegtAnAsync("Cœur");
        foreach (var titel in new[] { "Straße", "100% Ziel", "[neu] Plan", "Y_Z", "D'Artagnan 🚀", "a  b", "Entwicklung" })
        {
            await welt.MiLegtAnAsync(titel);
        }

        await welt.MerkeVonHandAsync(welt.Mi, kaese, Boardwelt.Zehn);
        var lesen = new SichtbareBoardsLesen(welt.Verbindung);
        var gitter = new (string Text, string[] Slugs)[]
        {
            ("kase", ["kaese-oel"]), ("KÄSE", ["kaese-oel"]), ("Ka\u0308se", ["kaese-oel"]), ("kaese", ["kaese-oel"]),
            ("strasse", ["strasse"]), ("ss", ["strasse"]), ("oe", [coeur.Slug, "kaese-oel"]), ("%", ["100-ziel"]),
            ("[", ["neu-plan"]), ("_", ["y-z"]), ("'", ["d-artagnan"]), ("🚀", ["d-artagnan"]),
            ("a  b", ["a-b"]), ("a b", []), (" ent ", ["entwicklung"]), (" \t ", ["kaese-oel"])
        };
        foreach (var (text, slugs) in gitter)
        {
            var ergebnis = await SucheAsync(lesen, welt.Mi, text);
            Assert.That(Slugs(ergebnis), Is.EqualTo(slugs), $"Suchtext: {text}");
        }
    }

    [Test]
    public async Task Wenn_alle_Stufen_und_geloeschte_Boards_vorkommen_dann_stimmen_Suchquelle_und_Nutzungssicht_ueberein()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var boards = new[] { "Probe A", "Probe B", "Probe C", "Probe Gelöscht", "Probe Verborgen" };
        var nummer = 0;
        foreach (var titel in boards)
        {
            var board = await welt.MiLegtAnAsync(titel);
            nummer++;
            if (nummer <= 4)
            {
                await welt.GewaehreAsync(board, welt.Jb, (byte)Math.Min(nummer, 3));
            }

            if (nummer == 4)
            {
                await welt.LoescheBoardAsync(board);
            }

            await welt.MerkeVonHandAsync(welt.Jb, board, Boardwelt.Zehn.AddMinutes(-nummer));
        }

        var lesen = new SichtbareBoardsLesen(welt.Verbindung);
        var genutzt = await SucheAsync(lesen, welt.Jb, " ");
        var gesucht = await SucheAsync(lesen, welt.Jb, "probe");
        var superadmin = await SucheAsync(lesen, welt.Superadmin, "probe");

        Assert.That(Slugs(genutzt), Is.EqualTo(new[] { "probe-a", "probe-b", "probe-c" }));
        Assert.That(Slugs(gesucht), Is.EqualTo(Slugs(genutzt)));
        Assert.That(Slugs(superadmin), Is.EqualTo(new[] { "probe-a", "probe-b", "probe-c", "probe-verborgen" }));
    }

    private static async Task<Boardauswahlergebnis.Gefunden> SucheAsync(SichtbareBoardsLesen lesen, AngemeldeterBenutzer benutzer,
        string suchtext, string seite = "1", string proSeite = "40") =>
        (Boardauswahlergebnis.Gefunden)await lesen.AusfuehrenAsync(benutzer, new(null, false), new(seite, false), new(proSeite, false), new(suchtext, false));

    private static IEnumerable<string> Slugs(Boardauswahlergebnis.Gefunden ergebnis)
    {
        foreach (var board in ergebnis.Auswahl)
        {
            yield return board.Slug;
        }
    }
}
