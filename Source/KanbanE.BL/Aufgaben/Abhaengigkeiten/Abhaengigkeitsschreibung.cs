using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Abhaengigkeiten;

// Der Stapel unter dem Schloss mit den Meldungen, die erst nach dem Commit gesendet werden.
internal sealed record Abhaengigkeitsschreibung(Stapelergebnis Ergebnis, IReadOnlyList<GeschriebenesEreignis> Meldungen);
