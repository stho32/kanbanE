using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Schaltet die eigene Test-Datenbank einer Testinstanz aus und wieder ein (nie eine fremde, nie den Container).
internal static class Datenbankzustand
{
    public static Task SchalteAusAsync(string datenbank) => AendereAsync(datenbank, "OFFLINE WITH ROLLBACK IMMEDIATE");

    public static Task SchalteEinAsync(string datenbank) => AendereAsync(datenbank, "ONLINE");

    private static async Task AendereAsync(string datenbank, string zustand)
    {
        var istEigeneTestdatenbank = datenbank.StartsWith(Testdatenbank.Praefix, StringComparison.Ordinal) && datenbank.All(zeichen => char.IsAsciiLetterOrDigit(zeichen) || zeichen == '_');
        if (!istEigeneTestdatenbank)
        {
            throw new InvalidOperationException($"Nur eine Test-Datenbank mit dem Präfix {Testdatenbank.Praefix} darf geschaltet werden: {datenbank}");
        }

        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = $"ALTER DATABASE [{datenbank}] SET {zustand}";
        await befehl.ExecuteNonQueryAsync();
    }
}
