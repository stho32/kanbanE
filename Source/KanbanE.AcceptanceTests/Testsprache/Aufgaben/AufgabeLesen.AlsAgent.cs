using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

internal sealed partial class AufgabeLesen
{
    // R00111 K14: der Agent entw (mit gegebenem Namen) hat über den Key von mi kommentiert und den Fortschritt gesetzt, mi hat selbst kommentiert. Die Zeilen
    // stehen so in der Datenbank, wie die Schreibwege sie hinterlassen (Person entw, Benutzer mi); den Schreibweg prüft AlsAgentHandlungTests.
    public async Task GegebenEinAgentHandeltUeberDenKeyVonMiAsync(Guid aufgabe, string agentenname)
    {
        await using var verbindung = new SqlConnection(Testdatenbank);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'entw', @Name, 2, SYSDATETIMEOFFSET());

            INSERT INTO dbo.AufgabeKommentar (AufgabeId, Text, Zeitpunkt, GeschriebenAm, BenutzerId, PersonId)
                 SELECT @Aufgabe, N'Build grün', SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), b.Id, a.Id
                   FROM dbo.Benutzer b
                  CROSS JOIN dbo.Person a
                  WHERE b.Anmeldename = N'mi'
                    AND a.Kuerzel     = N'entw';

            INSERT INTO dbo.AufgabeKommentar (AufgabeId, Text, Zeitpunkt, GeschriebenAm, BenutzerId, PersonId)
                 SELECT @Aufgabe, N'Freigabe', SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), b.Id, b.PersonId
                   FROM dbo.Benutzer b
                  WHERE b.Anmeldename = N'mi';

            INSERT INTO dbo.AufgabeFortschritt (AufgabeId, Prozent, Kurzstatus, GesetztAm, GesetztVonBenutzerId, GesetztVonPersonId)
                 SELECT @Aufgabe, 75, N'Tests laufen', SYSDATETIMEOFFSET(), b.Id, a.Id
                   FROM dbo.Benutzer b
                  CROSS JOIN dbo.Person a
                  WHERE b.Anmeldename = N'mi'
                    AND a.Kuerzel     = N'entw';
            """;
        befehl.Parameters.AddWithValue("@Aufgabe", aufgabe);
        befehl.Parameters.AddWithValue("@Name", agentenname);
        await befehl.ExecuteNonQueryAsync();
    }
}
