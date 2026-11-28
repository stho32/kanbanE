using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Datenzugriff;

public sealed class SqlZugriff
{
    public async Task<T> MitVerbindungAsync<T>(string verbindungszeichenfolge, Func<SqlVerbindung, Task<T>> aktion, CancellationToken ct = default)
    {
        await using var verbindung = new SqlVerbindung(verbindungszeichenfolge);
        await verbindung.OeffnenAsync(ct);
        return await aktion(verbindung);
    }
}
