namespace KanbanE.BL.Aufgaben;

// Kreis und Nummer einer Aufgabe, beide leer, solange sie nie auf einem Board lag (ADR-0108).
internal sealed record Aufgabennummernstand(int? KreisId, long? Nummer);
