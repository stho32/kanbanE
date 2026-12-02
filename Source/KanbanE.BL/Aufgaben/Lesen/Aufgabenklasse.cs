namespace KanbanE.BL.Aufgaben.Lesen;

// Bezeichnung und Farbe nur, wenn ein Board der Aufgabe die Klasse führt; sonst steht der Schlüssel als Text ohne Farbe da (R00045 K3).
public sealed record Aufgabenklasse(string Schluessel, string? Bezeichnung, string? Farbe);
