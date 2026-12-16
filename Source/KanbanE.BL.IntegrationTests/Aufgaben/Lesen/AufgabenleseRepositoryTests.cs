using KanbanE.BL.Nummernkreise;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Lesen;

[TestFixture]
public sealed class AufgabenleseRepositoryTests
{
    [Test]
    public async Task Wenn_der_Kopf_von_entwicklung_1_gelesen_wird_dann_kommen_Kreis_Nummer_Titel_und_die_Zustaendigen_mit_Namen()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var id = await welt.LegeAnAsync(welt.Entwicklung, "Login reparieren", "In Arbeit", "mi", "jb");
        var kennung = new Aufgabenkennung(id);

        var (kopf, zustaendige, abfragen) = await LiesAsync(welt, kennung);

        Assert.That(kopf, Is.EqualTo(new Aufgabenkopf(kennung, new Aufgabennummer(Nummernkreisart.Eigen, "entwicklung", 1), "Login reparieren", "", 1)));
        Assert.That(Namen(zustaendige), Is.EqualTo(new[] { "jb|Jonas Bauer", "mi|Mira Imhof" }));
        Assert.That(abfragen, Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_die_Aufgabe_keine_Zustaendigen_und_keine_Nummer_hat_dann_bleiben_Liste_und_Nummer_leer()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var id = await welt.LegeOhnePlatzAnAsync("Ohne Nummer");

        var (kopf, zustaendige, _) = await LiesAsync(welt, new Aufgabenkennung(id));

        Assert.That(kopf, Is.EqualTo(new Aufgabenkopf(new Aufgabenkennung(id), null, "Ohne Nummer", "", 1)));
        Assert.That(zustaendige.Zustaendigenanzahl, Is.Zero);
    }

    [Test]
    public async Task Wenn_die_Kennung_unbekannt_ist_dann_gibt_es_keinen_Kopf()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        await welt.LegeAnAsync(welt.Entwicklung, "Login reparieren", "In Arbeit", "mi");

        var (kopf, zustaendige, _) = await LiesAsync(welt, new Aufgabenkennung(Guid.NewGuid()));

        Assert.That(kopf, Is.Null);
        Assert.That(zustaendige.Zustaendigenanzahl, Is.Zero);
    }

    [TestCase(1)]
    [TestCase(10)]
    [TestCase(30)]
    public async Task Wenn_die_Aufgabe_viele_Zustaendige_hat_dann_kostet_das_Lesen_trotzdem_zwei_Abfragen(int anzahl)
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var id = await welt.LegeAnAsync(welt.Entwicklung, "Login reparieren", "In Arbeit");
        await welt.GibZustaendigeAsync(id, anzahl);

        var (_, zustaendige, abfragen) = await LiesAsync(welt, new Aufgabenkennung(id));

        Assert.That(zustaendige.Zustaendigenanzahl, Is.EqualTo(anzahl));
        Assert.That(abfragen, Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_die_Aufgabe_auf_Entwicklung_und_Personal_liegt_dann_sieht_jeder_nur_seine_Boards_in_einer_Abfrage()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var id = await welt.LegeAnAsync(welt.Entwicklung, "Rechnung prüfen", "In Arbeit");
        await welt.LegeAuchAufAsync(welt.Personal, "Zu erledigen", id);
        var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Welt, "Archiv");
        await welt.LegeAuchAufAsync(archiv, "Zu erledigen", id);
        await welt.Welt.LoescheBoardAsync(archiv);

        var mi = await SichtbareAsync(welt, welt.Welt.Mi, id);
        var superadmin = await SichtbareAsync(welt, welt.Welt.Superadmin, id);
        var jbOhneRecht = await SichtbareAsync(welt, welt.Welt.Jb, id);
        await welt.Welt.GewaehreAsync(welt.Entwicklung, welt.Welt.Jb, 1);
        var jbEingeladen = await SichtbareAsync(welt, welt.Welt.Jb, id);

        Assert.That(mi.Boards, Is.EqualTo(new[] { "entwicklung|Entwicklung|In Arbeit" }));
        Assert.That(mi.SpalteId, Is.EqualTo(Boards.Boardwelt.Spalte(welt.Entwicklung, "In Arbeit").Id));
        Assert.That(superadmin.Boards, Is.EqualTo(new[] { "entwicklung|Entwicklung|In Arbeit", "personal|Personal|Zu erledigen" }));
        Assert.That(jbOhneRecht.Boards, Is.Empty);
        Assert.That(jbEingeladen.Boards, Is.EqualTo(new[] { "entwicklung|Entwicklung|In Arbeit" }));
        Assert.That(new[] { mi.Abfragen, superadmin.Abfragen, jbEingeladen.Abfragen }, Is.All.EqualTo(1), "wer Boards der Aufgabe sieht, braucht eine Abfrage");
        Assert.That(jbOhneRecht.Abfragen, Is.EqualTo(2), "wer keines sieht, fragt zusätzlich, ob die Aufgabe seine ohne Board ist (ADR-0123 Nachtrag)");
    }

    [Test]
    public async Task Wenn_die_Aufgabe_eine_Beschreibung_und_Stand_3_hat_dann_liest_der_Kopf_beide_unveraendert_ohne_weitere_Abfrage()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var id = await welt.LegeAnAsync(welt.Entwicklung, "Login reparieren", "In Arbeit");
        await welt.GibBeschreibungAsync(id, "## Plan\n😀\r\n<b>x</b>", 3);

        var (kopf, _, abfragen) = await LiesAsync(welt, new Aufgabenkennung(id));

        Assert.That(kopf!.Beschreibung, Is.EqualTo("## Plan\n😀\r\n<b>x</b>"));
        Assert.That(kopf.Version, Is.EqualTo(3));
        Assert.That(abfragen, Is.EqualTo(2));
    }

    private static async Task<(Aufgabenkopf? Kopf, Zustaendigenliste Zustaendige, long Abfragen)> LiesAsync(Aufgabenlesewelt welt, Aufgabenkennung kennung)
    {
        var repository = new AufgabenleseRepository();
        return await new SqlZugriff().MitVerbindungAsync(welt.Welt.Verbindung, async sql =>
        {
            sql.ZaehleGelieferteZeilen();
            var kopf = await repository.LiesKopfAsync(sql, welt.Welt.Mi, kennung, DateTimeOffset.UtcNow, default);
            var zustaendige = await repository.LiesZustaendigeAsync(sql, kennung, default);
            return (kopf, zustaendige, sql.GelieferteAbfragen());
        });
    }

    private static async Task<(string[] Boards, int SpalteId, long Abfragen)> SichtbareAsync(Aufgabenlesewelt welt, KanbanE.BL.Benutzer.AngemeldeterBenutzer benutzer,
        Guid aufgabe)
    {
        return await new SqlZugriff().MitVerbindungAsync(welt.Welt.Verbindung, async sql =>
        {
            sql.ZaehleGelieferteZeilen();
            var plaetze = await new PlatzRepository().LiesSichtbareDerAufgabeAsync(sql, benutzer, aufgabe, default);
            var boards = new List<string>();
            var spalteId = 0;
            foreach (var platz in plaetze)
            {
                boards.Add($"{platz.Slug}|{platz.Boardtitel}|{platz.Spaltenname}");
                spalteId = platz.SpalteId;
            }

            return (boards.ToArray(), spalteId, sql.GelieferteAbfragen());
        });
    }

    private static string[] Namen(Zustaendigenliste zustaendige)
    {
        var namen = new List<string>();
        foreach (var zustaendiger in zustaendige)
        {
            namen.Add($"{zustaendiger.Kuerzel}|{zustaendiger.Name}");
        }

        return namen.ToArray();
    }
}
