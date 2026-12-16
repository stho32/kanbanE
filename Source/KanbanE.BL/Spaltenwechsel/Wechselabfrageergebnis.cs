namespace KanbanE.BL.Spaltenwechsel;

public abstract record Wechselabfrageergebnis
{
    public sealed record Gelesen(Wechselabfrage Abfrage) : Wechselabfrageergebnis;
    public sealed record FormFalsch(Wechselformgrund Grund) : Wechselabfrageergebnis;
}
