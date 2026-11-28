using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace KanbanE.BL.Zertifikate;

public sealed record Ausstellbedarf(Ausstellart Art, string Grund)
{
    public static Ausstellbedarf Bestimme(Zertifikatsbestand bestand, SanListe aktuell)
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

        var gespeicherteSanListe = SanListeDesServers(bestand);
        var serverPasstZumRechner = aktuell.Equals(gespeicherteSanListe);
        if (!serverPasstZumRechner)
        {
            return new Ausstellbedarf(Ausstellart.NurServer, "Serverzertifikat fehlt oder nennt andere Namen und Adressen");
        }

        return new Ausstellbedarf(Ausstellart.Keine, "Zertifikate passen zum Rechner");
    }

    private static SanListe? SanListeDesServers(Zertifikatsbestand bestand)
    {
        var serverIstVollstaendig = bestand.ServerZertifikatPem is not null && bestand.ServerSchluesselPem is not null;
        if (!serverIstVollstaendig)
        {
            return null;
        }

        try
        {
            using var zertifikat = X509Certificate2.CreateFromPem(bestand.ServerZertifikatPem, bestand.ServerSchluesselPem);
            return SanListe.AusZertifikat(zertifikat);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
