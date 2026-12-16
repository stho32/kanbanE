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
        var keyAnfragen = LiesGanzeZahl(quelle, "key-anfragen-je-sekunde", Konfiguration.StandardKeyAnfragenJeSekunde, 1, Grenzen.GroessteKeyAnfragen);
        var stroeme = LiesGanzeZahl(quelle, "benutzer-stroeme", Konfiguration.StandardBenutzerStroeme, 1, Grenzen.GroessteBenutzerStroeme);
        var keyStroeme = LiesGanzeZahl(quelle, "benutzer-key-stroeme", Konfiguration.StandardBenutzerKeyStroeme, 1, Grenzen.GroessteBenutzerStroeme);
        PruefeKopplung(stroeme, keyStroeme);
        return new Konfiguration(datenbank, adresse, port, LiesProtokoll(quelle, konfigurationspfad), LiesHerzschlag(quelle), keyAnfragen, stroeme, keyStroeme);
    }

    private static class Grenzen
    {
        public const int GroessteKeyAnfragen = 1000;
        public const int GroessteBenutzerStroeme = 100;
    }

    // Ein Wert aus der Einstellung: nicht angegeben oder null gilt als Standard (die Startzeile flut.grenzen zeigt den wirksamen Wert), alles andere nur als ganze Zahl in der Spanne.
    // Eine Liste oder ein Objekt an dieser Stelle (`[20]`) ist keine Zahl und verweigert den Start, statt still den Standard zu lassen.
    private static int LiesGanzeZahl(IConfiguration quelle, string schluessel, int standard, int kleinster, int groesster)
    {
        var text = quelle[schluessel];
        var hatUntereintraege = quelle.GetSection(schluessel).GetChildren().Any();
        if (text is null && !hatUntereintraege)
        {
            return standard;
        }

        var istGanzeZahl = int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var zahl);
        var istInDerSpanne = zahl >= kleinster && zahl <= groesster;
        var istUngueltig = hatUntereintraege || !istGanzeZahl || !istInDerSpanne;
        if (istUngueltig)
        {
            throw new StartVerweigertException(Startcode.Konfiguration, $"Konfiguration: der Schlüssel {schluessel} muss eine ganze Zahl zwischen {kleinster} und {groesster} sein.");
        }

        return zahl;
    }

    // Die Key-Grenze darf die Gesamtgrenze nicht überschreiten; geprüft wird der zusammengesetzte Wert aus Datei, Umgebung und Befehlszeile, nie je Quelle.
    private static void PruefeKopplung(int stroeme, int keyStroeme)
    {
        if (keyStroeme > stroeme)
        {
            throw new StartVerweigertException(Startcode.Konfiguration,
                $"Konfiguration: der Schlüssel benutzer-key-stroeme ({keyStroeme}) darf den Schlüssel benutzer-stroeme ({stroeme}) nicht übersteigen.");
        }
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
