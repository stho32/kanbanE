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
        StelleAusWasFehlt(bedarf, bestand, hostname, sanListe, jetzt);
        var server = LadeServerzertifikat();
        return new SichergestellteZertifikate(server, bedarf.Art);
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
        catch (CryptographicException fehler)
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

    private Serverzertifikat LadeServerzertifikat()
    {
        var bestand = _ablage.Lies();
        if (bestand.ServerZertifikatPem is null || bestand.ServerSchluesselPem is null)
        {
            throw new ZertifikateNichtVerfuegbarException(_ablage.Ordner, "server.pem oder server.key fehlt nach dem Ausstellen");
        }

        return new Serverzertifikat(bestand.ServerZertifikatPem, bestand.ServerSchluesselPem);
    }
}
