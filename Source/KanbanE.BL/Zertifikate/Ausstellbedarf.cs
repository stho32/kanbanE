using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace KanbanE.BL.Zertifikate;

public sealed record Ausstellbedarf(Ausstellart Art, string Grund)
{
    private static readonly TimeSpan Erneuerungsfrist = TimeSpan.FromDays(30);

    public static Ausstellbedarf Bestimme(Zertifikatsbestand bestand, SanListe aktuell, DateTimeOffset jetzt)
    {
        var fehltZertifizierungsstelle = bestand.CaZertifikatPem is null && bestand.CaSchluesselPem is null;
        if (fehltZertifizierungsstelle)
        {
            return new Ausstellbedarf(Ausstellart.ZertifizierungsstelleUndServer, "keine Zertifizierungsstelle vorhanden");
        }

        if (bestand.CaSchluesselPem is null)
        {
            return new Ausstellbedarf(Ausstellart.Unmoeglich, "ca.pem liegt ohne ca.key; eine neue Zertifizierungsstelle entzöge jedem Client das Vertrauen, ca.key aus der Sicherung zurücklegen");
        }

        if (bestand.CaZertifikatPem is null)
        {
            return new Ausstellbedarf(Ausstellart.Unmoeglich, "ca.key liegt ohne ca.pem; ca.pem aus der Sicherung zurücklegen");
        }

        using var ca = LeseCa(bestand.CaZertifikatPem);
        if (ca is null)
        {
            return new Ausstellbedarf(Ausstellart.Unmoeglich, "ca.pem ist nicht lesbar");
        }

        var caStatus = GueltigkeitsfehlerDerCa(ca, jetzt);
        if (caStatus is not null)
        {
            return caStatus;
        }

        using var server = LeseServerpaar(bestand);
        if (server is null)
        {
            return new Ausstellbedarf(Ausstellart.NurServer, "server.pem oder server.key fehlt oder ist nicht lesbar");
        }

        var serverPasstZumRechner = aktuell.Equals(SanListe.AusZertifikat(server));
        if (!serverPasstZumRechner)
        {
            return new Ausstellbedarf(Ausstellart.NurServer, "Serverzertifikat nennt andere Namen und Adressen");
        }

        return BestimmeServerfrist(server, jetzt);
    }

    private static X509Certificate2? LeseCa(string pem)
    {
        try
        {
            return X509Certificate2.CreateFromPem(pem);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private static Ausstellbedarf? GueltigkeitsfehlerDerCa(X509Certificate2 ca, DateTimeOffset jetzt)
    {
        var ablauf = ca.NotAfter.ToUniversalTime();
        var abgelaufen = jetzt > ablauf;
        var nochNichtGueltig = jetzt < ca.NotBefore.ToUniversalTime();
        if (abgelaufen || nochNichtGueltig)
        {
            var zustand = "noch nicht gültig";
            if (abgelaufen)
            {
                zustand = "abgelaufen";
            }
            var ablaufdatum = ablauf.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
            return new Ausstellbedarf(Ausstellart.Unmoeglich,
                $"ca.pem ist {zustand} (Ablauf {ablaufdatum}); nur wenn alle Clients der neuen CA neu vertrauen sollen, ca.pem und ca.key bewusst entfernen");
        }

        return null;
    }

    private static X509Certificate2? LeseServerpaar(Zertifikatsbestand bestand)
    {
        var serverIstVollstaendig = bestand.ServerZertifikatPem is not null && bestand.ServerSchluesselPem is not null;
        if (!serverIstVollstaendig)
        {
            return null;
        }

        try
        {
            return X509Certificate2.CreateFromPem(bestand.ServerZertifikatPem, bestand.ServerSchluesselPem);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private static Ausstellbedarf BestimmeServerfrist(X509Certificate2 server, DateTimeOffset jetzt)
    {
        var nochNichtGueltig = jetzt < server.NotBefore.ToUniversalTime();
        if (nochNichtGueltig)
        {
            return new Ausstellbedarf(Ausstellart.NurServer, "Serverzertifikat ist noch nicht gültig");
        }

        var restlaufzeit = server.NotAfter.ToUniversalTime() - jetzt;
        var abgelaufen = restlaufzeit <= TimeSpan.Zero;
        if (abgelaufen)
        {
            return new Ausstellbedarf(Ausstellart.NurServer, "Serverzertifikat ist abgelaufen");
        }

        var laeuftBaldAb = restlaufzeit < Erneuerungsfrist;
        if (laeuftBaldAb)
        {
            return new Ausstellbedarf(Ausstellart.NurServer, $"Serverzertifikat läuft in {restlaufzeit.Days} Tagen ab");
        }

        return new Ausstellbedarf(Ausstellart.Keine, "Zertifikate passen zum Rechner");
    }
}
