using System.Text.Json;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Berichtsbasis;

// Der einzige Schreiber von dbo.BoardBerichtsbasis (ADR-0085 Entscheidung 1). Geschrieben wird nur unter der Sperre der Boardzeile (Boardeinstellungszugang): erst lesen, ob die Zeile da ist,
// dann INSERT oder UPDATE, und das UPDATE setzt nur die Spalte der eigenen Einstellung — die andere bleibt, wie sie ist. Die Boardzeile wird nie geschrieben.
internal sealed class BoardBerichtsbasisRepository
{
    // Liest eine Zeile der Lesestelle (Spalten: RechnenAb, Id und Name der wirksamen Spalte, ErledigtSpalteId der Wahl, Id der Abschlussspalte).
    internal static Berichtsbasisstand LiesStand(Microsoft.Data.SqlClient.SqlDataReader leser)
    {
        DateOnly? rechnenAb = null;
        if (!leser.IsDBNull(0))
        {
            rechnenAb = DateOnly.FromDateTime(leser.GetDateTime(0));
        }

        var istGesetzt = !leser.IsDBNull(3);
        return new Berichtsbasisstand(rechnenAb, leser.GetInt32(1), leser.GetString(2), istGesetzt, leser.GetInt32(4));
    }

    private const string LiesZeile = """
        SELECT RechnenAb, ErledigtSpalteId
          FROM dbo.BoardBerichtsbasis
         WHERE BoardId = @BoardId;
        """;

    // Mit BoardId und aktiv: die Spalte eines anderen Boards, eine entfernte und eine erfundene sind hier nicht zu finden.
    private const string SucheSpalte = """
        SELECT Id
          FROM dbo.Spalte
         WHERE Id = @SpalteId
           AND BoardId = @BoardId
           AND EntferntAm IS NULL;
        """;

    private const string LegeZeileAn = """
        INSERT INTO dbo.BoardBerichtsbasis (BoardId, RechnenAb, ErledigtSpalteId, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             VALUES (@BoardId, @RechnenAb, @ErledigtSpalteId, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId);
        """;

    private const string SetzeRechnenAb = """
        UPDATE dbo.BoardBerichtsbasis
           SET RechnenAb = @RechnenAb, GeaendertAm = @Jetzt, GeaendertVonBenutzerId = @BenutzerId
         WHERE BoardId = @BoardId;
        """;

    private const string SetzeErledigtSpalte = """
        UPDATE dbo.BoardBerichtsbasis
           SET ErledigtSpalteId = @ErledigtSpalteId, GeaendertAm = @Jetzt, GeaendertVonBenutzerId = @BenutzerId
         WHERE BoardId = @BoardId;
        """;

    // Duplizieren (ADR-0085 Entscheidung 6): eine mengenorientierte Anweisung, nur wenn die Vorlage eine Zeile mit mindestens einem Wert hat; die Spalte wird über die Zuordnung der
    // Spaltenpaare auf die neue Spalte der Kopie aufgelöst (nie die Id der Vorlage), das Audit ist das des Kopierers.
    private const string KopiereZeile = """
        INSERT INTO dbo.BoardBerichtsbasis (BoardId, RechnenAb, ErledigtSpalteId, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT @BoardId, v.RechnenAb, m.NeueId, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId
               FROM dbo.BoardBerichtsbasis v
               LEFT JOIN OPENJSON(@Spaltenpaare) WITH (VorlagenId INT '$.vorlage', NeueId INT '$.neu') m ON m.VorlagenId = v.ErledigtSpalteId
              WHERE v.BoardId = @VorlageId
                AND (v.RechnenAb IS NOT NULL OR v.ErledigtSpalteId IS NOT NULL);
        """;

    internal async Task<Zeile?> LiesZeileAsync(SqlTransaktion tx, int boardId, CancellationToken ct)
    {
        var zeilen = await tx.LiesAsync(LiesZeile, [new("@BoardId", boardId)], LiesEineZeile, ct);
        return zeilen.SingleOrDefault();
    }

    internal async Task<bool> GibtEsSpalteAsync(SqlTransaktion tx, int boardId, int spalteId, CancellationToken ct)
    {
        var treffer = await tx.LiesAsync(SucheSpalte, [new("@SpalteId", spalteId), new("@BoardId", boardId)], leser => leser.GetInt32(0), ct);
        return treffer.Count == 1;
    }

    // Beide Schreiber nehmen den Wert der einen Einstellung und lassen den der anderen unberührt (Angriffsmatrix I0080 G3).
    internal Task SchreibeRechnenAbAsync(SqlTransaktion tx, int boardId, bool hatZeile, DateOnly? datum, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        var rechnenAb = datum is DateOnly tag ? tag.ToDateTime(TimeOnly.MinValue) : (object)DBNull.Value;
        return Schreibe(tx, hatZeile, SetzeRechnenAb, [new("@RechnenAb", rechnenAb)], boardId, benutzerId, jetzt, ct);
    }

    internal Task SchreibeErledigtSpalteAsync(SqlTransaktion tx, int boardId, bool hatZeile, int? spalteId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        object spalte = spalteId is int id ? id : DBNull.Value;
        return Schreibe(tx, hatZeile, SetzeErledigtSpalte, [new("@ErledigtSpalteId", spalte)], boardId, benutzerId, jetzt, ct);
    }

    internal Task<int> BerichtsbasisKopierenAsync(SqlTransaktion tx, int vorlageId, int boardId, Spaltenabbildung abbildung, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        var paare = JsonSerializer.Serialize(abbildung.Paare.Select(paar => new { vorlage = paar.VorlagenId, neu = paar.NeueId }));
        return tx.FuehreAusAsync(KopiereZeile,
            [new("@VorlageId", vorlageId), new("@BoardId", boardId), new("@Spaltenpaare", paare), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)], ct);
    }

    private static Task Schreibe(SqlTransaktion tx, bool hatZeile, string aendern, Abfrageparameter[] wert, int boardId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] gemeinsam = [new("@BoardId", boardId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        if (hatZeile)
        {
            return tx.FuehreAusAsync(aendern, [.. wert, .. gemeinsam], ct);
        }

        // Die erste Zeile eines Boards trägt nur den einen Wert; der andere bleibt NULL.
        var rechnenAb = wert.FirstOrDefault(p => p.Name == "@RechnenAb")?.Wert ?? DBNull.Value;
        var spalte = wert.FirstOrDefault(p => p.Name == "@ErledigtSpalteId")?.Wert ?? DBNull.Value;
        return tx.FuehreAusAsync(LegeZeileAn, [new("@RechnenAb", rechnenAb), new("@ErledigtSpalteId", spalte), .. gemeinsam], ct);
    }

    private static Zeile LiesEineZeile(Microsoft.Data.SqlClient.SqlDataReader leser)
    {
        DateOnly? rechnenAb = null;
        if (!leser.IsDBNull(0))
        {
            rechnenAb = DateOnly.FromDateTime(leser.GetDateTime(0));
        }

        int? spalte = null;
        if (!leser.IsDBNull(1))
        {
            spalte = leser.GetInt32(1);
        }

        return new Zeile(rechnenAb, spalte);
    }

    internal sealed record Zeile(DateOnly? RechnenAb, int? ErledigtSpalteId);
}
