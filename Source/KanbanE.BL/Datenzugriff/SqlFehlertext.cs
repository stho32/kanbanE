using KanbanE.BL.Start;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Datenzugriff;

internal static class SqlFehlertext
{
    public static string ErsteZeileOhneZugangsdaten(Exception fehler, string verbindungszeichenfolge)
    {
        var fehlenVerbindungsdaten = string.IsNullOrWhiteSpace(verbindungszeichenfolge);
        if (fehlenVerbindungsdaten)
        {
            return "Verbindungszeichenkette fehlt.";
        }

        SqlConnectionStringBuilder verbindungsdaten;
        try
        {
            verbindungsdaten = new SqlConnectionStringBuilder(verbindungszeichenfolge);
        }
        catch (Exception fehlerImFormat) when (fehlerImFormat is ArgumentException or FormatException)
        {
            return "Verbindungszeichenkette ungültig.";
        }

        const string ersetzt = "[geschützt]";
        var text = fehler.Message.Replace(verbindungszeichenfolge, ersetzt, StringComparison.Ordinal);
        var hatPasswort = verbindungsdaten.Password.Length > 0;
        if (hatPasswort)
        {
            text = text.Replace(verbindungsdaten.Password, ersetzt, StringComparison.Ordinal);
        }

        var ersteZeile = Startausgang.ErsteZeile(text);
        var ursacheFehlt = ersteZeile.Length == 0;
        if (ursacheFehlt)
        {
            return "Keine weitere Ursache verfügbar.";
        }

        return ersteZeile;
    }
}
