using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen.Kuerzelwechsel;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Personen.Kuerzelwechsel;

// Testwelt der Angriffsmatrix I0199: sa, mi, jb als Benutzer, Agent pk „Prüfagent“, Agent entw (angelegt von mi),
// „Entwicklung“ gehört mi, „Personal“ (die geheime Seite) nur dem Superadmin.
internal sealed class Kuerzelwelt : IAsyncDisposable
{
    public const string Spalte = "Zu erledigen";

    private readonly Aufgabenlesewelt _aufgaben;

    private Kuerzelwelt(Aufgabenlesewelt aufgaben)
    {
        _aufgaben = aufgaben;
    }

    public string Verbindung => _aufgaben.Welt.Verbindung;

    public AngemeldeterBenutzer Superadmin => _aufgaben.Welt.Superadmin;

    public AngemeldeterBenutzer Mi => _aufgaben.Welt.Mi;

    public GestellteUhr Uhr => _aufgaben.Welt.Uhr;

    public Board Entwicklung => _aufgaben.Entwicklung;

    public Board Geheim => _aufgaben.Personal;

    public static async Task<Kuerzelwelt> MitPkUndEntwAsync()
    {
        var aufgaben = await Aufgabenlesewelt.AnlegenAsync();
        try
        {
            await Datenbank.FuehreAusAsync(aufgaben.Welt.Verbindung, $"""
                INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm, AngelegtVonBenutzerId)
                     VALUES (N'pk', N'Prüfagent', 2, SYSDATETIMEOFFSET(), {aufgaben.Welt.Superadmin.Id}),
                            (N'entw', N'Entwickler', 2, SYSDATETIMEOFFSET(), {aufgaben.Welt.Mi.Id});
                """);
            return new Kuerzelwelt(aufgaben);
        }
        catch
        {
            await aufgaben.DisposeAsync();
            throw;
        }
    }

    // Rechenbeispiel R00052 K2 auf „Entwicklung“: 2 Zuständigkeiten, Erwähnungen in 2 Aufgaben und 1 Info-Bereich.
    public async Task GegebenDasRechenbeispielAsync()
    {
        await LegeAufgabeAnAsync(Entwicklung, "Login reparieren", "pk");
        var suche = await LegeAufgabeAnAsync(Entwicklung, "Suche verbessern", "pk");
        await _aufgaben.GibBeschreibungAsync(suche, "Frage an @PK, danach @pk.", 2);
        await LegeAufgabeAnAsync(Entwicklung, "Review @pk");
        await LegeAufgabeAnAsync(Entwicklung, "Rückfrage @pkx");
        await LegeAufgabeAnAsync(Entwicklung, "pk ohne Zeichen");
        await GibInfoAsync(Entwicklung, "Urlaub: @pk bis Freitag");
    }

    public Task<Guid> LegeAufgabeAnAsync(Board board, string titel, params string[] zustaendige) =>
        _aufgaben.LegeAnAsync(board, titel, Spalte, zustaendige);

    public async Task GibInfoAsync(Board board, string text)
    {
        await using var sql = new SqlConnection(Verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.BoardInfo (BoardId, Text, Version, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES (@BoardId, @Text, 1, SYSDATETIMEOFFSET(), @BenutzerId);
            """;
        befehl.Parameters.AddWithValue("@BoardId", board.Id);
        befehl.Parameters.AddWithValue("@Text", text);
        befehl.Parameters.AddWithValue("@BenutzerId", Superadmin.Id);
        await befehl.ExecuteNonQueryAsync();
    }

    public Task<T> InTransaktionAsync<T>(Func<SqlTransaktion, Task<T>> aktion) =>
        new SqlZugriff().MitVerbindungAsync(Verbindung, sql => sql.InTransaktionAsync(aktion, default));

    public async Task<int> PersonIdAsync(string kuerzel) =>
        (int)(await Datenbank.LiesWertAsync(Verbindung, $"SELECT Id FROM dbo.Person WHERE Kuerzel = N'{kuerzel}';"))!;

    // Stand aller Tabellen, die ein Wechsel nicht berühren darf, und der Tabellen, die er berührt — als vergleichbarer Text.
    public async Task<string> StandAsync(string tabelle) =>
        (string?)await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(COUNT(*), '|', ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0))
              FROM dbo.{tabelle};
            """) ?? "";

    public async Task GegebenVieleAufgabenMitBeschreibungAsync(int anzahl, string beschreibung)
    {
        await using var sql = new SqlConnection(Verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = """
            DECLARE @Neu TABLE (Id UNIQUEIDENTIFIER NOT NULL);

            INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
            OUTPUT inserted.Id INTO @Neu
                 SELECT NEWID(), CONCAT(N'Massenaufgabe ', value), SYSDATETIMEOFFSET(), @BenutzerId, SYSDATETIMEOFFSET(), @BenutzerId
                   FROM GENERATE_SERIES(1, @Anzahl);

            INSERT INTO dbo.AufgabeBeschreibung (AufgabeId, Text)
                 SELECT Id, @Text
                   FROM @Neu;
            """;
        befehl.Parameters.AddWithValue("@BenutzerId", Mi.Id);
        befehl.Parameters.AddWithValue("@Anzahl", anzahl);
        befehl.Parameters.AddWithValue("@Text", beschreibung);
        await befehl.ExecuteNonQueryAsync();
    }

    // Abfragen und gelieferte Zeilen allein der Zählung (Angriffsmatrix I0199 Z5).
    public async Task<(Kuerzelfolgen Folgen, long Abfragen, long Zeilen)> ZaehleGemessenAsync(string kuerzel)
    {
        await using var sql = new SqlVerbindung(Verbindung);
        await sql.OeffnenAsync(default);
        return await sql.InTransaktionAsync(async tx =>
        {
            var repository = new KuerzelwechselRepository();
            var ziel = await repository.SperreZielAsync(tx, kuerzel, default);
            sql.ZaehleGelieferteZeilen();
            var folgen = await repository.ZaehleFolgenAsync(tx, ziel!, default);
            return (folgen, sql.GelieferteAbfragen(), sql.GelieferteZeilen());
        }, default);
    }

    public ValueTask DisposeAsync() => _aufgaben.DisposeAsync();
}
