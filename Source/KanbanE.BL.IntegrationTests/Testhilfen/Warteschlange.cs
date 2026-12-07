namespace KanbanE.BL.IntegrationTests.Testhilfen;

internal static class Warteschlange
{
    // Ein Aufruf, der auf eine Sperre wartet, steht in der Datenbank als blockierte Anfrage; sein Task ist nicht fertig.
    public static async Task<bool> WarteBisBlockiertAsync(string verbindung, Task wartender)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!frist.IsCancellationRequested)
        {
            var blockiert = await Datenbank.ZaehleAsync(verbindung,
                "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id <> 0 AND database_id = DB_ID();");
            if (blockiert > 0)
            {
                return !wartender.IsCompleted;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(20));
        }

        return false;
    }
}
