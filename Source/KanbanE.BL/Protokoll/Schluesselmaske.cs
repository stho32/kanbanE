using System.Text.RegularExpressions;

namespace KanbanE.BL.Protokoll;

public static partial class Schluesselmaske
{
    private const int HoechstzahlDekodierungen = 8;

    // Ein Pfad kommt ungeprüft vom Client: der Key steht dort in beliebiger Kodierung, geteilt oder gekürzt (R00103 „Protokoll: nie Key“).
    // Sobald der vollständig dekodierte Pfad irgendwo das Präfix trägt, bleibt nur das davor stehen; alles dahinter ist Key oder Rest davon.
    public static string Maskiere(string? pfad)
    {
        if (string.IsNullOrEmpty(pfad))
        {
            return "";
        }

        var dekodiert = Dekodiere(pfad);
        var treffer = Praefix().Match(dekodiert);
        return treffer.Success ? dekodiert[..treffer.Index] + "kbe_…" : pfad;
    }

    private static string Dekodiere(string pfad)
    {
        var aktuell = pfad;
        for (var durchgang = 0; durchgang < HoechstzahlDekodierungen; durchgang++)
        {
            var weiter = Uri.UnescapeDataString(aktuell);
            if (weiter == aktuell)
            {
                break;
            }

            aktuell = weiter;
        }

        return aktuell;
    }

    [GeneratedRegex("k/*b/*e/*_", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Praefix();
}
