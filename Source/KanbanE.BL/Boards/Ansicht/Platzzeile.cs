namespace KanbanE.BL.Boards.Ansicht;

internal sealed record Platzzeile(Guid Aufgabe, long Position, string Titel, string? Kreis, long? Nummer, string? Zustaendige, string? Signale,
    string? Klasse, Kartenlabels Labels, DateOnly? Faellig, Kartenherkuenfte Herkunft);
