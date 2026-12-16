using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Spaltenwechsel;

// Der Lesezugang auf dbo.Spaltenwechsel (ADR-0111, R4: nur diese Tabelle): die Seite eines Boards in der Folge (Zeitpunkt, Nr), höchstens limit + 1 Zeilen, über IX_Spaltenwechsel_Board_Zeitpunkt.
// Jeder Wert des Aufrufers ist ein Parameter; der Text der Abfrage hängt nur davon ab, WELCHE Filter gesetzt sind, nie von ihrem Wert. Die Zeiten vergleicht SQL als Augenblick (UTC), nie als Text.
internal sealed class WechselRepository
{
    private static string SeitenabfrageFuer(Wechselabfrage abfrage)
    {
        var bedingungen = new List<string> { "w.BoardId = @BoardId" };
        if (abfrage.Nach is not null)
        {
            bedingungen.Add("w.Zeitpunkt >= @NachZeitpunkt AND (w.Zeitpunkt > @NachZeitpunkt OR w.Nr > @NachNr)");
        }

        if (abfrage.Aufgabe is not null)
        {
            bedingungen.Add("w.AufgabeId = @Aufgabe");
        }

        if (abfrage.Ab is not null)
        {
            bedingungen.Add("w.Zeitpunkt >= @Ab");
        }

        if (abfrage.Bis is not null)
        {
            bedingungen.Add("w.Zeitpunkt < @Bis");
        }

        if (abfrage.NachSpalte is not null)
        {
            bedingungen.Add("w.NachSpalteId = @NachSpalte");
        }

        return $$"""
            SELECT TOP (@LimitMitFortsetzung) w.Nr, w.AufgabeId, w.VonSpalteId, w.NachSpalteId, w.Zeitpunkt, w.GeschriebenAm, w.Nachgetragen, w.BenutzerId, w.PersonId
              FROM dbo.Spaltenwechsel w
             WHERE {{string.Join("\n               AND ", bedingungen)}}
             ORDER BY w.Zeitpunkt, w.Nr;
            """;
    }

    public async Task<List<Wechselzeile>> LiesSeiteAsync(SqlVerbindung sql, int boardId, Wechselabfrage abfrage, CancellationToken ct)
    {
        var parameter = new List<Abfrageparameter> { new("@BoardId", boardId), new("@LimitMitFortsetzung", abfrage.Limit + 1) };
        AddWennGesetzt(parameter, "@NachZeitpunkt", abfrage.Nach?.Zeitpunkt);
        AddWennGesetzt(parameter, "@NachNr", abfrage.Nach?.Nr);
        AddWennGesetzt(parameter, "@Aufgabe", abfrage.Aufgabe);
        AddWennGesetzt(parameter, "@Ab", abfrage.Ab);
        AddWennGesetzt(parameter, "@Bis", abfrage.Bis);
        AddWennGesetzt(parameter, "@NachSpalte", abfrage.NachSpalte);
        return await sql.LiesAsync(SeitenabfrageFuer(abfrage), parameter, leser => new Wechselzeile(leser.GetInt64(0), leser.GetGuid(1),
            leser.IsDBNull(2) ? null : leser.GetInt32(2), leser.GetInt32(3), leser.GetDateTimeOffset(4), leser.GetDateTimeOffset(5), leser.GetBoolean(6),
            leser.GetInt32(7), leser.IsDBNull(8) ? null : leser.GetInt32(8)), ct);
    }

    private static void AddWennGesetzt(List<Abfrageparameter> parameter, string name, object? wert)
    {
        if (wert is not null)
        {
            parameter.Add(new(name, wert));
        }
    }
}
