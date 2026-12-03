using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Aufgaben;

// Dieselbe Regel beim Anlegen und beim Ändern (R00045, Angriffsmatrix I0101 TI1): die Einzeilerregel, gezählt in Codepunkten.
internal static class Titelregel
{
    public const int HoechstensCodepunkte = 200;

    public static string? Pruefe(string? roh)
    {
        var titel = Einzeiler.Pruefe(roh);
        if (titel is null)
        {
            return null;
        }

        var istZuLang = titel.EnumerateRunes().Count() > HoechstensCodepunkte;
        if (istZuLang)
        {
            return null;
        }

        return titel;
    }
}
