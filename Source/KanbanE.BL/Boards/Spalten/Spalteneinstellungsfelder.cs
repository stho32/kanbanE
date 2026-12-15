namespace KanbanE.BL.Boards.Spalten;

// Die fünf Felder der Einstellungen mit ihren Namen auf dem Weg, im Verlauf und im Protokoll — die einzige feste Liste, aus der Namen entstehen (nie aus dem Körper einer Anfrage).
// Die Reihenfolge ist die der Prüfung (ADR-0103 Entscheidung 3) und der Anzeige.
public static class Spalteneinstellungsfelder
{
    public const string WipGrenze = "wipGrenze";
    public const string Notiz = "notiz";
    public const string Farbe = "farbe";
    public const string Eigentuemer = "eigentuemer";
    public const string Datumstrenner = "datumstrenner";

    public static readonly IReadOnlyList<string> Alle = [WipGrenze, Notiz, Farbe, Eigentuemer, Datumstrenner];
}
