using KanbanE.BL.Boards.Spalteneinstellungen;
using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards.Spalten;

// Die einzige Änderungsstelle von dbo.Spalte nach dem Anlegen eines Boards (BoardRepository legt die Spalten mit dem Board an). Position ist
// nach jedem Schreiben dicht 1…n; die Folge schreibt eine mengenorientierte Anweisung, deren Zahl nicht von der Spaltenzahl abhängt.
internal sealed class SpaltenRepository
{
    private const string LiesAktive = """
        SELECT Id, Name, Position
          FROM dbo.Spalte
         WHERE BoardId = @BoardId
           AND EntferntAm IS NULL
         ORDER BY Position;
        """;

    private const string FuegeAmEndeEin = """
        INSERT INTO dbo.Spalte (BoardId, Name, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             OUTPUT INSERTED.Id
             SELECT @BoardId, @Name, ISNULL(MAX(Position), 0) + 1, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId
               FROM dbo.Spalte
              WHERE BoardId = @BoardId
                AND EntferntAm IS NULL;
        """;

    private const string SetzeName = """
        UPDATE dbo.Spalte
           SET Name = @Name,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Id = @SpalteId
           AND BoardId = @BoardId
           AND EntferntAm IS NULL;
        """;

    // Alle Positionen aus der Folge in einer Anweisung; „key“ von OPENJSON ist der Index der Folge. Nur geänderte Zeilen werden geschrieben.
    private const string SetzeFolge = """
        UPDATE s
           SET Position = f.Rang,
               GeaendertAm = CASE
                                 WHEN s.Id = @BewegteId
                                 THEN @Jetzt
                                 ELSE s.GeaendertAm
                             END,
               GeaendertVonBenutzerId = CASE
                                            WHEN s.Id = @BewegteId
                                            THEN @BenutzerId
                                            ELSE s.GeaendertVonBenutzerId
                                        END
          FROM dbo.Spalte s
          JOIN (SELECT CAST(j.[key] AS INT) + 1 AS Rang, CAST(j.value AS INT) AS Id
                  FROM OPENJSON(@Folge) j) f ON f.Id = s.Id
         WHERE s.BoardId = @BoardId
           AND s.EntferntAm IS NULL
           AND s.Position <> f.Rang;
        """;

    // X auf der Spaltenzeile, nicht U: U verträgt die Lesesperre (HOLDLOCK) der Schreiber von Karten, das Entfernen würde nicht warten (ADR-0078 Entscheidung 5).
    private const string SperreSpalteZumEntfernen = """
        SELECT Id, Name
          FROM dbo.Spalte WITH (XLOCK, ROWLOCK, HOLDLOCK)
         WHERE Id = @SpalteId
           AND BoardId = @BoardId
           AND EntferntAm IS NULL;
        """;

    private const string MarkiereEntfernt = """
        UPDATE dbo.Spalte
           SET EntferntAm = @Jetzt,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Id = @SpalteId
           AND BoardId = @BoardId
           AND EntferntAm IS NULL;
        """;

    // U auf der Spaltenzeile, bevor etwas entschieden wird: zwei gleichzeitige Setzungen desselben Felds melden sonst zweimal denselben alten Wert (ADR-0103 Entscheidung 6). U und nicht X: die Einstellung hat
    // keinen Zusammenhang mit den Karten der Spalte, der gegen einen laufenden Karten-Schreiber (HOLDLOCK) gesichert werden müsste.
    private const string LiesEinstellungGesperrt = """
        SELECT WipGrenze, Notiz, Farbe, Eigentuemer, Datumstrenner
          FROM dbo.Spalte WITH (UPDLOCK, ROWLOCK)
         WHERE Id = @SpalteId
           AND BoardId = @BoardId
           AND EntferntAm IS NULL;
        """;

    // Eine feste Anweisung mit Schaltern statt je Feld eine eigene: kein SQL aus dem Körper zusammengesetzt, die Zahl der Anweisungen hängt nicht von den gesendeten Feldern ab. Ein nicht
    // gesendetes Feld behält seinen Wert (ELSE-Zweig), und nur die Zeile dieser einen Spalte wird angefasst.
    private const string SetzeEinstellung = """
        UPDATE dbo.Spalte
           SET WipGrenze = CASE
                               WHEN @SetzeWip = 1
                               THEN CAST(@Wip AS INT)
                               ELSE WipGrenze
                           END,
               Notiz = CASE
                           WHEN @SetzeNotiz = 1
                           THEN CAST(@Notiz AS NVARCHAR(400))
                           ELSE Notiz
                       END,
               Farbe = CASE
                           WHEN @SetzeFarbe = 1
                           THEN CAST(@Farbe AS VARCHAR(16))
                           ELSE Farbe
                       END,
               Eigentuemer = CASE
                                 WHEN @SetzeEigentuemer = 1
                                 THEN CAST(@Eigentuemer AS VARCHAR(16))
                                 ELSE Eigentuemer
                             END,
               Datumstrenner = CASE
                                   WHEN @SetzeTrenner = 1
                                   THEN CAST(@Trenner AS BIT)
                                   ELSE Datumstrenner
                               END,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Id = @SpalteId
           AND BoardId = @BoardId
           AND EntferntAm IS NULL;
        """;

    internal async Task<IReadOnlyList<Aktivespalte>> LiesAktiveAsync(SqlTransaktion tx, int boardId, CancellationToken ct) =>
        await tx.LiesAsync(LiesAktive, [new("@BoardId", boardId)], LiesSpalte, ct);

    internal async Task<int> FuegeAmEndeEinAsync(SqlTransaktion tx, int boardId, string name, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@Name", name), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        var ids = await tx.LiesAsync(FuegeAmEndeEin, parameter, leser => leser.GetInt32(0), ct);
        return ids.Single();
    }

    internal async Task BenenneAsync(SqlTransaktion tx, int boardId, int spalteId, string name, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
            [new("@BoardId", boardId), new("@SpalteId", spalteId), new("@Name", name), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        var geaendert = await tx.FuehreAusAsync(SetzeName, parameter, ct);
        Erwarte(geaendert, "Das Umbenennen");
    }

    internal async Task SetzeFolgeAsync(SqlTransaktion tx, int boardId, Spaltenfolge folge, int bewegteId, int benutzerId, DateTimeOffset jetzt,
        CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Folge", System.Text.Json.JsonSerializer.Serialize(folge.Ids)), new("@BewegteId", bewegteId),
            new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)
        ];
        await tx.FuehreAusAsync(SetzeFolge, parameter, ct);
    }

    internal async Task<string?> SperreZumEntfernenAsync(SqlTransaktion tx, int boardId, int spalteId, CancellationToken ct)
    {
        var namen = await tx.LiesAsync(SperreSpalteZumEntfernen, [new("@BoardId", boardId), new("@SpalteId", spalteId)], leser => leser.GetString(1), ct);
        return namen.SingleOrDefault();
    }

    internal async Task MarkiereEntferntAsync(SqlTransaktion tx, int boardId, int spalteId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@SpalteId", spalteId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        var geaendert = await tx.FuehreAusAsync(MarkiereEntfernt, parameter, ct);
        Erwarte(geaendert, "Das Entfernen");
    }

    // null: keine aktive Spalte dieses Boards mit dieser Id (unbekannt, fremd oder entfernt — nicht zu unterscheiden).
    internal async Task<Spalteneinstellung?> LiesEinstellungGesperrtAsync(SqlTransaktion tx, int boardId, int spalteId, CancellationToken ct)
    {
        var zeilen = await tx.LiesAsync(LiesEinstellungGesperrt, [new("@BoardId", boardId), new("@SpalteId", spalteId)], LiesEinstellung, ct);
        return zeilen.SingleOrDefault();
    }

    // Schreibt genau die genannten Felder (die Wechsel einer Mischung) in die Zeile dieser Spalte; Wert null setzt zurück.
    internal async Task SetzeEinstellungAsync(SqlTransaktion tx, int boardId, int spalteId, Spalteneinstellung neu, IReadOnlyList<Spalteneinstellungswechsel> wechsel,
        int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        bool Setzt(string feld) => wechsel.Any(eintrag => eintrag.Feld == feld);
        object Wert(object? wert) => wert ?? DBNull.Value;
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@SpalteId", spalteId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt),
            new("@SetzeWip", Setzt(Spalteneinstellungsfelder.WipGrenze)), new("@Wip", Wert(neu.WipGrenze)),
            new("@SetzeNotiz", Setzt(Spalteneinstellungsfelder.Notiz)), new("@Notiz", Wert(neu.Notiz)),
            new("@SetzeFarbe", Setzt(Spalteneinstellungsfelder.Farbe)), new("@Farbe", Wert(neu.Farbe)),
            new("@SetzeEigentuemer", Setzt(Spalteneinstellungsfelder.Eigentuemer)), new("@Eigentuemer", Wert(neu.Eigentuemer)),
            new("@SetzeTrenner", Setzt(Spalteneinstellungsfelder.Datumstrenner)), new("@Trenner", neu.Datumstrenner)
        ];
        var geaendert = await tx.FuehreAusAsync(SetzeEinstellung, parameter, ct);
        Erwarte(geaendert, "Das Einstellen");
    }

    internal async Task<int> ZaehleAsync(SqlTransaktion tx, Spaltenverweis verweis, int spalteId, CancellationToken ct)
    {
        var zahlen = await tx.LiesAsync(verweis.Zaehlanweisung, [new("@SpalteId", spalteId)], leser => leser.GetInt32(0), ct);
        return zahlen.Single();
    }

    private static void Erwarte(int geaendert, string handlung)
    {
        if (geaendert != 1)
        {
            throw new InvalidOperationException($"{handlung} sollte genau eine Spalte ändern, es waren {geaendert}.");
        }
    }

    private static Spalteneinstellung LiesEinstellung(SqlDataReader leser) => new(
        leser.IsDBNull(0) ? null : leser.GetInt32(0), leser.IsDBNull(1) ? null : leser.GetString(1), leser.IsDBNull(2) ? null : leser.GetString(2),
        leser.IsDBNull(3) ? null : leser.GetString(3), leser.GetBoolean(4));

    private static Aktivespalte LiesSpalte(SqlDataReader leser) => new(leser.GetInt32(0), leser.GetString(1), leser.GetInt32(2));
}
