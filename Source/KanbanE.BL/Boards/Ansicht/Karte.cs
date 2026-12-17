using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Boards.Ansicht;

public sealed record Karte(Guid Aufgabe, Aufgabennummer? Nummer, string Titel, Kartenzustaendige Zustaendige, Kartensignale Signale,
    string? Klasse, Kartenlabels Labels, DateOnly? Faellig, Kartenherkuenfte Herkunft, Kartenfortschritt? Fortschritt = null, Wartehinweis? Wartet = null, Reservierungsbild? Reservierung = null);
