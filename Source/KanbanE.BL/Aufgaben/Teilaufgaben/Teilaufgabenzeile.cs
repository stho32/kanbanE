using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Eine gelesene Zeile mit der Aufgabe, der sie gehört: die Wiederholungsprüfung unterscheidet „meine“ von „fremde“ Kennung.
internal sealed record Teilaufgabenzeile(Guid AufgabeId, int Position, Teilaufgabeneintrag Eintrag);
