using KanbanE.BL.Ereignisse.Nachtragen;

namespace KanbanE.BL.Aufgaben;

public sealed record Aufgabenanfrage(string? Titel, string? Board, IReadOnlyList<string>? Zustaendige, int? Spalte, Nachtragswunsch? Nachtrag = null,
    string? Schluessel = null);
