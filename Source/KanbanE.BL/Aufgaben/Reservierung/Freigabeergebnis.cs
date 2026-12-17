namespace KanbanE.BL.Aufgaben.Reservierung;

public abstract record Freigabeergebnis
{
    private Freigabeergebnis() { }

    public sealed record Freigegeben : Freigabeergebnis;
    public sealed record OhneSchloss : Freigabeergebnis;
    public sealed record Vergeben : Freigabeergebnis;
    public sealed record Geaendert : Freigabeergebnis;
    public sealed record NichtGefunden : Freigabeergebnis;
    public sealed record OhneBearbeitungsrecht : Freigabeergebnis;
}
