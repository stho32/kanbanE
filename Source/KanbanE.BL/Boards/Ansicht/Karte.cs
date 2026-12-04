using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Boards.Ansicht;

public sealed record Karte(Guid Aufgabe, Kartennummer? Nummer, string Titel, Kartenzustaendige Zustaendige, Kartensignale Signale,
    string? Klasse, Labeltexte Labels, DateOnly? Faellig, Herkunftsliste Herkunft);
