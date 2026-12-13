using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Transkripterfassung;

internal sealed class TranskripterfassungRepository(string verbindungszeichenfolge)
{
    private readonly SqlZugriff _zugriff = new();

    internal Task<int> WertKopierenAsync(SqlTransaktion tx, int vorlageId, int boardId, int benutzerId,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        const string KopiereVorlagenwert = """
            INSERT INTO dbo.BoardTranskriptwert (BoardId, Erfassen, GesetztAm, GesetztVonBenutzerId)
                 SELECT @BoardId, Erfassen, @Jetzt, @BenutzerId
                   FROM dbo.BoardTranskriptwert
                  WHERE BoardId = @VorlageId;
            """;
        Abfrageparameter[] parameter =
        [
            new("@VorlageId", vorlageId), new("@BoardId", boardId), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId)
        ];
        return tx.FuehreAusAsync(KopiereVorlagenwert, parameter, ct);
    }

    internal async Task<Transkriptvorgabestand> LiesVorgabeAsync(CancellationToken ct)
    {
        const string sql = """
            SELECT v.Erfassen, v.GesetztAm, v.GesetztVonBenutzerId, p.Kuerzel
              FROM dbo.Transkriptvorgabe v
              LEFT JOIN dbo.Benutzer      b ON b.Id = v.GesetztVonBenutzerId
              LEFT JOIN dbo.Person        p ON p.Id = b.PersonId
             WHERE v.Id = 1;
            """;
        var zeilen = await _zugriff.MitVerbindungAsync(verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(sql, [], LiesVorgabe, ct), ct);
        return zeilen.Single();
    }

    // Gibt den bisherigen Wert zurück, wenn die Vorgabe sich geändert hat; null, wenn sie schon so stand (dann bleiben Setzer und Zeitpunkt).
    // Ein einziges bedingtes UPDATE: bei zwei gleichzeitigen Setzern gewinnt der letzte, und der bisherige Wert gehört genau zu dieser Änderung.
    internal async Task<bool?> SetzeVorgabeAsync(bool erfassen, int benutzerId, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        const string sql = """
            UPDATE dbo.Transkriptvorgabe
               SET Erfassen = @Erfassen,
                   GesetztAm = @Zeitpunkt,
                   GesetztVonBenutzerId = @BenutzerId
            OUTPUT deleted.Erfassen
             WHERE Id = 1
               AND Erfassen <> @Erfassen;
            """;
        Abfrageparameter[] parameter = [new("@Erfassen", erfassen), new("@Zeitpunkt", zeitpunkt), new("@BenutzerId", benutzerId)];
        var bisherige = await _zugriff.MitVerbindungAsync(verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(sql, parameter, leser => leser.GetBoolean(0), ct), ct);
        if (bisherige.Count == 0)
        {
            return null;
        }

        return bisherige.Single();
    }

    // Nur Boards mit eigenem Wert stehen im Ergebnis; ein fehlendes Board ist ungesetzt.
    internal async Task<IReadOnlyDictionary<int, bool>> LiesBoardwerteAsync(IReadOnlyCollection<int> boardIds, CancellationToken ct)
    {
        var boardwerte = $$"""
            SELECT w.BoardId, w.Erfassen
              FROM dbo.BoardTranskriptwert w
              JOIN dbo.Board b ON b.Id = w.BoardId
              JOIN OPENJSON(@BoardIds) WITH (BoardId INT '$') ids ON ids.BoardId = w.BoardId
             WHERE {{Boardzustand.NichtGeloescht("b")}};
            """;
        Abfrageparameter[] parameter = [new("@BoardIds", System.Text.Json.JsonSerializer.Serialize(boardIds))];
        var zeilen = await _zugriff.MitVerbindungAsync(verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(boardwerte, parameter, leser => (BoardId: leser.GetInt32(0), Erfassen: leser.GetBoolean(1)), ct), ct);
        return zeilen.ToDictionary(zeile => zeile.BoardId, zeile => zeile.Erfassen);
    }

    // Unter der Sperre der Boardzeile (Boardeinstellungszugang): die Zeile des Boards mit UPDLOCK lesen; ungesetzt ist null. Die einzige Lesung, auf der eine Schreibung dieses Weges beruht.
    internal async Task<bool?> LiesBoardwertUnterSperreAsync(SqlTransaktion tx, int boardId, CancellationToken ct)
    {
        const string SperreBoardwert = """
            SELECT Erfassen
              FROM dbo.BoardTranskriptwert WITH (UPDLOCK, ROWLOCK)
             WHERE BoardId = @BoardId;
            """;
        var zeilen = await tx.LiesAsync(SperreBoardwert, [new("@BoardId", boardId)], leser => leser.GetBoolean(0), ct);
        if (zeilen.Count == 0)
        {
            return null;
        }

        return zeilen.Single();
    }

    // Der Wert der Vorgabe der Instanz in derselben Transaktion: mit dem Wert des Boards ein Bild, aus dem der Stand der Handlung entsteht.
    internal async Task<bool> LiesVorgabewertAsync(SqlTransaktion tx, CancellationToken ct)
    {
        const string sql = """
            SELECT Erfassen
              FROM dbo.Transkriptvorgabe
             WHERE Id = 1;
            """;
        var zeilen = await tx.LiesAsync(sql, [], leser => leser.GetBoolean(0), ct);
        return zeilen.Single();
    }

    // Ändert die Zeile des Boards, fehlt sie, legt sie an: nur unter der Sperre der Boardzeile aufgerufen, die Boardzeile wird nie geschrieben.
    internal async Task SetzeBoardwertAsync(SqlTransaktion tx, int boardId, bool erfassen, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        const string aendere = """
            UPDATE dbo.BoardTranskriptwert
               SET Erfassen = @Erfassen, GesetztAm = @Jetzt, GesetztVonBenutzerId = @BenutzerId
             WHERE BoardId = @BoardId;
            """;
        const string lege = """
            INSERT INTO dbo.BoardTranskriptwert (BoardId, Erfassen, GesetztAm, GesetztVonBenutzerId)
                 VALUES (@BoardId, @Erfassen, @Jetzt, @BenutzerId);
            """;
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@Erfassen", erfassen), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId)];
        var geaendert = await tx.FuehreAusAsync(aendere, parameter, ct);
        if (geaendert == 0)
        {
            await tx.FuehreAusAsync(lege, parameter, ct);
        }
    }

    // „Zurück auf die Vorgabe“ heißt: die Zeile ist weg. Es wird nie der heutige Vorgabewert als eigener Wert geschrieben.
    internal Task<int> LoescheBoardwertAsync(SqlTransaktion tx, int boardId, CancellationToken ct)
    {
        const string sql = """
            DELETE dbo.BoardTranskriptwert
             WHERE BoardId = @BoardId;
            """;
        return tx.FuehreAusAsync(sql, [new("@BoardId", boardId)], ct);
    }

    private static Transkriptvorgabestand LiesVorgabe(SqlDataReader leser)
    {
        DateTimeOffset? gesetztAm = null;
        Transkriptsetzer? setzer = null;
        var hatSetzer = !leser.IsDBNull(1);
        if (hatSetzer)
        {
            gesetztAm = leser.GetDateTimeOffset(1);
            setzer = new Transkriptsetzer(leser.GetInt32(2), leser.GetString(3));
        }

        return new Transkriptvorgabestand(leser.GetBoolean(0), gesetztAm, setzer);
    }
}
