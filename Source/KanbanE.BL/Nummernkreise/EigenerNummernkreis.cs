namespace KanbanE.BL.Nummernkreise;

public sealed record EigenerNummernkreis(int Id, string Kennung, long Letzte)
{
    public long Naechste => Letzte + 1;
}
