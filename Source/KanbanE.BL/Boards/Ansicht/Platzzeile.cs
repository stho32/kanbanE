using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Boards.Ansicht;

internal sealed record Platzzeile(Guid Aufgabe, long Position, string Titel, string? Kreis, long? Nummer, string? Zustaendige, string? Signale,
    string? Klasse, Labeltexte Labels, DateOnly? Faellig, Herkunftsliste Herkunft);
