using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Datenzugriff;

internal static class SqlVerklemmung
{
    private const int FehlernummerOpfer = 1205;

    // Der Server hat die Transaktion als Opfer einer Verklemmung abgebrochen und zurückgerollt: nichts davon ist geschrieben, ein neuer Versuch ist erlaubt.
    public static bool IstOpfer(Exception fehler) => fehler is SqlException { Number: FehlernummerOpfer };
}
