namespace KanbanE.BL.Aufgaben;

public sealed record AngelegteAufgabe(Guid Id, string Kreis, long Nummer, string Titel, int BoardId, string Board, int SpalteId, string Spaltenname,
    Kuerzelliste Zustaendige);
