using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Datenzugriff;

internal static class SqlEindeutigkeit
{
    public static bool WurdeVerletzt(SqlException fehler, string schluessel) =>
        fehler.Number is 2601 or 2627 && fehler.Message.Contains($"'{schluessel}'", StringComparison.Ordinal);
}
