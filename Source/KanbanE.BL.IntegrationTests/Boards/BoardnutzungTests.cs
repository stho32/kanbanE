using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Nutzung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards;

[TestFixture]
public sealed class BoardnutzungTests
{
    [Test]
    public async Task Wenn_mi_Entwicklung_um_10_00_und_Planung_um_10_05_oeffnet_dann_steht_Planung_vorn_und_nach_10_10_Entwicklung()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        var planung = await welt.MiLegtAnAsync("Planung");
        var merken = new BoardAlsBenutztMerken(welt.Verbindung, welt.Uhr);
        var lesen = new SichtbareBoardsLesen(welt.Verbindung);

        await merken.AusfuehrenAsync(welt.Mi, "entwicklung");
        welt.Uhr.Jetzt = Boardwelt.Zehn.AddMinutes(5);
        await merken.AusfuehrenAsync(welt.Mi, "planung");
        var nachPlanung = Slugs(await lesen.AusfuehrenAsync(welt.Mi, new("zuletzt", false), new(null, false), new(null, false), new(null, false)));
        welt.Uhr.Jetzt = Boardwelt.Zehn.AddMinutes(10);
        await merken.AusfuehrenAsync(welt.Mi, "entwicklung");
        var nachEntwicklung = Slugs(await lesen.AusfuehrenAsync(welt.Mi, new("zuletzt", false), new(null, false), new(null, false), new(null, false)));

        Assert.That(nachPlanung, Is.EqualTo(new[] { "planung", "entwicklung" }));
        Assert.That(nachEntwicklung, Is.EqualTo(new[] { "entwicklung", "planung" }));
        Assert.That(await welt.NutzungenAsync(welt.Mi, entwicklung), Is.EqualTo(1));
        Assert.That(await welt.NutzungenAsync(welt.Mi, planung), Is.EqualTo(1));
        Assert.That(await welt.ZuletztAmAsync(welt.Mi, entwicklung), Is.EqualTo(Boardwelt.Zehn.AddMinutes(10)));
    }

    [Test]
    public async Task Wenn_20_Anfragen_gleichzeitig_Entwicklung_fuer_mi_merken_dann_sind_alle_erfolgreich_und_es_bleibt_eine_Nutzung(
        [Range(1, 5)] int runde)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        var merken = new BoardAlsBenutztMerken(welt.Verbindung, welt.Uhr);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var versuche = new Task<Merkergebnis>[20];
        for (var index = 0; index < versuche.Length; index++)
        {
            versuche[index] = MerkeNachStartAsync(start.Task, merken, welt);
        }

        start.SetResult();
        var ergebnisse = await Task.WhenAll(versuche);

        Assert.That(ergebnisse, Is.All.EqualTo(new Merkergebnis.Gemerkt(entwicklung.Id)));
        Assert.That(await welt.NutzungenAsync(welt.Mi), Is.EqualTo(1));
        Assert.That(await welt.NutzungenAsync(welt.Mi, entwicklung), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_zweites_Merken_zwischen_Pruefung_und_Einfuegen_des_ersten_kommt_dann_wartet_es_und_es_bleibt_eine_Zeile()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            CREATE TRIGGER dbo.TR_Test_BoardNutzung_Haken
                ON dbo.BoardNutzung
               INSTEAD OF INSERT
            AS
            BEGIN
                WAITFOR DELAY '00:00:01';

                INSERT INTO dbo.BoardNutzung (BenutzerId, BoardId, ZuletztAm)
                     SELECT BenutzerId, BoardId, ZuletztAm
                       FROM inserted;
            END;
            """);
        var merken = new BoardAlsBenutztMerken(welt.Verbindung, welt.Uhr);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var erstes = MerkeNachStartAsync(start.Task, merken, welt);
        var zweites = MerkeNachStartAsync(start.Task, merken, welt);
        start.SetResult();
        var ergebnisse = await Task.WhenAll(erstes, zweites);

        Assert.That(ergebnisse, Is.All.EqualTo(new Merkergebnis.Gemerkt(entwicklung.Id)));
        Assert.That(await welt.NutzungenAsync(welt.Mi, entwicklung), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_mi_kein_Board_geoeffnet_hat_dann_ist_die_Auswahl_leer()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");

        var auswahl = await new SichtbareBoardsLesen(welt.Verbindung).AusfuehrenAsync(welt.Mi, new("zuletzt", false),
            new("1", false), new("1", false), new(null, false));

        Assert.That(Slugs(auswahl), Is.Empty);
        Assert.That(((Boardauswahlergebnis.Gefunden)auswahl).Auswahl.HatWeitere, Is.False);
    }

    [Test]
    public async Task Wenn_jb_eine_Nutzung_von_Entwicklung_ohne_Recht_hat_dann_ist_seine_Auswahl_leer_und_mit_Recht_nicht()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        await welt.MerkeVonHandAsync(welt.Jb, entwicklung, Boardwelt.Zehn);
        var lesen = new SichtbareBoardsLesen(welt.Verbindung);

        var ohneRecht = Slugs(await lesen.AusfuehrenAsync(welt.Jb, new("zuletzt", false), new("1", false), new("1", false), new(null, false)));
        await welt.GewaehreAsync(entwicklung, welt.Jb, (byte)Boardstufe.Eingeladen);
        var mitRecht = Slugs(await lesen.AusfuehrenAsync(welt.Jb, new("zuletzt", false), new("1", false), new("1", false), new(null, false)));

        Assert.That(ohneRecht, Is.Empty);
        Assert.That(mitRecht, Is.EqualTo(new[] { "entwicklung" }), "Positivkontrolle: dieselbe Zeile mit Recht erscheint");
    }

    [Test]
    public async Task Wenn_das_Recht_am_juengsten_Board_entzogen_wird_dann_tritt_das_naechstjuengere_sichtbare_an()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        var planung = await welt.MiLegtAnAsync("Planung");
        await welt.MerkeVonHandAsync(welt.Mi, entwicklung, Boardwelt.Zehn);
        await welt.MerkeVonHandAsync(welt.Mi, planung, Boardwelt.Zehn.AddMinutes(5));
        var lesen = new SichtbareBoardsLesen(welt.Verbindung);

        await welt.EntziehAsync(planung, welt.Mi);
        var nachEntzug = Slugs(await lesen.AusfuehrenAsync(welt.Mi, new("zuletzt", false), new("1", false), new("1", false), new(null, false)));
        await welt.LoescheBoardAsync(entwicklung);
        var nachLoeschen = Slugs(await lesen.AusfuehrenAsync(welt.Mi, new("zuletzt", false), new("1", false), new("1", false), new(null, false)));

        Assert.That(nachEntzug, Is.EqualTo(new[] { "entwicklung" }));
        Assert.That(nachLoeschen, Is.Empty);
    }

    [Test]
    public async Task Wenn_eine_Seite_der_Auswahl_gelesen_wird_dann_kommen_proSeite_Boards_und_Weiter_sagt_ob_es_mehr_gibt()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        var planung = await welt.MiLegtAnAsync("Planung");
        var betrieb = await welt.MiLegtAnAsync("Betrieb");
        await welt.MerkeVonHandAsync(welt.Mi, entwicklung, Boardwelt.Zehn);
        await welt.MerkeVonHandAsync(welt.Mi, planung, Boardwelt.Zehn.AddMinutes(5));
        await welt.MerkeVonHandAsync(welt.Mi, betrieb, Boardwelt.Zehn.AddMinutes(1));
        var lesen = new SichtbareBoardsLesen(welt.Verbindung);

        var erste = (Boardauswahlergebnis.Gefunden)await lesen.AusfuehrenAsync(welt.Mi, new("zuletzt", false), new("1", false), new("1", false), new(null, false));
        var zweite = (Boardauswahlergebnis.Gefunden)await lesen.AusfuehrenAsync(welt.Mi, new("zuletzt", false), new("2", false), new("2", false), new(null, false));
        var alle = (Boardauswahlergebnis.Gefunden)await lesen.AusfuehrenAsync(welt.Mi, new("zuletzt", false), new("1", false), new("3", false), new(null, false));

        Assert.That(Slugs(erste), Is.EqualTo(new[] { "planung" }));
        Assert.That(erste.Auswahl.HatWeitere, Is.True);
        Assert.That(Slugs(zweite), Is.EqualTo(new[] { "entwicklung" }));
        Assert.That(zweite.Auswahl.HatWeitere, Is.False);
        Assert.That(Slugs(alle), Is.EqualTo(new[] { "planung", "betrieb", "entwicklung" }));
        Assert.That(alle.Auswahl.HatWeitere, Is.False);
    }

    [Test]
    public async Task Wenn_jb_ohne_Recht_Entwicklung_merkt_dann_ist_es_nicht_gefunden_und_es_entsteht_keine_Zeile()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        var merken = new BoardAlsBenutztMerken(welt.Verbindung, welt.Uhr);

        var ohneRecht = await merken.AusfuehrenAsync(welt.Jb, "entwicklung");
        var fehlt = await merken.AusfuehrenAsync(welt.Jb, "gibtsnicht");
        var ungueltig = await merken.AusfuehrenAsync(welt.Jb, "Ungültig!");
        var vonMi = await merken.AusfuehrenAsync(welt.Mi, "entwicklung");
        var vomSuperadmin = await merken.AusfuehrenAsync(welt.Superadmin, "entwicklung");

        Assert.That(new[] { ohneRecht, fehlt, ungueltig }, Is.All.EqualTo(new Merkergebnis.BoardNichtSichtbar()));
        Assert.That(await welt.NutzungenAsync(welt.Jb), Is.Zero);
        Assert.That(vonMi, Is.EqualTo(new Merkergebnis.Gemerkt(entwicklung.Id)));
        Assert.That(await welt.NutzungenAsync(welt.Mi, entwicklung), Is.EqualTo(1));
        Assert.That(vomSuperadmin, Is.EqualTo(new Merkergebnis.Gemerkt(entwicklung.Id)));
        Assert.That(await welt.NutzungenAsync(welt.Superadmin, entwicklung), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_gemerkt_wird_dann_entsteht_kein_Ereignis_in_der_Historie()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        var vorher = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis");

        await new BoardAlsBenutztMerken(welt.Verbindung, welt.Uhr).AusfuehrenAsync(welt.Mi, "entwicklung");

        Assert.That(await welt.NutzungenAsync(welt.Mi), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis"), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_die_Auswahl_ungueltig_verlangt_wird_dann_ist_das_Ergebnis_ungueltig()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();

        var ergebnis = await new SichtbareBoardsLesen(welt.Verbindung).AusfuehrenAsync(welt.Mi, new("zuletzt", false),
            new("1", false), new("101", false), new(null, false));

        Assert.That(ergebnis, Is.EqualTo(new Boardauswahlergebnis.FalscheLeseform(Leseformgrund.ProSeite)));
    }

    private static async Task<Merkergebnis> MerkeNachStartAsync(Task start, BoardAlsBenutztMerken merken, Boardwelt welt)
    {
        await start;
        return await merken.AusfuehrenAsync(welt.Mi, "entwicklung");
    }

    private static List<string> Slugs(Boardauswahlergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Boardauswahlergebnis.Gefunden>());
        var slugs = new List<string>();
        foreach (var eintrag in ((Boardauswahlergebnis.Gefunden)ergebnis).Auswahl)
        {
            slugs.Add(eintrag.Slug);
        }

        return slugs;
    }
}
