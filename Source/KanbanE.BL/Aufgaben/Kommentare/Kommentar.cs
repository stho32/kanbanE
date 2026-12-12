using KanbanE.BL.Ereignisse.Nachtragen;

namespace KanbanE.BL.Aufgaben.Kommentare;

// Person mit ihrem heutigen Kürzel und Namen, gelesen über den Primärschlüssel am Kommentar. Ueber ist die Person des Key-Eigentümers, wenn ein Agent über seinen
// Key schrieb, sonst null (R00111 K12, K13); nie der Anmeldename. Zeit trägt den fachlichen Zeitpunkt, die wahre Schreibzeit und ob der Kommentar
// nachgetragen ist (ADR-0080); ohne Nachtrag sind Zeitpunkt und Schreibzeit gleich.
public sealed record Kommentar(long Id, string Text, Kommentarperson Person, Zeitangabe Zeit, Kommentarperson? Ueber = null);
