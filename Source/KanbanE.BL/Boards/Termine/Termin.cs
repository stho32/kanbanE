namespace KanbanE.BL.Boards.Termine;

// Ein Termin des Boards, wie ihn der Lese-Weg nennt (ADR-0084 Entscheidung 4): genau diese sieben Felder, nie das Audit. `Datum` ist der Kalendertag als `yyyy-MM-dd`.
public sealed record Termin(int Id, string Name, string Datum, string Farbe, string Linie, string Staerke, int Version);
