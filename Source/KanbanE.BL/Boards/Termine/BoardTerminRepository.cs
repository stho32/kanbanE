using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Termine;

// Die Tabelle der Termine eines Boards (ADR-0084 Entscheidung 1): geschrieben wird nur hier und nur unter der Sperre der Boardzeile (Terminzugang); jeder Termin wird immer mit
// seiner BoardId gesucht, nie allein über die Id. Das Datum geht als Kalendertag `yyyy-MM-dd` hinaus (Stil 23, kulturunabhängig), nie als Zeitpunkt.
internal sealed class BoardTerminRepository
{
    private const string Spalten = "Id, Name, CONVERT(VARCHAR(10), Datum, 23), Farbe, Linie, Staerke, Version";

    // Die eine Folge: Datum, dann Name binär (Groß vor Klein, Umlaut hinten), dann Id (ADR-0084 Entscheidung 4).
    private const string LiesListe = $"""
        SELECT {Spalten}
          FROM dbo.BoardTermin
         WHERE BoardId = @BoardId
         ORDER BY Datum, Name COLLATE Latin1_General_BIN2, Id;
        """;
    private const string LiesTermin = $"""
        SELECT {Spalten}
          FROM dbo.BoardTermin
         WHERE BoardId = @BoardId
           AND Id = @Id;
        """;
    private const string ZaehleTermine = """
        SELECT COUNT(*)
          FROM dbo.BoardTermin
         WHERE BoardId = @BoardId;
        """;
    // Die Namen sind je Board eindeutig ohne Groß- und Kleinschreibung nach NFC (C#, unter der Sperre der Boardzeile); die Namen des Boards kommen in einer Anweisung.
    private const string LiesNamen = """
        SELECT Id, Name
          FROM dbo.BoardTermin
         WHERE BoardId = @BoardId;
        """;
    private const string LegeAn = """
        INSERT INTO dbo.BoardTermin (BoardId, Name, Datum, Farbe, Linie, Staerke, Version, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
        OUTPUT INSERTED.Id
             VALUES (@BoardId, @Name, @Datum, @Farbe, @Linie, @Staerke, 1, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId);
        """;
    // Die Version steht in der Bedingung: ein Stand, den ein anderer überholt hat, trifft keine Zeile.
    private const string Aendere = """
        UPDATE dbo.BoardTermin
           SET Name = @Name, Datum = @Datum, Farbe = @Farbe, Linie = @Linie, Staerke = @Staerke, Version = Version + 1, GeaendertAm = @Jetzt, GeaendertVonBenutzerId = @BenutzerId
         WHERE BoardId = @BoardId
           AND Id = @Id
           AND Version = @Version;
        """;
    private const string Entferne = """
        DELETE dbo.BoardTermin
         WHERE BoardId = @BoardId
           AND Id = @Id
           AND Version = @Version;
        """;
    // Duplizieren (ADR-0084 Entscheidung 6): alle Termine der Vorlage in einer Anweisung; neue Ids, Version 1, Audit der Kopie.
    private const string Kopiere = """
        INSERT INTO dbo.BoardTermin (BoardId, Name, Datum, Farbe, Linie, Staerke, Version, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT @BoardId, t.Name, t.Datum, t.Farbe, t.Linie, t.Staerke, 1, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId
               FROM dbo.BoardTermin t
              WHERE t.BoardId = @VorlageId;
        """;

    internal static Terminliste LiesListeAus(IEnumerable<Termin> termine) => new(termine);

    internal static string ListenAnweisung => LiesListe;

    internal static Termin LiesZeile(Microsoft.Data.SqlClient.SqlDataReader leser) =>
        new(leser.GetInt32(0), leser.GetString(1), leser.GetString(2), leser.GetString(3), leser.GetString(4), leser.GetString(5), leser.GetInt32(6));

    internal async Task<Termin?> LiesAsync(SqlTransaktion tx, int boardId, int id, CancellationToken ct)
    {
        var zeilen = await tx.LiesAsync(LiesTermin, [new("@BoardId", boardId), new("@Id", id)], LiesZeile, ct);
        return zeilen.Count == 0 ? null : zeilen[0];
    }

    internal async Task<int> ZaehleAsync(SqlTransaktion tx, int boardId, CancellationToken ct) =>
        (await tx.LiesAsync(ZaehleTermine, [new("@BoardId", boardId)], leser => leser.GetInt32(0), ct)).Single();

    internal Task<List<(int Id, string Name)>> LiesNamenAsync(SqlTransaktion tx, int boardId, CancellationToken ct) =>
        tx.LiesAsync(LiesNamen, [new("@BoardId", boardId)], leser => (leser.GetInt32(0), leser.GetString(1)), ct);

    internal async Task<int> LegeAnAsync(SqlTransaktion tx, int boardId, Termineingabe eingabe, int benutzerId, DateTimeOffset jetzt, CancellationToken ct) =>
        (await tx.LiesAsync(LegeAn, [.. ParameterDerEingabe(boardId, eingabe, benutzerId, jetzt)], leser => leser.GetInt32(0), ct)).Single();

    internal async Task<bool> AendereAsync(SqlTransaktion tx, int boardId, int id, int version, Termineingabe eingabe, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [.. ParameterDerEingabe(boardId, eingabe, benutzerId, jetzt), new("@Id", id), new("@Version", version)];
        return await tx.FuehreAusAsync(Aendere, parameter, ct) == 1;
    }

    internal async Task<bool> EntferneAsync(SqlTransaktion tx, int boardId, int id, int version, CancellationToken ct) =>
        await tx.FuehreAusAsync(Entferne, [new("@BoardId", boardId), new("@Id", id), new("@Version", version)], ct) == 1;

    internal Task<int> TermineKopierenAsync(SqlTransaktion tx, int vorlageId, int boardId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct) =>
        tx.FuehreAusAsync(Kopiere, [new("@VorlageId", vorlageId), new("@BoardId", boardId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)], ct);

    private static Abfrageparameter[] ParameterDerEingabe(int boardId, Termineingabe eingabe, int benutzerId, DateTimeOffset jetzt) =>
    [
        new("@BoardId", boardId), new("@Name", eingabe.Name), new("@Datum", DateOnly.ParseExact(eingabe.Datum, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture).ToDateTime(TimeOnly.MinValue)),
        new("@Farbe", eingabe.Farbe), new("@Linie", eingabe.Linie), new("@Staerke", eingabe.Staerke), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)
    ];
}
