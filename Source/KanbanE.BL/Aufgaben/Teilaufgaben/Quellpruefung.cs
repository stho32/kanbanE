using KanbanE.BL.Boards.Platzierung;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Das Ergebnis der einen Prüfstelle an der Quelle: eine Abweisung (Aufgabe nicht gefunden, kein Recht) oder der gesperrte Stand samt den sichtbaren Plätzen.
internal sealed record Quellpruefung(Teilaufgabenausgang? Abweisung, GesperrterAufgabenstand? Stand, SichtbarePlaetze Plaetze);
