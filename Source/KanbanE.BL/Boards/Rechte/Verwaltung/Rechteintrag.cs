namespace KanbanE.BL.Boards.Rechte.Verwaltung;

public sealed record Rechteintrag(int BenutzerId, string Kuerzel, string Name, Boardstufe Stufe, DateTimeOffset Seit, bool Ich);
