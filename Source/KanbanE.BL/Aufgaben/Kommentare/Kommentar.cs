namespace KanbanE.BL.Aufgaben.Kommentare;

// Person mit ihrem heutigen Kürzel und Namen, gelesen über den Primärschlüssel am Kommentar.
public sealed record Kommentar(long Id, string Text, Kommentarperson Person, DateTimeOffset Zeitpunkt);
