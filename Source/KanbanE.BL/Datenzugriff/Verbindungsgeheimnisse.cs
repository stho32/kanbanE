using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Datenzugriff;

public static class Verbindungsgeheimnisse
{
    public static IReadOnlyList<string> Aus(string verbindungszeichenfolge)
    {
        var fehlenVerbindungsdaten = string.IsNullOrWhiteSpace(verbindungszeichenfolge);
        if (fehlenVerbindungsdaten)
        {
            return [];
        }

        var passwort = LiesPasswort(verbindungszeichenfolge);
        var hatPasswort = passwort.Length > 0;
        if (hatPasswort)
        {
            return [verbindungszeichenfolge, passwort];
        }

        return [verbindungszeichenfolge];
    }

    private static string LiesPasswort(string verbindungszeichenfolge)
    {
        try
        {
            return new SqlConnectionStringBuilder(verbindungszeichenfolge).Password;
        }
        catch (Exception fehler) when (fehler is ArgumentException or FormatException)
        {
            return "";
        }
    }
}
