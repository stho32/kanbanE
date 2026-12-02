using System.Text.Json;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards;

[TestFixture]
public sealed class BoardAnlegenTests
{
    private const string Titel = "Entwicklung";
    private static readonly DateTimeOffset Jetzt = new(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_mi_anlegt_dann_wird_das_gespeicherte_Ereignis_mit_Rechten_gemeldet()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await LegeBenutzerAnAsync(verbindung);
        var mi = await BenutzerAsync(verbindung, "mi");
        var jb = await BenutzerAsync(verbindung, "jb");
        var superadmin = await BenutzerAsync(verbindung, "superadmin", true);
        var verteiler = new AufzeichnenderVerteiler(verbindung);
        var anlegen = new BoardAnlegen(verbindung, new GestellteUhr(Jetzt), verteiler);

        var ergebnis = await anlegen.AusfuehrenAsync(mi, Titel);

        Assert.That(ergebnis, Is.TypeOf<Boardanlageergebnis.Angelegt>());
        var board = ((Boardanlageergebnis.Angelegt)ergebnis).Board;
        await PruefeTabellenAsync(verbindung, 1);
        var rechte = new RechteRepository(verbindung);
        Assert.That(await rechte.DarfAsync(mi, board.Id, Boardstufe.Administrator), Is.True);
        Assert.That(await rechte.DarfAsync(jb, board.Id, Boardstufe.Administrator), Is.False);
        Assert.That(await rechte.DarfAsync(jb, board.Id, Boardstufe.Eingeladen), Is.False);
        Assert.That(await rechte.DarfAsync(superadmin, board.Id, Boardstufe.Administrator), Is.True);
        var beleg = verteiler.Meldungen.Single();
        Assert.That(beleg.WarSichtbar, Is.True);
        Assert.That(beleg.Ereignis.Art, Is.EqualTo("board.angelegt"));
        Assert.That(beleg.Ereignis.BoardId, Is.EqualTo(board.Id));
        Assert.That(beleg.Ereignis.Zeitpunkt, Is.EqualTo(Jetzt));
        var detail = await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT(Art, '|', BenutzerId, '|', Nachgetragen, '|', IIF(Zeitpunkt = GeschriebenAm, 1, 0))
              FROM dbo.BoardEreignis;
            """);
        Assert.That(detail, Is.EqualTo($"board.angelegt|{mi.Id}|0|1"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT Zeitpunkt FROM dbo.BoardEreignis"), Is.EqualTo(Jetzt));
        var wert = await Datenbank.LiesWertAsync(verbindung, "SELECT NeuerWert FROM dbo.BoardEreignis");
        using var json = JsonDocument.Parse((string)wert!);
        Assert.That(json.RootElement.GetProperty("slug").GetString(), Is.EqualTo("entwicklung"));
        Assert.That(json.RootElement.GetProperty("titel").GetString(), Is.EqualTo(Titel));
        await PruefeBoardstrukturAsync(verbindung, mi.Id);
    }

    [Test]
    public async Task Wenn_20_Clients_denselben_Titel_anlegen_dann_entsteht_genau_ein_Board()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await LegeBenutzerAnAsync(verbindung);
        var mi = await BenutzerAsync(verbindung, "mi");
        var verteiler = new AufzeichnenderVerteiler(verbindung);
        var anlegen = new BoardAnlegen(verbindung, new GestellteUhr(Jetzt), verteiler);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var versuche = new Task<Boardanlageergebnis>[20];
        for (var index = 0; index < versuche.Length; index++)
        {
            versuche[index] = LegeNachStartAnAsync(start.Task, anlegen, mi);
        }

        start.SetResult();
        var ergebnisse = await Task.WhenAll(versuche);

        Assert.That(ergebnisse.OfType<Boardanlageergebnis.Angelegt>().Count(), Is.EqualTo(1));
        Assert.That(ergebnisse.OfType<Boardanlageergebnis.SlugVergeben>().Select(konflikt => konflikt.Slug),
            Is.EqualTo(Enumerable.Repeat("entwicklung", 19)));
        Assert.That(verteiler.Meldungen.Single().WarSichtbar, Is.True);
        await PruefeTabellenAsync(verbindung, 1);
    }

    [Test]
    public async Task Wenn_die_dritte_Spalte_scheitert_dann_rollt_alle_Persistenz_zurueck_und_ein_neuer_Versuch_gelingt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await LegeBenutzerAnAsync(verbindung);
        var mi = await BenutzerAsync(verbindung, "mi");
        var verteiler = new AufzeichnenderVerteiler(verbindung);
        var anlegen = new BoardAnlegen(verbindung, new GestellteUhr(Jetzt), verteiler);
        await Datenbank.FuehreAusAsync(verbindung, "ALTER TABLE dbo.Spalte ADD CONSTRAINT CK_Test_DritteSpalte CHECK (Position <> 3)");

        var fehlversuch = Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => anlegen.AusfuehrenAsync(mi, Titel));

        Assert.That(fehlversuch!.Number, Is.EqualTo(547));
        Assert.That(fehlversuch.Message, Does.Contain("CK_Test_DritteSpalte"));
        await PruefeTabellenAsync(verbindung, 0);
        Assert.That(verteiler.Meldungen, Is.Empty);

        await Datenbank.FuehreAusAsync(verbindung, "ALTER TABLE dbo.Spalte DROP CONSTRAINT CK_Test_DritteSpalte");
        Assert.That(await anlegen.AusfuehrenAsync(mi, Titel), Is.TypeOf<Boardanlageergebnis.Angelegt>());
        await PruefeTabellenAsync(verbindung, 1);
        Assert.That(verteiler.Meldungen.Single().WarSichtbar, Is.True);
    }

    [Test]
    public async Task Wenn_der_Board_Schluessel_kollidiert_dann_rollt_auch_der_schon_eingefuegte_eigene_Kreis_zurueck()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await LegeBenutzerAnAsync(verbindung);
        var mi = await BenutzerAsync(verbindung, "mi");
        var verteiler = new AufzeichnenderVerteiler(verbindung);
        var anlegen = new BoardAnlegen(verbindung, new GestellteUhr(Jetzt), verteiler);
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 VALUES ('global', 'TEAM', 0);
            INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                                   GeaendertAm, GeaendertVonBenutzerId, GeloeschtAm)
                 SELECT 'entwicklung', N'Anderer Titel', n.Id, SYSDATETIMEOFFSET(), b.Id,
                        SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET()
                   FROM dbo.Nummernkreis n
              CROSS JOIN dbo.Benutzer b
                  WHERE b.Anmeldename = N'mi';
            """);

        var konflikt = await anlegen.AusfuehrenAsync(mi, Titel);

        Assert.That(konflikt, Is.EqualTo(new Boardanlageergebnis.SlugVergeben("entwicklung")));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Board"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Nummernkreis WHERE Art = 'eigen'"), Is.Zero);
        Assert.That(verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_der_Slug_vergeben_ist_dann_ist_das_Ergebnis_unabhaengig_von_der_Serversprache_ein_Konflikt(
        [Values("us_english", "Deutsch")] string sprache)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = MitSprache(datenbank.Verbindungszeichenfolge, sprache);
        await LegeBenutzerAnAsync(verbindung);
        var mi = await BenutzerAsync(verbindung, "mi");
        var verteiler = new AufzeichnenderVerteiler(verbindung);
        var anlegen = new BoardAnlegen(verbindung, new GestellteUhr(Jetzt), verteiler);

        var erstes = await anlegen.AusfuehrenAsync(mi, Titel);
        var zweites = await anlegen.AusfuehrenAsync(mi, "entwicklung!");

        Assert.That(erstes, Is.TypeOf<Boardanlageergebnis.Angelegt>());
        Assert.That(zweites, Is.EqualTo(new Boardanlageergebnis.SlugVergeben("entwicklung")));
        await PruefeTabellenAsync(verbindung, 1);
        Assert.That(verteiler.Meldungen, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_geloeschtes_Board_den_Slug_haelt_dann_ist_das_Ergebnis_unabhaengig_von_der_Serversprache_ein_Konflikt(
        [Values("us_english", "Deutsch")] string sprache)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = MitSprache(datenbank.Verbindungszeichenfolge, sprache);
        await LegeBenutzerAnAsync(verbindung);
        var mi = await BenutzerAsync(verbindung, "mi");
        var verteiler = new AufzeichnenderVerteiler(verbindung);
        var anlegen = new BoardAnlegen(verbindung, new GestellteUhr(Jetzt), verteiler);
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 VALUES ('global', 'TEAM', 0);
            INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                                   GeaendertAm, GeaendertVonBenutzerId, GeloeschtAm)
                 SELECT 'entwicklung', N'Anderer Titel', n.Id, SYSDATETIMEOFFSET(), b.Id,
                        SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET()
                   FROM dbo.Nummernkreis n
              CROSS JOIN dbo.Benutzer b
                  WHERE b.Anmeldename = N'mi';
            """);

        var konflikt = await anlegen.AusfuehrenAsync(mi, Titel);

        Assert.That(konflikt, Is.EqualTo(new Boardanlageergebnis.SlugVergeben("entwicklung")));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Board"), Is.EqualTo(1));
        Assert.That(verteiler.Meldungen, Is.Empty);
    }

    private static string MitSprache(string verbindung, string sprache) =>
        new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(verbindung) { CurrentLanguage = sprache }.ConnectionString;

    private static async Task<Boardanlageergebnis> LegeNachStartAnAsync(Task start, BoardAnlegen anlegen, AngemeldeterBenutzer mi)
    {
        await start;
        return await anlegen.AusfuehrenAsync(mi, Titel);
    }

    private static async Task LegeBenutzerAnAsync(string verbindung)
    {
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
            VALUES (N'sa', N'Superadmin', 1, SYSDATETIMEOFFSET()),
                   (N'mi', N'Mi', 1, SYSDATETIMEOFFSET()),
                   (N'jb', N'Jb', 1, SYSDATETIMEOFFSET());

            INSERT INTO dbo.Benutzer
                   (
                       PersonId,
                       Anmeldename,
                       PasswortHash,
                       IstSuperadmin,
                       MussPasswortAendern,
                       AngelegtAm
                   )
            SELECT p.Id,
                   CASE
                       WHEN p.Kuerzel = N'sa'
                       THEN N'superadmin'
                       ELSE p.Kuerzel
                   END,
                   'test',
                   CASE
                       WHEN p.Kuerzel = N'sa'
                       THEN 1
                       ELSE 0
                   END,
                   0,
                   SYSDATETIMEOFFSET()
              FROM dbo.Person p;
            """);
    }

    private static async Task<AngemeldeterBenutzer> BenutzerAsync(string verbindung, string name, bool istSuperadmin = false)
    {
        var zeile = await Datenbank.LiesWertAsync(verbindung, $"""
            SELECT CONCAT(b.Id, '|', p.Kuerzel)
              FROM dbo.Benutzer b
              JOIN dbo.Person p ON p.Id = b.PersonId
             WHERE b.Anmeldename = '{name}';
            """);
        var teile = ((string)zeile!).Split('|');
        return new AngemeldeterBenutzer(int.Parse(teile[0]), name, teile[1], istSuperadmin, Sitzungswert.IdHashVon("sitzung"), false);
    }

    private static async Task PruefeTabellenAsync(string verbindung, int anzahl)
    {
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Board"), Is.EqualTo(anzahl));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Nummernkreis"), Is.EqualTo(anzahl));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Spalte"), Is.EqualTo(anzahl * 3));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BoardRecht"), Is.EqualTo(anzahl));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis"), Is.EqualTo(anzahl));
    }

    private static async Task PruefeBoardstrukturAsync(string verbindung, int benutzerId)
    {
        var kreis = await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT(b.Slug, '|', b.Titel, '|', n.Art, '|', n.Kennung, '|', n.Letzte, '|', b.AngelegtVonBenutzerId)
              FROM dbo.Board b
              JOIN dbo.Nummernkreis n ON n.Id = b.StandardNummernkreisId;
            """);
        Assert.That(kreis, Is.EqualTo($"entwicklung|Entwicklung|eigen|entwicklung|0|{benutzerId}"));
        var spalten = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(s.Position, ':', s.Name, ':', s.AngelegtVonBenutzerId), '|')
                   WITHIN GROUP (ORDER BY s.Position)
              FROM dbo.Spalte s
              JOIN dbo.Board b ON b.Id = s.BoardId
             WHERE s.AngelegtAm = b.AngelegtAm
               AND s.GeaendertAm = b.GeaendertAm
               AND s.AngelegtVonBenutzerId = s.GeaendertVonBenutzerId;
            """);
        Assert.That(spalten, Is.EqualTo($"1:Zu erledigen:{benutzerId}|2:In Arbeit:{benutzerId}|3:Erledigt:{benutzerId}"));
    }
}
