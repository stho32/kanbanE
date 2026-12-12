using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using KanbanE.BL.Klassenvorgabe.Boardklassen;
using static KanbanE.BL.IntegrationTests.Klassenvorgabe.KlassenRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Klassenvorgabe.Boardklassen;

// Die Welt der Klassen eines Boards (R00123): mi, jb und der Superadmin, eine Vorgabe der Instanz und Boards, deren Zustand die Tests ohne die Wege der Anwendung herstellen,
// damit Leser und Schreiber einander nicht voraussetzen.
internal sealed class Klassenwelt : IAsyncDisposable
{
    internal static readonly Klasse Risiko = new("risiko", "Risiko", "orange");

    private Klassenwelt(Boardwelt welt)
    {
        Welt = welt;
        Repository = new KlassenRepository(welt.Verbindung);
        Auskunft = new KlassenAuskunft(Repository);
        Zugang = new Boardklassenzugang(welt.Verbindung);
        Verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        Quelle = new KlassenquelleSetzen(Zugang, welt.Uhr, Verteiler);
    }

    public Boardwelt Welt { get; }

    public string Verbindung => Welt.Verbindung;

    public KlassenRepository Repository { get; }

    public KlassenAuskunft Auskunft { get; }

    public Boardklassenzugang Zugang { get; }

    public AufzeichnenderVerteiler Verteiler { get; }

    public KlassenquelleSetzen Quelle { get; }

    public AngemeldeterBenutzer Mi => Welt.Mi;

    public static async Task<Klassenwelt> MitVorgabeAsync(params Klasse[] vorgabe)
    {
        var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var klassenwelt = new Klassenwelt(welt);
        foreach (var klasse in vorgabe)
        {
            var ausgang = await klassenwelt.Repository.AnlegenAsync(klasse, welt.Superadmin.Id, Boardwelt.Zehn);
            Assert.That(ausgang, Is.EqualTo(Klassenausgang.Erfolg), $"Vorgabe {klasse.Schluessel} angelegt");
        }

        return klassenwelt;
    }

    public static Task<Klassenwelt> MitBugUndFeatureAsync() => MitVorgabeAsync(Bug, Feature);

    public Task<Board> BoardAsync(string titel) => Welt.MiLegtAnAsync(titel);

    // Stellt den Zustand „eigene Liste“ (mit den Zeilen, auch keinen) oder „keine“ ohne die Wege der Anwendung her.
    public async Task WaehleDirektAsync(int boardId, Klassenquelle quelle, params Klasse[] zeilen)
    {
        var wort = Klassenquellen.Wort(quelle);
        await Datenbank.FuehreAusAsync(Verbindung, $"""
            INSERT INTO dbo.BoardKlassenwahl (BoardId, Quelle, GesetztAm, GesetztVonBenutzerId)
                 VALUES ({boardId}, '{wort}', SYSDATETIMEOFFSET(), {Mi.Id});

            """);
        var position = 1;
        foreach (var klasse in zeilen)
        {
            await LegeZeileDirektAnAsync(boardId, klasse, position++);
        }
    }

    public async Task LegeZeileDirektAnAsync(int boardId, Klasse klasse, int position)
    {
        await Datenbank.FuehreAusAsync(Verbindung, $"""
            IF NOT EXISTS (SELECT 1 FROM dbo.Klasse WHERE Schluessel = N'{klasse.Schluessel}')
                INSERT INTO dbo.Klasse (Schluessel) VALUES (N'{klasse.Schluessel}');

            INSERT INTO dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT {boardId}, k.Id, N'{klasse.Bezeichnung}', '{klasse.Farbe}', {position}, SYSDATETIMEOFFSET(), {Mi.Id}, SYSDATETIMEOFFSET(), {Mi.Id}
                   FROM dbo.Klasse k
                  WHERE k.Schluessel = N'{klasse.Schluessel}';
            """);
    }

    public async Task<Einstellungszugriff.Erlaubt> ErlaubtAsync(string slug, AngemeldeterBenutzer? benutzer = null)
    {
        var zugriff = await Zugang.PruefeAsync(benutzer ?? Mi, slug, default);
        return (Einstellungszugriff.Erlaubt)zugriff;
    }

    public async Task<Boardklassenergebnis> SetzeQuelleAsync(string slug, string? quelle, AngemeldeterBenutzer? benutzer = null)
    {
        var wer = benutzer ?? Mi;
        return await Quelle.AusfuehrenAsync(wer, await ErlaubtAsync(slug, wer), quelle, default);
    }

    // Die Zeilen von Wahl und Klassen eines Boards als ein Text, auch für „byte-gleich“ (Audit eingeschlossen).
    public async Task<string> ZustandAsync(int boardId) =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(
                   ISNULL((SELECT CONCAT(Quelle, ',', GesetztAm, ',', GesetztVonBenutzerId) FROM dbo.BoardKlassenwahl WHERE BoardId = {boardId}), N'ohne Wahl'), N' | ',
                   ISNULL((SELECT STRING_AGG(CONCAT(KlasseId, ':', Bezeichnung, ':', Farbe, ':', Position, ':', AngelegtAm, ':', GeaendertAm, ':', GeaendertVonBenutzerId) COLLATE DATABASE_DEFAULT, ';')
                                  WITHIN GROUP (ORDER BY Position)
                             FROM dbo.BoardKlasse WHERE BoardId = {boardId}), N'keine Zeilen'));
            """))!;

    // Die Zahl der Zeilen aller Tabellen, gezählt über sys.tables (nicht über eine Liste), für „nichts geschrieben“.
    public async Task<string> ZeilenallerTabellenAsync() =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, """
            SELECT STRING_AGG(CONCAT(t.name, ':', p.rows), ',') WITHIN GROUP (ORDER BY t.name)
              FROM sys.tables t
              JOIN sys.partitions p ON p.object_id = t.object_id
                                   AND p.index_id IN (0, 1);
            """))!;

    public Task<int> ZeilenAsync(string tabelle) => Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM {tabelle};");

    public async Task<Klassenliste> LiesAsync(int boardId) => await Auskunft.WirksamFuerBoardAsync(boardId);

    public async Task<Klasse[]> KlassenAsync(int boardId) => [.. await LiesAsync(boardId)];

    public ValueTask DisposeAsync() => Welt.DisposeAsync();
}
