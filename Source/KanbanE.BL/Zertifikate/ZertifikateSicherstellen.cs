using System.Security.Cryptography;

namespace KanbanE.BL.Zertifikate;

public sealed class ZertifikateSicherstellen
{
    private readonly IZertifikatsablage _ablage;
    private readonly INetzwerkschnittstellen _schnittstellen;
    private readonly Zertifikatsaussteller _aussteller = new();

    public ZertifikateSicherstellen(IZertifikatsablage ablage, INetzwerkschnittstellen schnittstellen)
    {
        _ablage = ablage;
        _schnittstellen = schnittstellen;
    }

    public SichergestellteZertifikate Sicherstellen(string hostname, string konfigurierteAdresse, DateTimeOffset jetzt)
    {
        var sanListe = SanListeBilden.Aus(hostname, konfigurierteAdresse, _schnittstellen.LiesAdressen());
        var bestand = _ablage.Lies();
        var bedarf = Ausstellbedarf.Bestimme(bestand, sanListe, jetzt);
        var alterServerablauf = LiesAlterServerablauf(bedarf, bestand);
        StelleAusWasFehlt(bedarf, bestand, hostname, sanListe, jetzt);
        return LadeSichergestellteZertifikate(bedarf, alterServerablauf, sanListe.Eintragsanzahl);
    }

    private static DateTimeOffset? LiesAlterServerablauf(Ausstellbedarf bedarf, Zertifikatsbestand bestand)
    {
        var wirdErneuert = bedarf.Art == Ausstellart.NurServer;
        if (!wirdErneuert)
        {
            return null;
        }

        return LiesAblauf(bestand.ServerZertifikatPem);
    }

    private void StelleAusWasFehlt(Ausstellbedarf bedarf, Zertifikatsbestand bestand, string hostname, SanListe sanListe, DateTimeOffset jetzt)
    {
        switch (bedarf.Art)
        {
            case Ausstellart.Keine:
                return;
            case Ausstellart.NurServer:
                ErsetzeServer(bestand, sanListe, jetzt);
                return;
            case Ausstellart.ZertifizierungsstelleUndServer:
                StelleZertifizierungsstelleUndServerAus(hostname, sanListe, jetzt);
                return;
            case Ausstellart.Unmoeglich:
                throw new ZertifikateNichtVerfuegbarException(_ablage.Ordner, bedarf.Grund);
            default:
                throw new InvalidOperationException($"Unbekannte Ausstellart {bedarf.Art}.");
        }
    }

    private void StelleZertifizierungsstelleUndServerAus(string hostname, SanListe sanListe, DateTimeOffset jetzt)
    {
        try
        {
            var zertifizierungsstelle = _aussteller.StelleZertifizierungsstelleAus(hostname, jetzt);
            var server = _aussteller.StelleServerzertifikatAus(zertifizierungsstelle, sanListe, jetzt);
            _ablage.SchreibeNeu(zertifizierungsstelle, server);
        }
        catch (CryptographicException fehler)
        {
            throw new ZertifikateNichtVerfuegbarException(_ablage.Ordner, "Zertifikate konnten nicht ausgestellt werden.", fehler);
        }
    }

    private void ErsetzeServer(Zertifikatsbestand bestand, SanListe sanListe, DateTimeOffset jetzt)
    {
        var zertifizierungsstelle = VorhandeneZertifizierungsstelle(bestand);
        Serverzertifikat server;
        try
        {
            server = _aussteller.StelleServerzertifikatAus(zertifizierungsstelle, sanListe, jetzt);
        }
        catch (Exception fehler) when (fehler is CryptographicException or ArgumentException)
        {
            throw new ZertifikateNichtVerfuegbarException(_ablage.Ordner, "Serverzertifikat konnte mit ca.pem und ca.key nicht ausgestellt werden.", fehler);
        }

        _ablage.ErsetzeServer(server);
    }

    private Zertifizierungsstelle VorhandeneZertifizierungsstelle(Zertifikatsbestand bestand)
    {
        if (bestand.CaZertifikatPem is null || bestand.CaSchluesselPem is null)
        {
            throw new ZertifikateNichtVerfuegbarException(_ablage.Ordner, "Zertifizierungsstelle unvollständig");
        }

        return new Zertifizierungsstelle(bestand.CaZertifikatPem, bestand.CaSchluesselPem);
    }

    private SichergestellteZertifikate LadeSichergestellteZertifikate(Ausstellbedarf bedarf, DateTimeOffset? alterServerablauf, int sanAnzahl)
    {
        var bestand = _ablage.Lies();
        if (bestand.ServerZertifikatPem is null || bestand.ServerSchluesselPem is null)
        {
            throw new ZertifikateNichtVerfuegbarException(_ablage.Ordner, "server.pem oder server.key fehlt nach dem Ausstellen");
        }

        var server = new Serverzertifikat(bestand.ServerZertifikatPem, bestand.ServerSchluesselPem);
        var serverablauf = LiesErforderlichenAblauf(server.ZertifikatPem, "server.pem");
        var caAblauf = LiesErforderlichenAblauf(bestand.CaZertifikatPem, "ca.pem");
        return new SichergestellteZertifikate(server, bedarf.Art, bedarf.Grund, alterServerablauf, serverablauf, caAblauf, sanAnzahl);
    }

    private DateTimeOffset LiesErforderlichenAblauf(string? pem, string dateiname)
    {
        var ablauf = LiesAblauf(pem);
        if (ablauf is null)
        {
            throw new ZertifikateNichtVerfuegbarException(_ablage.Ordner, $"{dateiname} ist nach dem Ausstellen nicht lesbar");
        }

        return ablauf.Value;
    }

    private static DateTimeOffset? LiesAblauf(string? pem)
    {
        if (pem is null)
        {
            return null;
        }

        using var zertifikat = ZertifikatspaarPruefen.LiesZertifikat(pem);
        return zertifikat?.NotAfter.ToUniversalTime();
    }
}
