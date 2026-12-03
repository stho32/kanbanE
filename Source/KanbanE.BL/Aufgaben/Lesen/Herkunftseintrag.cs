namespace KanbanE.BL.Aufgaben.Lesen;

// Gespeicherte Herkunft mit heutigem Kürzel der Anwendung, nicht die Eingabe beim Setzen (ADR-0054).
public sealed record Herkunftseintrag(string Kuerzel, string Verweis);
