namespace KanbanE.BL.Aufgaben.Fortschritt;

public sealed record Fortschrittsanfrage
{
    internal Fortschrittsanfrage(int? prozent, string? kurzstatus)
    {
        Prozent = prozent;
        Kurzstatus = kurzstatus;
    }

    public int? Prozent { get; }
    public string? Kurzstatus { get; }
}
