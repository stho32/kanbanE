using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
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
    }

    public Boardwelt Welt { get; }

    public string Verbindung => Welt.Verbindung;

    public KlassenRepository Repository { get; }

    public KlassenAuskunft Auskunft { get; }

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

    public async Task<Klassenliste> LiesAsync(int boardId) => await Auskunft.WirksamFuerBoardAsync(boardId);

    public async Task<Klasse[]> KlassenAsync(int boardId) => [.. await LiesAsync(boardId)];

    public ValueTask DisposeAsync() => Welt.DisposeAsync();
}
