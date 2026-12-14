namespace KanbanE.BL.Aufgaben.Liste;

public sealed record Aufgabenseite(IReadOnlyList<Aufgabenlistenelement> Aufgaben, Aufgabencursor? Weiter);
