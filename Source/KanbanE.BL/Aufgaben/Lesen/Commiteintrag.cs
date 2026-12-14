namespace KanbanE.BL.Aufgaben.Lesen;

// Gespeicherter Commit-Verweis mit heutigem Kürzel der Anwendung, nicht die Eingabe beim Hinterlegen (ADR-0054); eigener Lesewert, ohne Bezug zur Schreibkomponente.
public sealed record Commiteintrag(string Kuerzel, string Hash);
