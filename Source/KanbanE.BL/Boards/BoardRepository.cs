using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards;

internal sealed class BoardRepository
{
    private const string SperreArchivzustand = """
        SELECT b.Id, b.Slug, b.Titel, b.GeloeschtAm, b.ArchiviertAm
          FROM dbo.Board b WITH (UPDLOCK, ROWLOCK, INDEX(PK_Board))
         WHERE b.Id =
               (
                   SELECT s.Id
                     FROM dbo.Board s
                    WHERE s.Slug = CONVERT(VARCHAR(40), @Slug)
               )
           AND b.Slug = CONVERT(VARCHAR(40), @Slug);
        """;

    private const string SetzeArchivierung = """
        UPDATE dbo.Board
           SET ArchiviertAm = @Jetzt,
               ArchiviertVonBenutzerId = @BenutzerId,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Id = @BoardId;
        """;

    private const string HebeArchivierungAuf = """
        UPDATE dbo.Board
           SET ArchiviertAm = NULL,
               ArchiviertVonBenutzerId = NULL,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Id = @BoardId;
        """;

    private const string SetzeLoeschung = """
        UPDATE dbo.Board
           SET GeloeschtAm = @Jetzt,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Id = @BoardId
           AND GeloeschtAm IS NULL;
        """;

    internal async Task<Boardarchivstand?> SperreFuerArchivierungAsync(SqlTransaktion tx, string slug, CancellationToken ct)
    {
        var boards = await tx.LiesAsync(SperreArchivzustand, [new("@Slug", slug)], LiesArchivstand, ct);
        return boards.SingleOrDefault();
    }

    internal Task ArchivierungSetzenAsync(SqlTransaktion tx, int boardId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct) =>
        SchreibeArchivzustandAsync(tx, SetzeArchivierung, boardId, benutzerId, jetzt, ct);

    internal Task ArchivierungAufhebenAsync(SqlTransaktion tx, int boardId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct) =>
        SchreibeArchivzustandAsync(tx, HebeArchivierungAuf, boardId, benutzerId, jetzt, ct);

    internal async Task LoeschungSetzenAsync(SqlTransaktion tx, int boardId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        var geaendert = await tx.FuehreAusAsync(SetzeLoeschung, parameter, ct);
        if (geaendert != 1)
        {
            throw new InvalidOperationException($"Das Löschen sollte genau ein Board ändern, es waren {geaendert}.");
        }
    }

    private static async Task SchreibeArchivzustandAsync(SqlTransaktion tx, string sql, int boardId, int benutzerId,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        var geschrieben = await tx.FuehreAusAsync(sql, parameter, ct);
        if (geschrieben != 1)
        {
            throw new InvalidOperationException($"Die Archivierung sollte genau ein Board ändern, es waren {geschrieben}.");
        }
    }

    private static Boardarchivstand LiesArchivstand(SqlDataReader leser)
    {
        DateTimeOffset? archiviertAm = null;
        if (!leser.IsDBNull(4))
        {
            archiviertAm = leser.GetDateTimeOffset(4);
        }

        return new Boardarchivstand(leser.GetInt32(0), leser.GetString(1), leser.GetString(2), !leser.IsDBNull(3), archiviertAm);
    }
    private const string LegeBoardAn = """
        INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                               GeaendertAm, GeaendertVonBenutzerId)
             OUTPUT INSERTED.Id
             VALUES (@Slug, @Titel, @KreisId, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId);
        """;

    private const string LegeStandardspaltenAn = """
        INSERT INTO dbo.Spalte (BoardId, Name, Position, AngelegtAm, AngelegtVonBenutzerId,
                                GeaendertAm, GeaendertVonBenutzerId)
             OUTPUT INSERTED.Id, INSERTED.Name, INSERTED.Position
             VALUES (@BoardId, N'Zu erledigen', 1, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId),
                    (@BoardId, N'In Arbeit', 2, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId),
                    (@BoardId, N'Erledigt', 3, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId);
        """;

    private const string SetzeNummernkreis = """
        UPDATE dbo.Board
           SET StandardNummernkreisId = @KreisId,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Id = @BoardId;
        """;

    private static readonly string SperreTitel = $$"""
        SELECT Titel
          FROM dbo.Board b WITH (UPDLOCK, ROWLOCK)
         WHERE Id = @BoardId
           AND {{Boardzustand.Aktiv("b")}};
        """;

    private const string SetzeTitel = """
        UPDATE dbo.Board
           SET Titel = @Titel,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Id = @BoardId;
        """;

    public async Task<string?> SperreTitelAsync(SqlTransaktion transaktion, int boardId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId)];
        var titel = await transaktion.LiesAsync(SperreTitel, parameter, leser => leser.GetString(0), ct);
        return titel.SingleOrDefault();
    }

    public Task<int> TitelSetzenAsync(SqlTransaktion transaktion, int boardId, string titel, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@Titel", titel), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        return transaktion.FuehreAusAsync(SetzeTitel, parameter, ct);
    }

    private const string KopiereAktiveSpalten = """
        DECLARE @Kopie TABLE (Id INT NOT NULL, Name NVARCHAR(200) NOT NULL, Position INT PRIMARY KEY);

        INSERT INTO dbo.Spalte (BoardId, Name, Position, WipGrenze, Notiz, Farbe, Eigentuemer, Datumstrenner, AngelegtAm, AngelegtVonBenutzerId,
                                GeaendertAm, GeaendertVonBenutzerId)
             OUTPUT INSERTED.Id, INSERTED.Name, INSERTED.Position
               INTO @Kopie (Id, Name, Position)
             SELECT @BoardId, Name, Position, WipGrenze, Notiz, Farbe, Eigentuemer, Datumstrenner, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId
               FROM dbo.Spalte
              WHERE BoardId = @VorlageId
                AND EntferntAm IS NULL;

        SELECT k.Id, k.Name, k.Position, v.Id
          FROM @Kopie k
          JOIN dbo.Spalte v ON v.BoardId = @VorlageId
                           AND v.Position = k.Position
                           AND v.EntferntAm IS NULL;
        """;

    public Task<int> NummernkreisSetzenAsync(SqlTransaktion transaktion, int boardId, int kreisId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@KreisId", kreisId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        return transaktion.FuehreAusAsync(SetzeNummernkreis, parameter, ct);
    }

    public async Task<int> BoardEinfuegenAsync(SqlTransaktion transaktion, Boardtitel titel, int kreisId,
        int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@Slug", titel.Slug), new("@Titel", titel.Titel), new("@KreisId", kreisId),
            new("@Jetzt", jetzt), new("@BenutzerId", benutzerId)
        ];
        try
        {
            var ids = await transaktion.LiesAsync(LegeBoardAn, parameter, leser => leser.GetInt32(0), ct);
            return ids.Single();
        }
        catch (SqlException fehler) when (SqlEindeutigkeit.WurdeVerletzt(fehler, "UQ_Board_Slug"))
        {
            throw new SchluesselBereitsVergebenException(fehler);
        }
    }

    public async Task<Boardspalten> StandardspaltenEinfuegenAsync(SqlTransaktion transaktion, int boardId,
        int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        var spalten = await transaktion.LiesAsync(LegeStandardspaltenAn, parameter, LiesSpalte, ct);
        return new Boardspalten(spalten);
    }

    public async Task<KopierteSpalten> SpaltenKopierenAsync(SqlTransaktion tx, int vorlageId, int boardId,
        int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@VorlageId", vorlageId), new("@BoardId", boardId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)
        ];
        var zuordnungen = await tx.LiesAsync(KopiereAktiveSpalten, parameter,
            leser => (Spalte: LiesSpalte(leser), VorlagenId: leser.GetInt32(3)), ct);
        var spalten = new Boardspalten(zuordnungen.Select(zuordnung => zuordnung.Spalte));
        var abbildung = new Spaltenabbildung(zuordnungen.Select(zuordnung => new Spaltenpaar(zuordnung.VorlagenId, zuordnung.Spalte.Id)));
        return new KopierteSpalten(spalten, abbildung);
    }

    public async Task<int?> SperreVorlageAsync(SqlTransaktion tx, string slug, CancellationToken ct)
    {
        var sql = $$"""
            SELECT b.Id
              FROM dbo.Board b WITH (UPDLOCK, ROWLOCK, INDEX(PK_Board))
             WHERE b.Id =
                   (
                       SELECT Id
                         FROM dbo.Board
                        WHERE Slug = CONVERT(VARCHAR(40), @Slug)
                   )
               AND b.Slug = CONVERT(VARCHAR(40), @Slug)
               AND {{Boardzustand.Aktiv("b")}};
            """;
        var ids = await tx.LiesAsync(sql, [new("@Slug", slug)], leser => (int?)leser.GetInt32(0), ct);
        return ids.SingleOrDefault();
    }

    private static Boardspalte LiesSpalte(SqlDataReader leser) => new(leser.GetInt32(0), leser.GetString(1), leser.GetInt32(2));
}
