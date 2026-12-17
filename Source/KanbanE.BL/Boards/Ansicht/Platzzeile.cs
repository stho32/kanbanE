using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Boards.Ansicht;

internal sealed record Platzzeile(Guid Aufgabe, long Position, string Titel, Aufgabennummer? Nummer, string? Zustaendige, string? Signale,
    string? Klasse, Kartenlabels Labels, DateOnly? Faellig, Kartenherkuenfte Herkunft, Kartenfortschritt? Fortschritt = null, Reservierungsbild? Reservierung = null);
