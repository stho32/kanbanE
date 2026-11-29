namespace KanbanE.BL.Aufgaben;

public abstract record Aufgabeneingabeergebnis
{
    public sealed record Gueltig(Aufgabeneingabe Eingabe) : Aufgabeneingabeergebnis;
    public sealed record UngueltigerTitel : Aufgabeneingabeergebnis;
    public sealed record UngueltigeZustaendige : Aufgabeneingabeergebnis;
}
