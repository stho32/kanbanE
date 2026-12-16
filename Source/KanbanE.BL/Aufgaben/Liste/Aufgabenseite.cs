namespace KanbanE.BL.Aufgaben.Liste;

// Gesamt ist die Zahl aller Aufgaben, die der Aufrufer sieht und die zu den Filtern passen — nur gesetzt, wenn er sie verlangt hat (`gesamt=ja`, ADR-0123 Entscheidung 4).
public sealed record Aufgabenseite(IReadOnlyList<Aufgabenlistenelement> Aufgaben, Aufgabencursor? Weiter, int? Gesamt = null);
