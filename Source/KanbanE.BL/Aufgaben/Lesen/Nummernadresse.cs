using System.Text.RegularExpressions;
using KanbanE.BL.Abfragen;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Aufgaben.Lesen;

// Die Adresse einer Aufgabe über ihren Nummernkreis (`GET /api/aufgaben/{kreis}/{nummer}`, ADR-0097 Entscheidung 4, Angriffsmatrix I0035 C2, C3): der Kreis ist ein Slug eines
// eigenen Kreises (klein, höchstens 40 Zeichen) oder das Präfix eines globalen (groß, 2 bis 8 Zeichen) — beide Alphabete streng und ohne Überschneidung; die Nummer besteht nur aus
// ASCII-Ziffern ohne führende Null und liegt in 1…long.MaxValue. Alles andere ist falsch geformt (400); ein formgültiger Kreis, den es nicht gibt, ist kein Formfehler (404).
// Die Form hängt nur am Wert, nie an Recht oder Sichtbarkeit; aufgelöst wird später ordinal.
public sealed partial record Nummernadresse(Nummernkreisart Art, string Kreis, long Nummer)
{
    public static Nummernadresse? Aus(string? kreis, string? nummer)
    {
        var hatBeides = kreis is not null && nummer is not null;
        if (!hatBeides)
        {
            return null;
        }

        var zahl = Ziffernspanne.Lies(new Abfragewert(nummer, false), vorgabe: 1, kleinste: 1, groesste: long.MaxValue);
        if (zahl is null)
        {
            return null;
        }

        if (EigenerKreis().IsMatch(kreis!))
        {
            return new Nummernadresse(Nummernkreisart.Eigen, kreis!, zahl.Value);
        }

        if (GlobalerKreis().IsMatch(kreis!))
        {
            return new Nummernadresse(Nummernkreisart.Global, kreis!, zahl.Value);
        }

        return null;
    }

    [GeneratedRegex(@"\A[a-z0-9-]{1,40}\z", RegexOptions.CultureInvariant)]
    private static partial Regex EigenerKreis();

    [GeneratedRegex(@"\A[A-Z][A-Z0-9]{1,7}\z", RegexOptions.CultureInvariant)]
    private static partial Regex GlobalerKreis();
}
