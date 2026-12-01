using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards;

// Haken ohne Testschnittstelle im Repository: Ein Trigger der Test-Datenbank hält das Anlegen einer vorgemerkten Aufgabe nach dem
// Platz und vor der Nummer an (der Zugang steht zwischen beiden), bis der Test die Haltezeile in dbo.HakenProbe freigibt.
// Die Haltezeile wird ohne Sperre gelesen, damit der Haken selbst nichts blockiert.
internal static class OffenesAnlegen
{
    private static readonly TimeSpan Frist = TimeSpan.FromSeconds(5);

    public static async Task InstalliereAsync(string verbindung)
    {
        await Datenbank.FuehreAusAsync(verbindung, "CREATE TABLE dbo.HakenProbe (AufgabeId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY, Frei BIT NOT NULL);");
        await Datenbank.FuehreAusAsync(verbindung, """
            CREATE TRIGGER dbo.TR_HakenProbe ON dbo.Spaltenwechsel AFTER INSERT
            AS
            BEGIN
                WHILE EXISTS (SELECT 1 FROM dbo.HakenProbe h WITH (NOLOCK) JOIN inserted i ON i.AufgabeId = h.AufgabeId WHERE h.Frei = 0)
                BEGIN
                    WAITFOR DELAY '00:00:00.050';
                END;
            END;
            """);
    }

    public static Task MerkeVorAsync(string verbindung, Guid aufgabe) =>
        Datenbank.FuehreAusAsync(verbindung, $"INSERT INTO dbo.HakenProbe (AufgabeId, Frei) VALUES ('{aufgabe}', 0);");

    public static Task GibFreiAsync(string verbindung) =>
        Datenbank.FuehreAusAsync(verbindung, "UPDATE dbo.HakenProbe SET Frei = 1;");

    // Das Anlegen hat seinen Platz und hängt im Haken; ohne beides in der Frist war es schon vorher am Ende.
    public static async Task WarteBisAmHakenAsync(string verbindung, Guid aufgabe, Task anlegen)
    {
        var ablauf = DateTime.UtcNow + Frist;
        while (DateTime.UtcNow < ablauf)
        {
            Assert.That(anlegen.IsCompleted, Is.False, "das Anlegen darf vor der Freigabe nicht fertig sein");
            var plaetze = await Datenbank.ZaehleAsync(verbindung, $"SELECT COUNT(*) FROM dbo.Platz WITH (NOLOCK) WHERE AufgabeId = '{aufgabe}'");
            var haengtImHaken = await Datenbank.ZaehleAsync(verbindung,
                "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE wait_type = N'WAITFOR' AND database_id = DB_ID()");
            if (plaetze == 1 && haengtImHaken == 1)
            {
                return;
            }

            await Task.Delay(20);
        }

        Assert.Fail("das Anlegen erreichte den Haken nicht");
    }
}
