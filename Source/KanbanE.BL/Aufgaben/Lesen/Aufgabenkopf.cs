namespace KanbanE.BL.Aufgaben.Lesen;

public sealed record Aufgabenkopf(Aufgabenkennung Kennung, string? Kreis, long? Nummer, string Titel);
