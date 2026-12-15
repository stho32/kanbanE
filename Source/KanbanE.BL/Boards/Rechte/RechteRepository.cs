using KanbanE.BL.Boards.Rechte.Verwaltung;
using System.Text.Json;
using System.Text.RegularExpressions;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Nummernkreise;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards.Rechte;

public sealed partial class RechteRepository(string verbindung)
{
    private const string GewaehreRecht = """
        INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit)
             VALUES (@BoardId, @BenutzerId, @Stufe, @StufeSeit);
        """;

    private static readonly string LiesAusreichendeRechte = $$"""
        SELECT r.Stufe
          FROM dbo.BoardRecht r
          JOIN dbo.Board b ON b.Id = r.BoardId
         WHERE r.BoardId = @BoardId
           AND r.BenutzerId = @BenutzerId
           AND r.Stufe >= @Stufe
           AND {{Boardzustand.NichtGeloescht("b")}};
        """;

    private static readonly string LiesSichtbaresBoard = $$"""
        SELECT b.Id, b.Slug, b.Titel, r.Stufe, k.Art, k.Kennung, k.Letzte
          FROM dbo.Board b
          JOIN dbo.Nummernkreis k ON k.Id = b.StandardNummernkreisId
          LEFT JOIN dbo.BoardRecht r ON r.BoardId = b.Id
                                    AND r.BenutzerId = @BenutzerId
         WHERE b.Slug = CONVERT(VARCHAR(40), @Slug)
           AND {{Boardzustand.Aktiv("b")}}
           AND {{Sichtbarkeitsfilter.BoardBIstSichtbar}};
        """;

    private static readonly string SperreBoardzeile = $$"""
        SELECT Id
          FROM dbo.Board b WITH (UPDLOCK, ROWLOCK)
         WHERE Id = @BoardId
           AND {{Boardzustand.Aktiv("b")}};
        """;

    private const string SperreRechtzeile = """
        SELECT BenutzerId, Stufe, StufeSeit
          FROM dbo.BoardRecht WITH (UPDLOCK, ROWLOCK)
         WHERE BoardId = @BoardId
           AND BenutzerId = @BenutzerId;
        """;

    private const string ZaehleAdministratorzeilen = """
        SELECT COUNT(*)
          FROM dbo.BoardRecht
         WHERE BoardId = @BoardId
           AND Stufe = @Administrator;
        """;

    private const string FuegeRechtEin = """
        INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit)
             VALUES (@BoardId, @BenutzerId, @Stufe, @StufeSeit);
        """;

    private const string AendereStufe = """
        UPDATE dbo.BoardRecht
           SET Stufe = @Stufe,
               StufeSeit = @StufeSeit
         WHERE BoardId = @BoardId
           AND BenutzerId = @BenutzerId;
        """;

    private const string LoescheRecht = """
        DELETE
          FROM dbo.BoardRecht
         WHERE BoardId = @BoardId
           AND BenutzerId = @BenutzerId;
        """;

    private static readonly string LiesRechtzeilenDesBoards = $$"""
        SELECT r.BenutzerId, r.Stufe, r.StufeSeit
          FROM dbo.BoardRecht r
          JOIN dbo.Board b ON b.Id = r.BoardId
         WHERE r.BoardId = @BoardId
           AND {{Boardzustand.NichtGeloescht("b")}};
        """;

    private static readonly string SperreBoardsMitRechtDesBenutzers = $$"""
        SELECT b.Id
          FROM dbo.Board b WITH (UPDLOCK, ROWLOCK)
         WHERE {{Boardzustand.NichtGeloescht("b")}}
           AND b.Id IN (SELECT r.BoardId
                          FROM dbo.BoardRecht r
                         WHERE r.BenutzerId = @BenutzerId)
         ORDER BY b.Id;
        """;

    private static readonly string LoescheAlleRechteDesBenutzers = $$"""
        DECLARE @Entzogen TABLE (BoardId INT NOT NULL, Stufe TINYINT NOT NULL);

        DELETE r
        OUTPUT DELETED.BoardId, DELETED.Stufe INTO @Entzogen
          FROM dbo.BoardRecht r
          JOIN dbo.Board b ON b.Id = r.BoardId
         WHERE r.BenutzerId = @BenutzerId
           AND {{Boardzustand.NichtGeloescht("b")}};

        SELECT BoardId, Stufe
          FROM @Entzogen
         ORDER BY BoardId;
        """;

    private static readonly string LiesBoardsOhneAdministrator = $$"""
        SELECT b.Id, b.Slug, b.Titel
          FROM OPENJSON(@BoardIds) WITH (Id INT '$') ids
          JOIN dbo.Board b ON b.Id = ids.Id
         WHERE {{Boardzustand.NichtGeloescht("b")}}
           AND NOT EXISTS (SELECT 1
                             FROM dbo.BoardRecht r
                            WHERE r.BoardId = b.Id
                              AND r.Stufe   = @Administrator)
         ORDER BY b.Titel, b.Id;
        """;

    private readonly SqlZugriff _sql = new();

    internal async Task<SichtbaresBoard?> FindeSichtbaresAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct)
    {
        var kannEinSlugSein = Boardslug.KannEinSlugSein(slug);
        if (!kannEinSlugSein)
        {
            return null;
        }

        Abfrageparameter[] parameter = [new("@Slug", slug), .. Sichtbarkeitsfilter.Parameter(benutzer)];
        var boards = await _sql.MitVerbindungAsync(verbindung,
            sql => sql.LiesAsync(LiesSichtbaresBoard, parameter, LiesBoard, ct), ct);
        return boards.SingleOrDefault();
    }

    // Dieselbe Lesung innerhalb einer Transaktion: für Schreibwege, die Sicht und Recht erst unter der Sperre des Boards lesen (Angriffsmatrix I0038 B12).
    internal async Task<SichtbaresBoard?> FindeSichtbaresAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, string slug, CancellationToken ct)
    {
        var kannEinSlugSein = Boardslug.KannEinSlugSein(slug);
        if (!kannEinSlugSein)
        {
            return null;
        }

        Abfrageparameter[] parameter = [new("@Slug", slug), .. Sichtbarkeitsfilter.Parameter(benutzer)];
        var boards = await tx.LiesAsync(LiesSichtbaresBoard, parameter, LiesBoard, ct);
        return boards.SingleOrDefault();
    }

    private static SichtbaresBoard LiesBoard(SqlDataReader leser)
    {
        var recht = Boardstufe.Administrator;
        var hatRechtezeile = !leser.IsDBNull(3);
        if (hatRechtezeile)
        {
            recht = (Boardstufe)leser.GetByte(3);
        }

        var kreis = new Nummernkreissicht(Nummernkreisarten.Aus(leser.GetString(4)), leser.GetString(5), leser.GetInt64(6) + 1);
        return new SichtbaresBoard(leser.GetInt32(0), leser.GetString(1), leser.GetString(2), recht, kreis);
    }

    public async Task<bool> DarfAsync(AngemeldeterBenutzer benutzer, int boardId, Boardstufe stufe, CancellationToken ct = default)
    {
        if (benutzer.IstSuperadmin)
        {
            return true;
        }

        var parameter = Parameter(boardId, benutzer.Id, stufe);
        var rechte = await _sql.MitVerbindungAsync(verbindung,
            sql => sql.LiesAsync(LiesAusreichendeRechte, parameter, leser => leser.GetByte(0), ct), ct);
        return rechte.Count > 0;
    }

    internal async Task<Boardstufe?> LiesWirksameStufeAsync(SqlTransaktion transaktion, AngemeldeterBenutzer benutzer, int boardId,
        CancellationToken ct)
    {
        if (benutzer.IstSuperadmin)
        {
            return Boardstufe.Administrator;
        }

        var parameter = Parameter(boardId, benutzer.Id, Boardstufe.Eingeladen);
        var rechte = await transaktion.LiesAsync(LiesAusreichendeRechte, parameter, leser => (Boardstufe?)leser.GetByte(0), ct);
        return rechte.SingleOrDefault();
    }

    internal static bool Darf(AngemeldeterBenutzer benutzer, SichtbaresBoard board, Boardstufe stufe) =>
        benutzer.IstSuperadmin || board.Recht >= stufe;

    internal async Task GewaehrenAsync(SqlTransaktion transaktion, int boardId, AngemeldeterBenutzer benutzer,
        Boardstufe stufe, DateTimeOffset jetzt, CancellationToken ct)
    {
        if (benutzer.IstSuperadmin)
        {
            return;
        }

        Abfrageparameter[] parameter = [.. Parameter(boardId, benutzer.Id, stufe), new("@StufeSeit", jetzt)];
        await transaktion.FuehreAusAsync(GewaehreRecht, parameter, ct);
    }

    internal static async Task<Boardstufe?> LiesVorlagenrechtUnterSperreAsync(SqlTransaktion tx, int boardId,
        AngemeldeterBenutzer benutzer, CancellationToken ct)
    {
        if (benutzer.IstSuperadmin)
        {
            return Boardstufe.Administrator;
        }

        var parameter = Parameter(boardId, benutzer.Id, Boardstufe.Eingeladen);
        var rechte = await tx.LiesAsync(LiesAusreichendeRechte, parameter, leser => (Boardstufe?)leser.GetByte(0), ct);
        return rechte.SingleOrDefault();
    }

    private static Abfrageparameter[] Parameter(int boardId, int benutzerId, Boardstufe stufe) =>
        [new("@BoardId", boardId), new("@BenutzerId", benutzerId), new("@Stufe", (byte)stufe)];

    internal async Task<bool> SperreBoardAsync(SqlTransaktion transaktion, int boardId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId)];
        var boards = await transaktion.LiesAsync(SperreBoardzeile, parameter, leser => leser.GetInt32(0), ct);
        return boards.Count == 1;
    }

    internal async Task<Rechtzeile?> SperreZeileAsync(SqlTransaktion transaktion, int boardId, int benutzerId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@BenutzerId", benutzerId)];
        var zeilen = await transaktion.LiesAsync(SperreRechtzeile, parameter, LiesRechtzeile, ct);
        return zeilen.SingleOrDefault();
    }

    // Nur unter der Sperre der Board-Zeile aussagekräftig: jede Änderung eines Rechts nimmt dieselbe Sperre.
    internal async Task<int> ZaehleAdministratorenAsync(SqlTransaktion transaktion, int boardId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@Administrator", (byte)Boardstufe.Administrator)];
        var anzahl = await transaktion.LiesAsync(ZaehleAdministratorzeilen, parameter, leser => leser.GetInt32(0), ct);
        return anzahl.Single();
    }

    internal Task FuegeEinAsync(SqlTransaktion transaktion, int boardId, int benutzerId, Boardstufe stufe, DateTimeOffset seit,
        CancellationToken ct) =>
        SchreibeGenauEineZeileAsync(transaktion, FuegeRechtEin, Schreibparameter(boardId, benutzerId, stufe, seit), ct);

    internal Task AendereAsync(SqlTransaktion transaktion, int boardId, int benutzerId, Boardstufe stufe, DateTimeOffset seit,
        CancellationToken ct) =>
        SchreibeGenauEineZeileAsync(transaktion, AendereStufe, Schreibparameter(boardId, benutzerId, stufe, seit), ct);

    internal Task LoescheAsync(SqlTransaktion transaktion, int boardId, int benutzerId, CancellationToken ct) =>
        SchreibeGenauEineZeileAsync(transaktion, LoescheRecht, [new("@BoardId", boardId), new("@BenutzerId", benutzerId)], ct);

    internal static async Task SperreBoardsMitRechtAsync(SqlTransaktion transaktion, int benutzerId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BenutzerId", benutzerId)];
        await transaktion.LiesAsync(SperreBoardsMitRechtDesBenutzers, parameter, leser => leser.GetInt32(0), ct);
    }

    internal static Task<List<Entzogenesrecht>> LoescheAlleAsync(SqlTransaktion transaktion, int benutzerId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BenutzerId", benutzerId)];
        return transaktion.LiesAsync(LoescheAlleRechteDesBenutzers, parameter,
            leser => new Entzogenesrecht(leser.GetInt32(0), (Boardstufe)leser.GetByte(1)), ct);
    }

    internal static async Task<VerwaisteBoards> LiesOhneAdministratorAsync(SqlTransaktion transaktion, IReadOnlyCollection<int> boardIds,
        CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardIds", JsonSerializer.Serialize(boardIds)), new("@Administrator", (byte)Boardstufe.Administrator)];
        var boards = await transaktion.LiesAsync(LiesBoardsOhneAdministrator, parameter,
            leser => new VerwaistesBoard(leser.GetInt32(0), leser.GetString(1), leser.GetString(2)), ct);
        return new VerwaisteBoards(boards);
    }

    internal Task<Rechtzeilen> LiesZeilenAsync(int boardId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId)];
        return _sql.MitVerbindungAsync(verbindung, sql => LiesZeilenGezaehltAsync(sql, parameter, ct), ct);
    }

    private static async Task<Rechtzeilen> LiesZeilenGezaehltAsync(SqlVerbindung sql, Abfrageparameter[] parameter, CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        var zeilen = await sql.LiesAsync(LiesRechtzeilenDesBoards, parameter, LiesRechtzeile, ct);
        return new Rechtzeilen(zeilen, new Lesemass(sql.GelieferteAbfragen(), sql.GelieferteZeilen()));
    }

    private static Rechtzeile LiesRechtzeile(SqlDataReader leser) =>
        new(leser.GetInt32(0), (Boardstufe)leser.GetByte(1), leser.GetDateTimeOffset(2));

    private static Abfrageparameter[] Schreibparameter(int boardId, int benutzerId, Boardstufe stufe, DateTimeOffset seit) =>
        [.. Parameter(boardId, benutzerId, stufe), new("@StufeSeit", seit)];

    private static async Task SchreibeGenauEineZeileAsync(SqlTransaktion transaktion, string sql, Abfrageparameter[] parameter,
        CancellationToken ct)
    {
        var geschrieben = await transaktion.FuehreAusAsync(sql, parameter, ct);
        if (geschrieben != 1)
        {
            throw new InvalidOperationException($"Ein Recht sollte genau eine Zeile ändern, es waren {geschrieben}.");
        }
    }
}
