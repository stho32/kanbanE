using System.Net;
using KanbanE.BL.Ablage;
using System.Net.Sockets;

namespace KanbanE.BL.Instanz;

public sealed class InstanzInteractor
{
    private readonly string _adresse;
    private readonly int _port;
    private readonly string _version;

    public InstanzInteractor(string adresse, int port, string version)
    {
        _adresse = adresse;
        _port = port;
        _version = version;
    }

    public Instanzauskunft Auskunft(Gesundheit gesundheit)
    {
        return new Instanzauskunft(Adresse(), _version, NameDerEinrichtung(gesundheit.Einrichtung), NameDerDatenbank(gesundheit.Datenbank), NameDerAblage(gesundheit.Ablage));
    }

    public string Adresse()
    {
        return $"https://{HostteilDerAdresse()}:{_port}";
    }

    private static string NameDerEinrichtung(Einrichtungsschritt? einrichtung)
    {
        switch (einrichtung)
        {
            case null:
                return "unbekannt";
            case Einrichtungsschritt.Offen:
                return "offen";
            case Einrichtungsschritt.Ablage:
                return "ablage";
            case Einrichtungsschritt.Abgeschlossen:
                return "abgeschlossen";
            default:
                throw new ArgumentOutOfRangeException(nameof(einrichtung), einrichtung, "Unbekannter Einrichtungszustand.");
        }
    }

    private static string NameDerDatenbank(Datenbankgesundheit datenbank)
    {
        switch (datenbank)
        {
            case Datenbankgesundheit.Ok:
                return "ok";
            case Datenbankgesundheit.Fehler:
                return "fehler";
            default:
                throw new ArgumentOutOfRangeException(nameof(datenbank), datenbank, "Unbekannter Datenbankzustand.");
        }
    }

    private static string NameDerAblage(Ablagegesundheit ablage)
    {
        switch (ablage)
        {
            case Ablagegesundheit.Offen:
                return "offen";
            case Ablagegesundheit.Ok:
                return "ok";
            case Ablagegesundheit.Fehler:
                return "fehler";
            default:
                throw new ArgumentOutOfRangeException(nameof(ablage), ablage, "Unbekannter Ablagezustand.");
        }
    }

    private string HostteilDerAdresse()
    {
        var istIpv6Adresse = IPAddress.TryParse(_adresse, out var ipAdresse) && ipAdresse.AddressFamily == AddressFamily.InterNetworkV6;
        if (istIpv6Adresse)
        {
            return $"[{_adresse}]";
        }

        return _adresse;
    }
}
