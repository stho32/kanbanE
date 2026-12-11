namespace KanbanE.BL.Aufgaben.Kommentare;

// Person mit ihrem heutigen Kürzel und Namen, gelesen über den Primärschlüssel am Kommentar. Ueber ist die Person des Key-Eigentümers, wenn ein Agent über seinen
// Key schrieb, sonst null (R00111 K12, K13); nie der Anmeldename.
public sealed record Kommentar(long Id, string Text, Kommentarperson Person, DateTimeOffset Zeitpunkt, Kommentarperson? Ueber = null);
