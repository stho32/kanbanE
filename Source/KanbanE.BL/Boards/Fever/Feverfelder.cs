namespace KanbanE.BL.Boards.Fever;

// Die sieben Felder der Einstellung mit ihren Namen auf dem Weg, im Verlauf und im Protokoll — die einzige feste Liste, aus der Namen entstehen (nie aus dem Körper einer Anfrage).
// Die Reihenfolge ist die der Prüfung (ADR-0086 Entscheidung 5) und der Anzeige.
public static class Feverfelder
{
    public const string Puffer = "puffer";
    public const string Perzentil = "perzentil";
    public const string Wochentage = "wochentage";
    public const string Gelb = "gelb";
    public const string Rot = "rot";
    public const string Aufloesung = "aufloesung";
    public const string Zieltermin = "zieltermin";

    public static readonly IReadOnlyList<string> Alle = [Puffer, Perzentil, Wochentage, Gelb, Rot, Aufloesung, Zieltermin];
}
