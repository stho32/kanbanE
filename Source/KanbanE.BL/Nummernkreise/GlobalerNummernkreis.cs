namespace KanbanE.BL.Nummernkreise;

public sealed record GlobalerNummernkreis(int Id, string Praefix, long Letzte)
{
    public long Naechste => Letzte + 1;
}
