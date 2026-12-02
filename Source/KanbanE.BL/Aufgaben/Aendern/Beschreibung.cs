namespace KanbanE.BL.Aufgaben.Aendern;

// Text mit Zeilenenden \n, Laenge in Unicode-Codepunkten; "" heißt: keine Beschreibung.
public sealed record Beschreibung(string Text, int Laenge);
