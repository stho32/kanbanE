using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Boards.Rechte;

internal sealed class Rechtewelt : IAsyncDisposable
{
    public const string MarkeAnmeldename = "marke-login-87";
    public static readonly DateTimeOffset Zehn = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    private static readonly (string Kuerzel, string Name, string Anmeldename)[] Leute =
    [
        ("sa", "Superadmin", "superadmin"),
        ("mi", "Mira Imhof", "mira"),
        ("ab", "Anna Berg", "anna"),
        ("tk", "Tom Kraus", "tom"),
        ("jb", "Jonas Bauer", MarkeAnmeldename),
        ("jk", "Julia Kern", "julia"),
        ("fr", "Frank Rau", "frank"),
        ("xa", "Xaver Alt", "xaver")
    ];

    private readonly Testdatenbank _datenbank;
    private readonly Dictionary<string, AngemeldeterBenutzer> _benutzerNachKuerzel;

    private Rechtewelt(Testdatenbank datenbank, Dictionary<string, AngemeldeterBenutzer> benutzerNachKuerzel)
    {
        _datenbank = datenbank;
        _benutzerNachKuerzel = benutzerNachKuerzel;
    }

    public string Verbindung => _datenbank.Verbindungszeichenfolge;

    public GestellteUhr Uhr { get; } = new(Zehn);

    public AngemeldeterBenutzer Sa => _benutzerNachKuerzel["sa"];
    public AngemeldeterBenutzer Mi => _benutzerNachKuerzel["mi"];
    public AngemeldeterBenutzer Ab => _benutzerNachKuerzel["ab"];
    public AngemeldeterBenutzer Tk => _benutzerNachKuerzel["tk"];
    public AngemeldeterBenutzer Jb => _benutzerNachKuerzel["jb"];
    public AngemeldeterBenutzer Jk => _benutzerNachKuerzel["jk"];
    public AngemeldeterBenutzer Fr => _benutzerNachKuerzel["fr"];
    public AngemeldeterBenutzer Xa => _benutzerNachKuerzel["xa"];

    public static async Task<Rechtewelt> AnlegenAsync()
    {
        var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var benutzer = new Dictionary<string, AngemeldeterBenutzer>();
        foreach (var (kuerzel, name, anmeldename) in Leute)
        {
            benutzer.Add(kuerzel, await LegeBenutzerAnAsync(verbindung, kuerzel, name, anmeldename, kuerzel == "sa"));
        }

        return new Rechtewelt(datenbank, benutzer);
    }

    public Task<AngemeldeterBenutzer> LegeBenutzerAnAsync(string kuerzel, string name) =>
        LegeBenutzerAnAsync(Verbindung, kuerzel, name, "anmeldung-" + kuerzel, false);

    public async Task<Board> LegeBoardAnAsync(AngemeldeterBenutzer anleger, string titel)
    {
        var anlegen = new BoardAnlegen(Verbindung, Uhr, new LeererEreignisverteiler());
        var ergebnis = await anlegen.AusfuehrenAsync(anleger, titel);
        return ((Boardanlageergebnis.Angelegt)ergebnis).Board;
    }

    public async Task GibAsync(Board board, AngemeldeterBenutzer benutzer, Boardstufe stufe)
    {
        await using var verbindung = new SqlConnection(Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit)
                 VALUES (@BoardId, @BenutzerId, @Stufe, @StufeSeit);
            """;
        befehl.Parameters.AddWithValue("@BoardId", board.Id);
        befehl.Parameters.AddWithValue("@BenutzerId", benutzer.Id);
        befehl.Parameters.AddWithValue("@Stufe", (byte)stufe);
        befehl.Parameters.AddWithValue("@StufeSeit", Zehn);
        await befehl.ExecuteNonQueryAsync();
    }

    public async Task GibVielenAsync(Board board, int anzahl)
    {
        await Datenbank.FuehreAusAsync(Verbindung, $"""
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 SELECT CONCAT('v', nummer.Zahl), CONCAT(N'Viele ', FORMAT(nummer.Zahl, '0000')), 1, SYSDATETIMEOFFSET()
                   FROM (SELECT TOP ({anzahl}) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS Zahl
                           FROM sys.all_objects) nummer;

            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 SELECT p.Id, CONCAT(N'viele-', p.Kuerzel), 'test', 0, 0, SYSDATETIMEOFFSET()
                   FROM dbo.Person p
                  WHERE p.Name LIKE N'Viele %'
                    AND NOT EXISTS (SELECT 1 FROM dbo.Benutzer b WHERE b.PersonId = p.Id);

            INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit)
                 SELECT {board.Id}, b.Id, 1, SYSDATETIMEOFFSET()
                   FROM dbo.Benutzer b
                   JOIN dbo.Person p ON p.Id = b.PersonId
                  WHERE p.Name LIKE N'Viele %';
            """);
    }

    public Task StufeDirektAsync(Board board, AngemeldeterBenutzer benutzer, Boardstufe stufe) =>
        Datenbank.FuehreAusAsync(Verbindung,
            $"UPDATE dbo.BoardRecht SET Stufe = {(byte)stufe} WHERE BoardId = {board.Id} AND BenutzerId = {benutzer.Id};");

    public async Task<string> RechteAsync(Board board)
    {
        var zeilen = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CONCAT(p.Kuerzel, '=', r.Stufe), ',') WITHIN GROUP (ORDER BY p.Kuerzel)
              FROM dbo.BoardRecht r
              JOIN dbo.Benutzer b ON b.Id = r.BenutzerId
              JOIN dbo.Person p ON p.Id = b.PersonId
             WHERE r.BoardId = {board.Id};
            """);
        if (zeilen is string text)
        {
            return text;
        }

        return "";
    }

    public Task<int> AdministratorenAsync(Board board) =>
        Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM dbo.BoardRecht WHERE BoardId = {board.Id} AND Stufe = 3;");

    public async Task<DateTimeOffset?> SeitAsync(Board board, AngemeldeterBenutzer benutzer)
    {
        var wert = await Datenbank.LiesWertAsync(Verbindung,
            $"SELECT StufeSeit FROM dbo.BoardRecht WHERE BoardId = {board.Id} AND BenutzerId = {benutzer.Id};");
        if (wert is DateTimeOffset seit)
        {
            return seit;
        }

        return null;
    }

    // „Zustand unverändert“ der Angriffsmatrix: alle Rechtezeilen aller Boards samt Seit und die Zahl der Boardereignisse.
    public async Task<string> ZustandAsync()
    {
        var zeilen = await Datenbank.LiesWertAsync(Verbindung, """
            SELECT CONCAT(
                       (SELECT STRING_AGG(CONCAT(r.BoardId, ':', r.BenutzerId, ':', r.Stufe, ':', FORMAT(r.StufeSeit, 'O')), ';')
                               WITHIN GROUP (ORDER BY r.BoardId, r.BenutzerId)
                          FROM dbo.BoardRecht r),
                       '|',
                       (SELECT COUNT(*) FROM dbo.BoardEreignis));
            """);
        return (string)zeilen!;
    }

    public async Task<IReadOnlyList<Rechtereignis>> RechtereignisseAsync(Board board)
    {
        await using var verbindung = new SqlConnection(Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT Art, AlterWert, NeuerWert, BenutzerId, PersonId, Nachgetragen, Zeitpunkt
              FROM dbo.BoardEreignis
             WHERE BoardId = @BoardId
               AND Art LIKE 'recht.%'
             ORDER BY Nr;
            """;
        befehl.Parameters.AddWithValue("@BoardId", board.Id);
        await using var leser = await befehl.ExecuteReaderAsync();
        var ereignisse = new List<Rechtereignis>();
        while (await leser.ReadAsync())
        {
            ereignisse.Add(new Rechtereignis(leser.GetString(0), TextOderNull(leser, 1), TextOderNull(leser, 2), leser.GetInt32(3),
                IdOderNull(leser, 4), leser.GetBoolean(5), leser.GetDateTimeOffset(6)));
        }

        return ereignisse;
    }

    public ValueTask DisposeAsync() => _datenbank.DisposeAsync();

    private static string? TextOderNull(SqlDataReader leser, int spalte)
    {
        if (leser.IsDBNull(spalte))
        {
            return null;
        }

        return leser.GetString(spalte);
    }

    private static int? IdOderNull(SqlDataReader leser, int spalte)
    {
        if (leser.IsDBNull(spalte))
        {
            return null;
        }

        return leser.GetInt32(spalte);
    }

    private static async Task<AngemeldeterBenutzer> LegeBenutzerAnAsync(string verbindung, string kuerzel, string name, string anmeldename,
        bool istSuperadmin)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (@Kuerzel, @Name, 1, SYSDATETIMEOFFSET());

            DECLARE @PersonId INT = SCOPE_IDENTITY();

            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 VALUES (@PersonId, @Anmeldename, 'test', @IstSuperadmin, 0, SYSDATETIMEOFFSET());

            SELECT CONCAT(SCOPE_IDENTITY(), '|', @PersonId);
            """;
        befehl.Parameters.AddWithValue("@Kuerzel", kuerzel);
        befehl.Parameters.AddWithValue("@Name", name);
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        befehl.Parameters.AddWithValue("@IstSuperadmin", istSuperadmin);
        var ids = ((string)(await befehl.ExecuteScalarAsync())!).Split('|');
        return new AngemeldeterBenutzer(int.Parse(ids[0]), anmeldename, kuerzel, istSuperadmin, Sitzungswert.IdHashVon("sitzung-" + kuerzel), false,
            int.Parse(ids[1]), Zugangsart.Sitzung);
    }
}

internal sealed record Rechtereignis(string Art, string? AlterWert, string? NeuerWert, int BenutzerId, int? PersonId, bool Nachgetragen,
    DateTimeOffset Zeitpunkt);
