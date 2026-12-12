namespace KanbanE.BL.Klassenvorgabe;

// Woher die Klassen eines Boards kommen (R00123): der Vorgabe der Instanz folgen, eigene Klassen führen (auch leer) oder keine.
public enum Klassenquelle
{
    Vorgabe,
    Eigene,
    Keine
}

public static class Klassenquellen
{
    public const string VorgabeWort = "vorgabe";
    public const string EigeneWort = "eigene";
    public const string KeineWort = "keine";

    public static string Wort(Klassenquelle quelle) => quelle switch
    {
        Klassenquelle.Vorgabe => VorgabeWort,
        Klassenquelle.Eigene => EigeneWort,
        Klassenquelle.Keine => KeineWort,
        _ => throw new ArgumentOutOfRangeException(nameof(quelle), quelle, "Unbekannte Quelle der Klassen.")
    };

    // Nur die drei Wörter, klein und exakt; alles andere ist keine Quelle (Angriffsmatrix I0077 C5), nie Enum.TryParse.
    public static Klassenquelle? Lies(string? wort) => wort switch
    {
        VorgabeWort => Klassenquelle.Vorgabe,
        EigeneWort => Klassenquelle.Eigene,
        KeineWort => Klassenquelle.Keine,
        _ => null
    };
}
