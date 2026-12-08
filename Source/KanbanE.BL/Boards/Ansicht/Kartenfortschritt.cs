namespace KanbanE.BL.Boards.Ansicht;

public sealed record Kartenfortschritt(int? Prozent, string? Kurzstatus, DateTimeOffset GesetztAm);
