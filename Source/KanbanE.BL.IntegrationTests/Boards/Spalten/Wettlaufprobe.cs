using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Spalten;

// Das Zusammentreffen von „Spalte entfernen“ und einem Schreiber von Karten (ADR-0078 Entscheidung 5, revidiert), in beiden Haken-Reihenfolgen:
//  - Schreiber zuerst: der Schreiber hat die Spalte gelesen (Lesesperre S) und hängt am Haken, bevor er den Platz schreibt; das Entfernen läuft los und muss
//    an der Spaltenzeile auf ihn warten (X verträgt S nicht — U täte es), zählt danach den Platz → 409 nicht-leer, die Karte liegt in der aktiven Spalte.
//  - Entfernen zuerst: das Entfernen hat gezählt und hängt am Haken nach der Zählung; der Schreiber läuft los, muss an der Spaltenzeile warten und liest danach
//    „entfernt“ → abgewiesen, kein Platz.
// Der Haken im Schreiber ist ein Trigger auf dbo.Aufgabe (Anlegen und Ausgliedern: Aufgabe wird vor dem Platz geschrieben) oder der Haken des Bewegens.
internal static class Wettlaufprobe
{
    private static readonly TimeSpan Frist = TimeSpan.FromSeconds(10);

    public static async Task InstalliereAsync(string verbindung)
    {
        await Datenbank.FuehreAusAsync(verbindung, "CREATE TABLE dbo.SpaltenHaken (AufgabeId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY, Frei BIT NOT NULL);");
        await Datenbank.FuehreAusAsync(verbindung, """
            CREATE TRIGGER dbo.TR_SpaltenHaken ON dbo.Aufgabe AFTER INSERT
            AS
            BEGIN
                WHILE EXISTS (SELECT 1 FROM dbo.SpaltenHaken h WITH (NOLOCK) JOIN inserted i ON i.Id = h.AufgabeId WHERE h.Frei = 0)
                BEGIN
                    WAITFOR DELAY '00:00:00.020';
                END;
            END;
            """);
    }

    // schreibe: (Zielspalte, Kennung, Haken nach dem Lesen der Spalte) → wurde die Karte angenommen?
    // entferne: (Spalte, Haken nach der Zählung) → Ergebnis des Entfernens
    public static async Task<Lauf> SchreiberZuerstAsync(string verbindung, int spalte, Guid kennung,
        Func<int, Guid, Func<Task>, Task<bool>> schreibe, Func<int, Func<CancellationToken, Task>?, Task<Spaltenergebnis>> entferne)
    {
        await Datenbank.FuehreAusAsync(verbindung, $"INSERT INTO dbo.SpaltenHaken (AufgabeId, Frei) VALUES ('{kennung}', 0);");
        var amHaken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var schreiber = Task.Run(() => schreibe(spalte, kennung, async () =>
        {
            amHaken.SetResult();
            await frei.Task;
        }));
        await WarteBisAmHakenAsync(verbindung, kennung, amHaken.Task, schreiber);
        var entfernen = Task.Run(() => entferne(spalte, null));
        Assert.That(await Warteschlange.WarteBisBlockiertAsync(verbindung, entfernen), Is.True, "das Entfernen muss auf den Schreiber warten");
        await Datenbank.FuehreAusAsync(verbindung, "UPDATE dbo.SpaltenHaken SET Frei = 1;");
        frei.SetResult();
        var ergebnis = await entfernen.WaitAsync(Frist);
        return new Lauf(ergebnis, await schreiber.WaitAsync(Frist));
    }

    public static async Task<Lauf> EntfernenZuerstAsync(string verbindung, int spalte, Guid kennung,
        Func<int, Guid, Func<Task>, Task<bool>> schreibe, Func<int, Func<CancellationToken, Task>?, Task<Spaltenergebnis>> entferne)
    {
        var gezaehlt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entfernen = Task.Run(() => entferne(spalte, async ct =>
        {
            gezaehlt.SetResult();
            await frei.Task.WaitAsync(ct);
        }));
        await gezaehlt.Task.WaitAsync(Frist);
        var schreiber = Task.Run(() => schreibe(spalte, kennung, () => Task.CompletedTask));
        Assert.That(await Warteschlange.WarteBisBlockiertAsync(verbindung, schreiber), Is.True, "der Schreiber muss auf das Entfernen warten");
        frei.SetResult();
        var ergebnis = await entfernen.WaitAsync(Frist);
        return new Lauf(ergebnis, await schreiber.WaitAsync(Frist));
    }

    public static Task<int> PlaetzeAufEntferntenSpaltenAsync(string verbindung) =>
        Datenbank.ZaehleAsync(verbindung, """
            SELECT COUNT(*)
              FROM dbo.Platz p
              JOIN dbo.Spalte s ON s.Id = p.SpalteId
             WHERE s.EntferntAm IS NOT NULL;
            """);

    // Der Schreiber hat seinen Haken erreicht: seine Aufgabe steht (Trigger) oder der Haken des Bewegens hat gemeldet — und er hängt.
    private static async Task WarteBisAmHakenAsync(string verbindung, Guid kennung, Task haken, Task schreiber)
    {
        var ablauf = DateTime.UtcNow + Frist;
        while (DateTime.UtcNow < ablauf)
        {
            Assert.That(schreiber.IsCompleted, Is.False, "der Schreiber darf vor der Freigabe nicht fertig sein");
            var hatAufgabe = await Datenbank.ZaehleAsync(verbindung, $"SELECT COUNT(*) FROM dbo.Aufgabe WITH (NOLOCK) WHERE Id = '{kennung}';");
            var haengtImTrigger = await Datenbank.ZaehleAsync(verbindung,
                "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE wait_type = N'WAITFOR' AND database_id = DB_ID();");
            if (haken.IsCompleted || (hatAufgabe == 1 && haengtImTrigger == 1))
            {
                return;
            }

            await Task.Delay(20);
        }

        Assert.Fail("der Schreiber erreichte den Haken nicht");
    }

    internal sealed record Lauf(Spaltenergebnis Entfernen, bool KarteAngenommen);
}
