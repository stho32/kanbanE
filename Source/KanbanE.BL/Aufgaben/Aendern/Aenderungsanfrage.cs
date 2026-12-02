namespace KanbanE.BL.Aufgaben.Aendern;

// Ein fehlendes Feld ist null und heißt „bleibt“; Version null heißt „ohne Stand, der Letzte gewinnt“ (ADR-0048 4-A).
// Klasse und Fälligkeit können entfernt werden (Feldwert mit Wert null), Labels mit einer leeren Liste.
public sealed record Aenderungsanfrage(string? Beschreibung, int? Version, string? Titel = null, Feldwert? Klasse = null,
    IReadOnlyList<string>? Labels = null, Feldwert? Faellig = null);
