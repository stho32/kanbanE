using System.Globalization;
using KanbanE.BL.Start;
using Microsoft.Extensions.Configuration;

namespace KanbanE.BL.Konfiguration;

public sealed class KonfigurationLeser
{
    public Konfiguration Lies(IConfiguration quelle, string konfigurationspfad)
    {
        var datenbank = LiesPflichtwert(quelle, "datenbank");
        var adresse = quelle["adresse"];
        if (string.IsNullOrWhiteSpace(adresse))
        {
            adresse = "127.0.0.1";
        }

        var portText = LiesPflichtwert(quelle, "port");
        var port = LiesPort(portText);
        return new Konfiguration(datenbank, adresse, port, LiesProtokoll(quelle, konfigurationspfad), LiesHerzschlag(quelle));
    }

    private static int LiesHerzschlag(IConfiguration quelle)
    {
        var text = quelle["herzschlag"];
        var istNichtAngegeben = text is null;
        if (istNichtAngegeben)
        {
            return Konfiguration.StandardHerzschlagInSekunden;
        }

        var istGanzeZahl = int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var sekunden);
        var istInDerSpanne = sekunden is >= Konfiguration.KleinsterHerzschlagInSekunden and <= Konfiguration.GroessterHerzschlagInSekunden;
        var istUngueltig = !istGanzeZahl || !istInDerSpanne;
        if (istUngueltig)
        {
            throw new StartVerweigertException(Startcode.Konfiguration,
                $"Konfiguration: der Schlüssel herzschlag muss eine ganze Zahl zwischen {Konfiguration.KleinsterHerzschlagInSekunden} und {Konfiguration.GroessterHerzschlagInSekunden} sein.");
        }

        return sekunden;
    }

    private static Protokolleinstellungen LiesProtokoll(IConfiguration quelle, string konfigurationspfad)
    {
        var konfigurationsordner = Path.GetDirectoryName(Path.GetFullPath(konfigurationspfad))!;
        var ordner = quelle["log-ordner"];
        if (string.IsNullOrWhiteSpace(ordner))
        {
            ordner = "log";
        }

        return new Protokolleinstellungen(Path.GetFullPath(ordner, konfigurationsordner), LiesStufe(quelle["log-stufe"]));
    }

    private static Protokollstufe LiesStufe(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Protokollstufe.Information;
        }

        var stufe = text.Trim().ToLowerInvariant() switch
        {
            "debug" => Protokollstufe.Debug,
            "information" => Protokollstufe.Information,
            "warning" => Protokollstufe.Warning,
            "error" => Protokollstufe.Error,
            _ => (Protokollstufe?)null
        };
        if (stufe is null)
        {
            throw new StartVerweigertException(Startcode.Konfiguration, "Konfiguration: der Schlüssel log-stufe muss Debug, Information, Warning oder Error sein.");
        }

        return stufe.Value;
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
