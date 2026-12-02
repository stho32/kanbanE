namespace KanbanE.BL.Aufgaben.Lesen;

// Beschreibung ist der gespeicherte Rohtext ("" ohne Beschreibung), Version der Stand der Aufgabe.
public sealed record Aufgabenkopf(Aufgabenkennung Kennung, string? Kreis, long? Nummer, string Titel, string Beschreibung, int Version);
