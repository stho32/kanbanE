using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Spalten;

// Ein Board „Entwicklung“ (Mi: Administratorin) mit den drei Standardspalten, die vier Handlungen über einem gemeinsamen Zugang und ein aufzeichnender Verteiler.
internal sealed class Spaltenwelt : IAsyncDisposable
{
    private Spaltenwelt(Boardwelt welt, Board board)
    {
        Welt = welt;
        Board = board;
        Zugang = new Spaltenzugang(welt.Verbindung);
        Verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        Anlegen = new SpalteAnlegen(Zugang, welt.Uhr, Verteiler);
        Umbenennen = new SpalteUmbenennen(Zugang, welt.Uhr, Verteiler);
        Ordnen = new SpalteOrdnen(Zugang, welt.Uhr, Verteiler);
        Entfernen = new SpalteEntfernen(Zugang, welt.Uhr, Verteiler);
        Einstellen = new SpalteEinstellen(Zugang, welt.Uhr, Verteiler);
    }

    public Boardwelt Welt { get; }

    public Board Board { get; }

    public string Verbindung => Welt.Verbindung;

    public Spaltenzugang Zugang { get; }

    public AufzeichnenderVerteiler Verteiler { get; }

    public SpalteAnlegen Anlegen { get; }

    public SpalteUmbenennen Umbenennen { get; }

    public SpalteOrdnen Ordnen { get; }

    public SpalteEntfernen Entfernen { get; }

    public SpalteEinstellen Einstellen { get; }

    public static async Task<Spaltenwelt> MitBoardAsync()
    {
        var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        return new Spaltenwelt(welt, board);
    }

    // Die Id der aktiven Spalte dieses Namens (Namen sind unter den aktiven eindeutig).
    public async Task<int> IdAsync(string name) =>
        (int)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT Id
              FROM dbo.Spalte
             WHERE BoardId = {Board.Id}
               AND EntferntAm IS NULL
               AND Name = N'{name.Replace("'", "''", StringComparison.Ordinal)}';
            """))!;

    public async Task<Spaltenzugriff.Erlaubt> ErlaubtAsync(AngemeldeterBenutzer benutzer)
    {
        var zugriff = await Zugang.PruefeAsync(benutzer, "entwicklung", default);
        return (Spaltenzugriff.Erlaubt)zugriff;
    }

    public async Task<Spaltenergebnis> LegeAnAsync(string name, int? index = null, AngemeldeterBenutzer? benutzer = null)
    {
        var wer = benutzer ?? Welt.Mi;
        return await Anlegen.AusfuehrenAsync(wer, await ErlaubtAsync(wer), name, index, default);
    }

    public async Task<Spaltenergebnis> BenenneUmAsync(int spalte, string name, AngemeldeterBenutzer? benutzer = null)
    {
        var wer = benutzer ?? Welt.Mi;
        return await Umbenennen.AusfuehrenAsync(wer, await ErlaubtAsync(wer), spalte, name, default);
    }

    public async Task<Spaltenergebnis> OrdneAsync(int spalte, int index, AngemeldeterBenutzer? benutzer = null)
    {
        var wer = benutzer ?? Welt.Mi;
        return await Ordnen.AusfuehrenAsync(wer, await ErlaubtAsync(wer), spalte, index, default);
    }

    public async Task<Spaltenergebnis> EntferneAsync(int spalte, AngemeldeterBenutzer? benutzer = null)
    {
        var wer = benutzer ?? Welt.Mi;
        return await Entfernen.AusfuehrenAsync(wer, await ErlaubtAsync(wer), spalte, default);
    }

    // Der Körper des Wegs als Text, gelesen wie im Adapter (Form und Werte vor jeder Abfrage); ein ungültiger Körper ist ein Testfehler, nicht der Gegenstand.
    public static Spalteneinstellungsaenderung Aenderung(string json) =>
        ((Spalteneinstellungseingabe.Aenderung)Spalteneinstellungseingabe.Lies(System.Text.Json.JsonDocument.Parse(json).RootElement.Clone())).Wert;

    public async Task<Spaltenergebnis> StelleEinAsync(int spalte, string json, AngemeldeterBenutzer? benutzer = null)
    {
        var wer = benutzer ?? Welt.Mi;
        return await Einstellen.AusfuehrenAsync(wer, await ErlaubtAsync(wer), spalte, Aenderung(json), default);
    }

    // Die fünf Werte der Spaltenzeile als „wip|notiz|farbe|eigentuemer|trenner“ („-“ für keinen Wert).
    public async Task<string> EinstellungAsync(int spalte) =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(ISNULL(CONVERT(NVARCHAR(10), WipGrenze), N'-'), N'|', ISNULL(Notiz, N'-'), N'|', ISNULL(Farbe, N'-'), N'|', ISNULL(Eigentuemer, N'-'), N'|', Datumstrenner)
              FROM dbo.Spalte
             WHERE Id = {spalte};
            """))!;

    // „Zu erledigen|Prüfung|Erledigt“ in der Reihenfolge der Position der aktiven Spalten.
    public async Task<string> FolgeAsync() =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(Name, N'|') WITHIN GROUP (ORDER BY Position)
              FROM dbo.Spalte
             WHERE BoardId = {Board.Id}
               AND EntferntAm IS NULL;
            """))!;

    public async Task<string> PositionenAsync() =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CAST(Position AS NVARCHAR(10)), N',') WITHIN GROUP (ORDER BY Position)
              FROM dbo.Spalte
             WHERE BoardId = {Board.Id}
               AND EntferntAm IS NULL;
            """))!;

    // Eine Karte (Aufgabe samt Platz) in der Spalte mit dieser Id, ohne die Wege der Anwendung.
    public async Task PlatziereAsync(int spalte, long position, Guid aufgabe)
    {
        await Datenbank.FuehreAusAsync(Verbindung, $"""
            INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES ('{aufgabe}', N'Aufgabe', SYSDATETIMEOFFSET(), {Welt.Mi.Id}, SYSDATETIMEOFFSET(), {Welt.Mi.Id});

            INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
                 VALUES ({Board.Id}, {spalte}, {position}, '{aufgabe}');
            """);
    }

    public Task<int> ZeilenAsync(string tabelle) => Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM {tabelle};");

    // Die Zahl der Zeilen aller Tabellen, gezählt über sys.tables (nicht über eine Liste), für „nichts geschrieben“.
    public async Task<string> ZeilenallerTabellenAsync() =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, """
            SELECT STRING_AGG(CONCAT(t.name, ':', p.rows), N',') WITHIN GROUP (ORDER BY t.name)
              FROM sys.tables t
              JOIN sys.partitions p ON p.object_id = t.object_id
                                   AND p.index_id IN (0, 1);
            """))!;

    public async Task<string> SpaltenzeilenAsync() =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CONCAT(Id, ',', Name, ',', Position, ',', GeaendertAm, ',', GeaendertVonBenutzerId, ',', ISNULL(CONVERT(NVARCHAR(40), EntferntAm), N'-')), N';')
                   WITHIN GROUP (ORDER BY Id)
              FROM dbo.Spalte
             WHERE BoardId = {Board.Id};
            """))!;

    public ValueTask DisposeAsync() => Welt.DisposeAsync();
}
