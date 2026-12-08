namespace KanbanE.BL.Vorlieben;

public enum Thema
{
    System,
    Hell,
    Dunkel
}

// Die drei Wörter der Schnittstelle. Der Vergleich ist ordinal und ohne Kürzen, Normalisieren oder Groß-/Kleinabgleich:
// „Hell“, „ dunkel“ oder „dunkel\n“ sind kein Thema (Angriffsmatrix I0163 E5).
public static class Themaregel
{
    private const string WortSystem = "system";
    private const string WortHell = "hell";
    private const string WortDunkel = "dunkel";

    public static Thema? Lies(string? wort) => wort switch
    {
        WortSystem => Thema.System,
        WortHell => Thema.Hell,
        WortDunkel => Thema.Dunkel,
        _ => null
    };

    public static string AlsWort(Thema thema) => thema switch
    {
        Thema.System => WortSystem,
        Thema.Hell => WortHell,
        Thema.Dunkel => WortDunkel,
        _ => throw new ArgumentOutOfRangeException(nameof(thema), thema, "Unbekanntes Thema.")
    };
}
