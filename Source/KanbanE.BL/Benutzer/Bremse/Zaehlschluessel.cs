using System.Security.Cryptography;
using System.Text;
using KanbanE.BL.Benutzer.Anmelden;

namespace KanbanE.BL.Benutzer.Bremse;

public sealed record Zaehlschluessel(Zaehlraum Raum, string Wert)
{
    public static Zaehlschluessel Aus(Anmeldekandidat? kandidat, string getippterName)
    {
        if (kandidat is not null)
        {
            return new Zaehlschluessel(Zaehlraum.Benutzer, kandidat.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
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
