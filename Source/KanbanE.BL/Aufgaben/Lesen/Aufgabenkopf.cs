using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Aufgaben.Lesen;

// Beschreibung ist der gespeicherte Rohtext ("" ohne Beschreibung), Version der Stand der Aufgabe.
// Quelle: die Aufgabe, aus der diese ausgegliedert wurde — nur wenn der Leser ein Board der Quelle sieht (ADR-0056 Festlegung 7), sonst null.
public sealed record Aufgabenkopf(Aufgabenkennung Kennung, Aufgabennummer? Nummer, string Titel, string Beschreibung, int Version,
    Aufgabenquelle? Quelle = null, Fortschrittsbild? Fortschritt = null);
