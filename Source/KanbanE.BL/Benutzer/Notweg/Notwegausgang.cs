namespace KanbanE.BL.Benutzer.Notweg;

public sealed record Notwegausgang(Notwegstatus Status, int BeendeteSitzungen = 0);
