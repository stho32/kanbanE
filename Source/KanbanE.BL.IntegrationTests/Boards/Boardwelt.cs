using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Boards;

internal sealed class Boardwelt : IAsyncDisposable
{
    public static readonly DateTimeOffset Zehn = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    private readonly Testdatenbank _datenbank;

    private Boardwelt(Testdatenbank datenbank, AngemeldeterBenutzer mi, AngemeldeterBenutzer jb, AngemeldeterBenutzer superadmin)
    {
        _datenbank = datenbank;
        Mi = mi;
        Jb = jb;
        Superadmin = superadmin;
    }

    public string Verbindung => _datenbank.Verbindungszeichenfolge;

    public AngemeldeterBenutzer Mi { get; }

    public AngemeldeterBenutzer Jb { get; }

    public AngemeldeterBenutzer Superadmin { get; }

    public GestellteUhr Uhr { get; } = new(Zehn);

    public static async Task<Boardwelt> MitMiJbUndSuperadminAsync()
    {
        var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'sa', N'Superadmin', 1, SYSDATETIMEOFFSET()),
                        (N'mi', N'Mi', 1, SYSDATETIMEOFFSET()),
                        (N'jb', N'Jb', 1, SYSDATETIMEOFFSET());

            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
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
        var mi = await BenutzerAsync(verbindung, "mi", false);
        var jb = await BenutzerAsync(verbindung, "jb", false);
        var superadmin = await BenutzerAsync(verbindung, "superadmin", true);
        return new Boardwelt(datenbank, mi, jb, superadmin);
    }

    public async Task<Board> MiLegtAnAsync(string titel)
    {
        var anlegen = new BoardAnlegen(Verbindung, Uhr, new LeererEreignisverteiler());
        var ergebnis = await anlegen.AusfuehrenAsync(Mi, titel);
        return ((Boardanlageergebnis.Angelegt)ergebnis).Board;
    }

    public static Boardspalte Spalte(Board board, string name)
    {
        foreach (var spalte in board.Spalten)
        {
            if (spalte.Name == name)
            {
                return spalte;
            }
        }

        throw new InvalidOperationException($"Das Board hat keine Spalte {name}.");
    }

    public async Task PlatziereAsync(Board board, string spalte, long position, Guid aufgabe)
    {
        await using var verbindung = new SqlConnection(Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT @AufgabeId, N'Aufgabe', SYSDATETIMEOFFSET(), @BenutzerId, SYSDATETIMEOFFSET(), @BenutzerId
                  WHERE NOT EXISTS
                        (
                            SELECT 1
                              FROM dbo.Aufgabe a
                             WHERE a.Id = @AufgabeId
                        );

            INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
                 VALUES (@BoardId, @SpalteId, @Position, @AufgabeId);
            """;
        befehl.Parameters.AddWithValue("@BenutzerId", Mi.Id);
        befehl.Parameters.AddWithValue("@BoardId", board.Id);
        befehl.Parameters.AddWithValue("@SpalteId", Spalte(board, spalte).Id);
        befehl.Parameters.AddWithValue("@Position", position);
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        await befehl.ExecuteNonQueryAsync();
    }

    public async Task<IReadOnlyList<Guid>> PlatziereVieleAsync(Board board, string spalte, int anzahl, long ab = 0)
    {
        var aufgaben = Enumerable.Range(0, anzahl).Select(_ => Guid.NewGuid()).ToArray();
        using var tabelle = new System.Data.DataTable();
        tabelle.Columns.Add("BoardId", typeof(int));
        tabelle.Columns.Add("SpalteId", typeof(int));
        tabelle.Columns.Add("Position", typeof(long));
        tabelle.Columns.Add("AufgabeId", typeof(Guid));
        var spalteId = Spalte(board, spalte).Id;
        for (var index = 0; index < anzahl; index++)
        {
            tabelle.Rows.Add(board.Id, spalteId, (ab + index + 1) * 1024L, aufgaben[index]);
        }

        await using var verbindung = new SqlConnection(Verbindung);
        await verbindung.OpenAsync();
        await LegeAufgabenAnAsync(verbindung, aufgaben);
        using var kopie = new SqlBulkCopy(verbindung) { DestinationTableName = "dbo.Platz" };
        await kopie.WriteToServerAsync(tabelle);
        return aufgaben;
    }

    private async Task LegeAufgabenAnAsync(SqlConnection verbindung, IReadOnlyList<Guid> aufgaben)
    {
        using var tabelle = new System.Data.DataTable();
        tabelle.Columns.Add("Id", typeof(Guid));
        tabelle.Columns.Add("Titel", typeof(string));
        tabelle.Columns.Add("AngelegtAm", typeof(DateTimeOffset));
        tabelle.Columns.Add("AngelegtVonBenutzerId", typeof(int));
        tabelle.Columns.Add("GeaendertAm", typeof(DateTimeOffset));
        tabelle.Columns.Add("GeaendertVonBenutzerId", typeof(int));
        foreach (var aufgabe in aufgaben)
        {
            tabelle.Rows.Add(aufgabe, "Aufgabe", Zehn, Mi.Id, Zehn, Mi.Id);
        }

        using var kopie = new SqlBulkCopy(verbindung) { DestinationTableName = "dbo.Aufgabe" };
        foreach (System.Data.DataColumn spalte in tabelle.Columns)
        {
            kopie.ColumnMappings.Add(spalte.ColumnName, spalte.ColumnName);
        }

        await kopie.WriteToServerAsync(tabelle);
    }

    public async Task EntferneAsync(Guid aufgabe)
    {
        await Datenbank.FuehreAusAsync(Verbindung, $"DELETE FROM dbo.Platz WHERE AufgabeId = '{aufgabe}';");
    }

    public async Task EntferneSpalteAsync(Board board, string spalte)
    {
        await Datenbank.FuehreAusAsync(Verbindung, $"UPDATE dbo.Spalte SET EntferntAm = SYSDATETIMEOFFSET() WHERE Id = {Spalte(board, spalte).Id};");
    }

    public async Task GewaehreAsync(Board board, AngemeldeterBenutzer benutzer, byte stufe)
    {
        await Datenbank.FuehreAusAsync(Verbindung, $"INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit) VALUES ({board.Id}, {benutzer.Id}, {stufe}, SYSDATETIMEOFFSET());");
    }

    public async Task EntziehAsync(Board board, AngemeldeterBenutzer benutzer)
    {
        await Datenbank.FuehreAusAsync(Verbindung, $"DELETE FROM dbo.BoardRecht WHERE BoardId = {board.Id} AND BenutzerId = {benutzer.Id};");
    }

    public async Task LoescheBoardAsync(Board board)
    {
        await Datenbank.FuehreAusAsync(Verbindung, $"UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = {board.Id};");
    }

    public async Task MerkeVonHandAsync(AngemeldeterBenutzer benutzer, Board board, DateTimeOffset zeitpunkt)
    {
        await using var verbindung = new SqlConnection(Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.BoardNutzung (BenutzerId, BoardId, ZuletztAm)
                 VALUES (@BenutzerId, @BoardId, @ZuletztAm);
            """;
        befehl.Parameters.AddWithValue("@BenutzerId", benutzer.Id);
        befehl.Parameters.AddWithValue("@BoardId", board.Id);
        befehl.Parameters.AddWithValue("@ZuletztAm", zeitpunkt);
        await befehl.ExecuteNonQueryAsync();
    }

    public Task<int> NutzungenAsync(AngemeldeterBenutzer benutzer) =>
        Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM dbo.BoardNutzung WHERE BenutzerId = {benutzer.Id};");

    public Task<int> NutzungenAsync(AngemeldeterBenutzer benutzer, Board board) =>
        Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM dbo.BoardNutzung WHERE BenutzerId = {benutzer.Id} AND BoardId = {board.Id};");

    public async Task<DateTimeOffset> ZuletztAmAsync(AngemeldeterBenutzer benutzer, Board board) =>
        (DateTimeOffset)(await Datenbank.LiesWertAsync(Verbindung,
            $"SELECT ZuletztAm FROM dbo.BoardNutzung WHERE BenutzerId = {benutzer.Id} AND BoardId = {board.Id};"))!;

    public ValueTask DisposeAsync() => _datenbank.DisposeAsync();

    private static async Task<AngemeldeterBenutzer> BenutzerAsync(string verbindung, string name, bool istSuperadmin)
    {
        var zeile = await Datenbank.LiesWertAsync(verbindung, $"""
            SELECT CONCAT(b.Id, '|', p.Kuerzel, '|', p.Id)
              FROM dbo.Benutzer b
              JOIN dbo.Person p ON p.Id = b.PersonId
             WHERE b.Anmeldename = '{name}';
            """);
        var teile = ((string)zeile!).Split('|');
        return new AngemeldeterBenutzer(int.Parse(teile[0]), name, teile[1], istSuperadmin, Sitzungswert.IdHashVon("sitzung"), false, int.Parse(teile[2]), Zugangsart.Sitzung);
    }
}
