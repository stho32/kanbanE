namespace KanbanE.BL.Wege;

public sealed record Fangantwort(int Status, string Fehler, IReadOnlyList<string> Erlaubt);
