using KanbanE.BL.Start;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Datenzugriff;

internal static class SqlFehlertext
{
    // 0x80090325 (SEC_E_UNTRUSTED_ROOT): der Handshake scheitert am Zertifikat. Die Sprache der Meldung ändert sich, diese Nummer nicht;
    // auch ein Servername, der nicht zum Zertifikat passt, endet mit ihr.
    private const int ZertifikatWirdNichtVertraut = -2146893019;

    public const string Zertifikathinweis =
        "Hinweis: Das Zertifikat des SQL Servers wird nicht vertraut oder sein Name passt nicht zu Server=; siehe LIESMICH.md, Abschnitt Zertifikat des SQL Servers.";

    public static bool ScheitertAmZertifikat(Exception fehler)
    {
        for (var aktuell = fehler; aktuell is not null; aktuell = aktuell.InnerException)
        {
            var istZertifikatsfehler = aktuell is SqlException sql && sql.Number == ZertifikatWirdNichtVertraut;
            if (istZertifikatsfehler)
            {
                return true;
            }
        }

        return false;
    }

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
