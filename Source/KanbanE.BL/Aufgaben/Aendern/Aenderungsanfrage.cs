namespace KanbanE.BL.Aufgaben.Aendern;

// Beschreibung null heißt „bleibt“, Version null „ohne Stand, der Letzte gewinnt“ (ADR-0048 4-A).
public sealed record Aenderungsanfrage(string? Beschreibung, int? Version);
