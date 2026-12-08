namespace KanbanE.BL.Nummernkreise;

// Form eines globalen Nummernkreises (R00100): 2–8 Zeichen, A–Z und 0–9, erstes Zeichen ein Buchstabe. Rein ASCII und ordinal: nichts wird gekürzt,
// umgedeutet oder normalisiert; Unicode-Klassen und Zeilenanker sind ausgeschlossen (Angriffsmatrix I0025 P2–P5).
public static class Nummernkreispraefix
{
    public const int MindestLaenge = 2;
    public const int HoechstLaenge = 8;

    public static bool IstGueltig(string? roh)
    {
        if (roh is null)
        {
            return false;
        }

        var hatGueltigeLaenge = roh.Length is >= MindestLaenge and <= HoechstLaenge;
        if (!hatGueltigeLaenge)
        {
            return false;
        }

        var beginntMitBuchstabe = IstGrossbuchstabe(roh[0]);
        return beginntMitBuchstabe && roh.All(IstGrossbuchstabeOderZiffer);
    }

    private static bool IstGrossbuchstabeOderZiffer(char zeichen) => IstGrossbuchstabe(zeichen) || zeichen is >= '0' and <= '9';

    private static bool IstGrossbuchstabe(char zeichen) => zeichen is >= 'A' and <= 'Z';
}
