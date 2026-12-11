using KanbanE.BL.Datenzugriff;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class SpaltenmenueBestand
{
    public static async Task ErgaenzeSpaltenAsync(string verbindung, string slug, string[] namen)
    {
        var board = await Datenbankleser.BoardIdAsync(verbindung, slug);
        var benutzer = await Datenbankleser.BenutzerIdAsync(verbindung, "mira");
        const string sql = """
            INSERT INTO dbo.Spalte (BoardId, Name, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES (@BoardId, @Name, @Position, SYSDATETIMEOFFSET(), @BenutzerId, SYSDATETIMEOFFSET(), @BenutzerId);
            """;

        for (var index = 0; index < namen.Length; index++)
        {
            await new SqlZugriff().MitVerbindungAsync(verbindung, db => db.FuehreAusAsync(sql, [
                new("@BoardId", board), new("@Name", namen[index]), new("@Position", index + 4), new("@BenutzerId", benutzer)], default));
        }
    }
}
