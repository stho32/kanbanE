using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace KanbanE.Host.Konfiguration;

public sealed class KonfigurationLeser
{
    public Konfiguration Lies(IConfiguration quelle)
    {
        var datenbank = quelle["datenbank"];
        if (string.IsNullOrWhiteSpace(datenbank))
        {
            throw new InvalidOperationException("Konfiguration: der Schlüssel datenbank fehlt.");
        }

        var adresse = quelle["adresse"];
        if (string.IsNullOrWhiteSpace(adresse))
        {
            adresse = "127.0.0.1";
        }

        var portText = quelle["port"];
        if (string.IsNullOrWhiteSpace(portText))
        {
            throw new InvalidOperationException("Konfiguration: der Schlüssel port fehlt.");
        }

        var istPortzahl = int.TryParse(portText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var port);
        var istPortImBereich = port is >= 1 and <= 65535;
        if (!istPortzahl || !istPortImBereich)
        {
            throw new InvalidOperationException($"Konfiguration: der Port {portText} ist keine Zahl zwischen 1 und 65535.");
        }

        return new Konfiguration(datenbank, adresse, port);
    }
}
