namespace KanbanE.BL.Aufgaben.Aendern;

// Ein gesendetes Feld, das entfernt werden kann: Wert null heißt „entfernen“.
public sealed record Feldwert(string? Wert);
