namespace KanbanE.BL.Aufgaben.Aendern;

// Text mit Zeilenenden \n, Laenge in Unicode-Codepunkten; "" heißt: keine Beschreibung.
public sealed record Aufgabenbeschreibung(string Text, int Laenge);
