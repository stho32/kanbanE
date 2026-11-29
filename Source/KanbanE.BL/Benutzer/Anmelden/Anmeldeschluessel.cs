using System.Security.Cryptography;
using System.Text;
using KanbanE.BL.Benutzer.Bremse;

namespace KanbanE.BL.Benutzer.Anmelden;

// Wie ein Anmeldeversuch zu seinem Zähler kommt: Den Kandidaten gibt es, dann zählt seine Id; sonst zählt der getippte Name in der Schreibweise, die die Datenbank als gleich erkennt.
public static class Anmeldeschluessel
{
    public static Zaehlschluessel Aus(Anmeldekandidat? kandidat, string getippterName)
    {
        if (kandidat is not null)
        {
            return Zaehlschluessel.AusBenutzer(kandidat.Id);
        }

        var normalisiert = getippterName.TrimEnd(' ').ToUpperInvariant();
        var festerHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalisiert)));
        return Zaehlschluessel.AusUnbekanntemNamen(festerHash);
    }
}
