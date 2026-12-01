using System.Globalization;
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

        using var ca = ZertifikatspaarPruefen.LiesZertifikat(bestand.CaZertifikatPem);
        var caPaarPasst = ca is not null && ZertifikatspaarPruefen.PasstZumPrivatenSchluessel(ca, bestand.CaSchluesselPem);
        if (!caPaarPasst)
        {
            return new Ausstellbedarf(Ausstellart.Unmoeglich, "ca.pem passt nicht zu ca.key");
        }

        var caStatus = GueltigkeitsfehlerDerCa(ca!, jetzt);
        if (caStatus is not null)
        {
            return caStatus;
        }

        return BestimmeServerbedarf(bestand, aktuell, ca!, jetzt);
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

    private static Ausstellbedarf BestimmeServerbedarf(Zertifikatsbestand bestand, SanListe aktuell, X509Certificate2 ca, DateTimeOffset jetzt)
    {
        if (bestand.ServerZertifikatPem is null)
        {
            return new Ausstellbedarf(Ausstellart.NurServer, "server.pem fehlt");
        }

        if (bestand.ServerSchluesselPem is null)
        {
            return new Ausstellbedarf(Ausstellart.NurServer, "server.key fehlt");
        }

        using var server = ZertifikatspaarPruefen.LiesZertifikat(bestand.ServerZertifikatPem);
        if (server is null)
        {
            return new Ausstellbedarf(Ausstellart.NurServer, "server.pem ist nicht lesbar");
        }

        var serverPaarPasst = ZertifikatspaarPruefen.PasstZumPrivatenSchluessel(server, bestand.ServerSchluesselPem);
        if (!serverPaarPasst)
        {
            return new Ausstellbedarf(Ausstellart.NurServer, "server.pem passt nicht zu server.key");
        }

        var serverIstVonDieserCaSigniert = ZertifikatspaarPruefen.IstVonDieserCaSigniert(server, ca, jetzt);
        if (!serverIstVonDieserCaSigniert)
        {
            return new Ausstellbedarf(Ausstellart.NurServer, "server.pem ist nicht von dieser Zertifizierungsstelle signiert");
        }

        var serverPasstZumRechner = aktuell.Equals(SanListe.AusZertifikat(server));
        if (!serverPasstZumRechner)
        {
            return new Ausstellbedarf(Ausstellart.NurServer, "Serverzertifikat nennt andere Namen und Adressen");
        }

        return BestimmeServerfrist(server, jetzt);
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
