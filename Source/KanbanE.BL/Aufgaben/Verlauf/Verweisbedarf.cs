namespace KanbanE.BL.Aufgaben.Verlauf;

// Welche Verweise die Zeilen einer Seite brauchen, je Art als Menge (ADR-0121 Festlegung 6): Personen, Benutzer (führen zur Person des Benutzers), Boards, Spalten, Klassen, Signale, Anwendungen,
// Kürzel der Altform und Teilaufgaben — und die neuen Aufgaben einer Ausgliederung, deren Sicht eine eigene Abfrage prüft.
public sealed record Verweisbedarf(
    IReadOnlySet<int> Personen,
    IReadOnlySet<int> Benutzer,
    IReadOnlySet<int> Boards,
    IReadOnlySet<int> Spalten,
    IReadOnlySet<int> Klassen,
    IReadOnlySet<int> Signale,
    IReadOnlySet<int> Anwendungen,
    IReadOnlySet<string> Kuerzel,
    IReadOnlySet<Guid> Teilaufgaben,
    IReadOnlySet<Guid> NeueAufgaben)
{
    public bool BrauchtVerweise => Personen.Count + Benutzer.Count + Boards.Count + Spalten.Count + Klassen.Count + Signale.Count + Anwendungen.Count + Kuerzel.Count + Teilaufgaben.Count > 0;
}
