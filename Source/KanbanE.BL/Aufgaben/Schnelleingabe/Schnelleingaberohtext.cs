using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Aufgaben.Schnelleingabe;

public enum Rohtextausgang
{
    Gueltig,
    Ungueltig,
    ZuLang
}

// Die Tür für den Rohtext (ADR-0104 Entscheidung 2, E-4/E-5): zuerst die Einzeilerregel (NFC, getrimmt, verbotene Zeichen), danach die Länge der Speicherform in
// Codepunkten — höchstens 2 000. Beides vor jeder Abfrage und vor der Rohtextzerlegung, für Vorschau und Anlage gleich.
internal static class Schnelleingaberohtext
{
    public const int HoechstensCodepunkte = 2000;

    public static (Rohtextausgang Ausgang, string? Speicherform) Pruefe(string? roh)
    {
        var speicherform = Einzeiler.Pruefe(roh);
        if (speicherform is null)
        {
            return (Rohtextausgang.Ungueltig, null);
        }

        var istZuLang = Einzeiler.IstLaenger(speicherform, HoechstensCodepunkte);
        if (istZuLang)
        {
            return (Rohtextausgang.ZuLang, null);
        }

        return (Rohtextausgang.Gueltig, speicherform);
    }
}
