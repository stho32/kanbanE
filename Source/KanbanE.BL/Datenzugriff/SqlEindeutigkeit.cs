using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Datenzugriff;

internal static class SqlEindeutigkeit
{
    // Der Servertext setzt je nach Sprache einfache oder doppelte Anführungszeichen um den Schlüsselnamen,
    // darum zählen die Fehlernummer und der nackte Name.
    public static bool WurdeVerletzt(SqlException fehler, string schluessel) =>
        fehler.Number is 2601 or 2627 && fehler.Message.Contains(schluessel, StringComparison.Ordinal);
}
