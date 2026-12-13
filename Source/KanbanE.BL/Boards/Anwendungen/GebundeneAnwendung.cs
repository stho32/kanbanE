namespace KanbanE.BL.Boards.Anwendungen;

// Eine Anwendung, an die ein Board gebunden ist, wie der Lese-Weg sie nennt (ADR-0083 Entscheidung 4): genau Kürzel und Name — das aktuelle Kürzel aus dem Register, nie Repository-Text,
// nie Zuordnungen, nie eine Id.
public sealed record GebundeneAnwendung(string Kuerzel, string Name);
