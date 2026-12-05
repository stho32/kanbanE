namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Eine Teilaufgabe, die entfernt werden soll, mit dem Stand, den der Aufrufer gelesen hat; ohne Stand wird nur die Zugehörigkeit geprüft.
public sealed record Entfernungswunsch(Teilaufgabenkennung Kennung, int? Version);
