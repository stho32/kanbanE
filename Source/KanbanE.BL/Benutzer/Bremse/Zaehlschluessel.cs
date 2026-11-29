using System.Security.Cryptography;
using System.Text;
using KanbanE.BL.Benutzer.Anmelden;

namespace KanbanE.BL.Benutzer.Bremse;

public sealed record Zaehlschluessel(Zaehlraum Raum, string Wert)
{
    // Ein angemeldeter Benutzer (Passwort ändern) teilt den Zähler mit den Anmeldeversuchen unter seinem Namen.
    public static Zaehlschluessel AusBenutzer(int benutzerId)
    {
        return new Zaehlschluessel(Zaehlraum.Benutzer, benutzerId.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    public static Zaehlschluessel Aus(Anmeldekandidat? kandidat, string getippterName)
    {
        if (kandidat is not null)
        {
            return AusBenutzer(kandidat.Id);
        }

        var normalisiert = getippterName.TrimEnd(' ').ToUpperInvariant();
        var festerHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalisiert)));
        return new Zaehlschluessel(Zaehlraum.UnbekannterName, festerHash);
    }
}

public enum Zaehlraum
{
    Benutzer,
    UnbekannterName
}
