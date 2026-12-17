using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Aufgaben.Reservierung;

// Eine Zeile der Liste: genau die Karte (Guid, Nummer, Titel) und ihr Reservierungsbild, nie ein internes Feld (Angriffsmatrix I0074 H1).
public sealed record Boardreservierung(Guid Aufgabe, Aufgabennummer? Nummer, string Titel, Reservierungsbild Reservierung);
