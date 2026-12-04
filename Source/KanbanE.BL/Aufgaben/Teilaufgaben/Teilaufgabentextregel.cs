using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Dieselbe Einzeilerregel wie Titel und Labels (R00051, Angriffsmatrix I0104 T1, T2), gezählt in Codepunkten.
// Die Regel steht in zwei Sprachen: der Browser (aufgabe-teilaufgaben.js) entscheidet für dieselbe Eingabetabelle gleich.
internal static class Teilaufgabentextregel
{
    public const int HoechstensCodepunkte = 500;

    public static string? Pruefe(string? roh)
    {
        var text = Einzeiler.Pruefe(roh);
        if (text is null)
        {
            return null;
        }

        var istZuLang = Einzeiler.IstLaenger(text, HoechstensCodepunkte);
        if (istZuLang)
        {
            return null;
        }

        return text;
    }
}
