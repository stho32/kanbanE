using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Aufgaben.Schluessel;

// Die eine Funktion, die aus dem rohen Text eines Schlüssels seine Speicherform macht (ADR-0100 Entscheidung 5, A00155): die Einzeilerregel (NFC, Trim samt Füllzeichen,
// sichtbar, kein Steuer-, Trenn- oder Formatzeichen), danach 1 bis 128 Codepunkte der Speicherform. Suche und Einfügen nehmen nur diesen Wert; Groß- und Kleinschreibung bleiben.
internal static class Schluesselregel
{
    public const int HoechstensCodepunkte = 128;

    public static string? Pruefe(string? roh)
    {
        var speicherform = Einzeiler.Pruefe(roh);
        if (speicherform is null)
        {
            return null;
        }

        var istZuLang = Einzeiler.IstLaenger(speicherform, HoechstensCodepunkte);
        if (istZuLang)
        {
            return null;
        }

        return speicherform;
    }
}
