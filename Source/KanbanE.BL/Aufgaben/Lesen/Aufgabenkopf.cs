using KanbanE.BL.Reservierungen;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Aufgaben.Lesen;

// Beschreibung ist der gespeicherte Rohtext ("" ohne Beschreibung), Version der Stand der Aufgabe.
// Reservierung: das Schloss einer Instanz, solange es lebt (24 Stunden); eine abgelaufene gibt es hier nicht (ADR-0099 Festlegung 9).
// Quelle: die Aufgabe, aus der diese ausgegliedert wurde — nur wenn der Leser ein Board der Quelle sieht (ADR-0056 Festlegung 7), sonst null.
public sealed record Aufgabenkopf(Aufgabenkennung Kennung, Aufgabennummer? Nummer, string Titel, string Beschreibung, int Version,
    Aufgabenquelle? Quelle = null, Fortschrittsbild? Fortschritt = null, Reservierungsbild? Reservierung = null);
