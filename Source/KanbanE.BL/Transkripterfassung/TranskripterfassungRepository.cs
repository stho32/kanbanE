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
