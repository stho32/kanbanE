namespace KanbanE.BL.Aufgaben.Kommentare;

// Anzahl zählt alle Kommentare der Aufgabe; Frueher fehlt auf der ältesten Seite.
public sealed record Kommentarseite(Kommentarliste Kommentare, int Anzahl, long? Frueher);
