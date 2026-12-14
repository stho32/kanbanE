namespace KanbanE.BL.Aufgaben.Liste;

public abstract record Aufgabenabfrageergebnis
{
    public sealed record Gelesen(Aufgabenabfrage Abfrage) : Aufgabenabfrageergebnis;
    public sealed record FormFalsch(Aufgabenformgrund Grund) : Aufgabenabfrageergebnis;
}
