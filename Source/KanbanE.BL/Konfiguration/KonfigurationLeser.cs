using System.Globalization;
using KanbanE.BL.Start;
using Microsoft.Extensions.Configuration;

namespace KanbanE.BL.Konfiguration;

public sealed class KonfigurationLeser
{
    public Konfiguration Lies(IConfiguration quelle)
    {
        var datenbank = LiesPflichtwert(quelle, "datenbank");
        var adresse = quelle["adresse"];
        if (string.IsNullOrWhiteSpace(adresse))
        {
            adresse = "127.0.0.1";
        }

        var portText = LiesPflichtwert(quelle, "port");
        return new Konfiguration(datenbank, adresse, LiesPort(portText));
    }

    private static string LiesPflichtwert(IConfiguration quelle, string schluessel)
    {
        var wert = quelle[schluessel];
        if (string.IsNullOrWhiteSpace(wert))
        {
            throw new StartVerweigertException(Startcode.Konfiguration, $"Konfiguration: der Schlüssel {schluessel} fehlt.");
        }

        return wert;
    }

    private static int LiesPort(string portText)
    {
        const int kleinsterPort = 1;
        const int groessterPort = 65535;
        var istPortzahl = int.TryParse(portText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var port);
        var istPortImBereich = port is >= kleinsterPort and <= groessterPort;
        var istPortUngueltig = !istPortzahl || !istPortImBereich;
        if (istPortUngueltig)
        {
            throw new StartVerweigertException(Startcode.Konfiguration, $"Konfiguration: der Schlüssel port muss eine Zahl zwischen {kleinsterPort} und {groessterPort} sein.");
        }

        return port;
    }
}
