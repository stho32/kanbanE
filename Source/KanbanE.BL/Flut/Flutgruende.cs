namespace KanbanE.BL.Flut;

// Die Gründe der Flutabweisung an einer Stelle: I0008 (Flut protokollieren) liest diese Liste und die Zeile `anfrage.abgewiesen`.
public static class Flutgruende
{
    public const string ZuVieleAnfragen = "anfrage.zu-viele";
    public const string ZuVieleStroeme = "strom.zu-viele";

    public static IReadOnlyList<string> Alle { get; } = [ZuVieleAnfragen, ZuVieleStroeme];
}
