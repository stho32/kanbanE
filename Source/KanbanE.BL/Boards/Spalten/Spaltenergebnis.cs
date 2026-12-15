using KanbanE.BL.Boards.Spalteneinstellungen;

namespace KanbanE.BL.Boards.Spalten;

// Der Ausgang jeder der fünf Handlungen als geschlossene Menge; die Abweisungen stehen in der Reihenfolge der Prüfung (ADR-0078 Entscheidung 8).
public abstract record Spaltenergebnis
{
    private Spaltenergebnis() { }

    public sealed record Angelegt(int BoardId, int SpalteId, string Name, int Index) : Spaltenergebnis;
    public sealed record Umbenannt(int BoardId, int SpalteId, string Name) : Spaltenergebnis;
    public sealed record NameUnveraendert(int SpalteId, string Name) : Spaltenergebnis;
    public sealed record Geordnet(int BoardId, int SpalteId, int Index) : Spaltenergebnis;
    public sealed record StelleUnveraendert(int SpalteId, int Index) : Spaltenergebnis;
    public sealed record Entfernt(int BoardId, int SpalteId) : Spaltenergebnis;
    // Felder: die Namen der geänderten Felder aus der festen Liste (fürs Protokoll, nie ein Wert).
    public sealed record Eingestellt(int BoardId, int SpalteId, Spalteneinstellung Stand, IReadOnlyList<string> Felder) : Spaltenergebnis;
    public sealed record EinstellungUnveraendert(int SpalteId, Spalteneinstellung Stand) : Spaltenergebnis;

    public sealed record SitzungErforderlich : Spaltenergebnis;
    public sealed record SitzungUngueltig : Spaltenergebnis;
    public sealed record BoardUnbekannt : Spaltenergebnis;
    public sealed record KeinRecht(int BoardId) : Spaltenergebnis;
    public sealed record SpalteUnbekannt(int BoardId) : Spaltenergebnis;
    public sealed record NameAbgewiesen(int BoardId, Spaltennamengrund Grund) : Spaltenergebnis;
    public sealed record NameVergeben(int BoardId) : Spaltenergebnis;
    public sealed record ZuViele(int BoardId) : Spaltenergebnis;
    public sealed record NichtLeer(int BoardId, int Karten) : Spaltenergebnis;
    public sealed record Letzte(int BoardId) : Spaltenergebnis;
    public sealed record InVerwendung(int BoardId) : Spaltenergebnis;
}
