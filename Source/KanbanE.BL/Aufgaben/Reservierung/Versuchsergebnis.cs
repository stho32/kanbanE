namespace KanbanE.BL.Aufgaben.Reservierung;

internal abstract record Versuchsergebnis
{
    private Versuchsergebnis() { }

    public sealed record Neu : Versuchsergebnis;
    public sealed record Verlaengert : Versuchsergebnis;
    public sealed record Uebernommen(Reservierungshalter AlterHalter, int AltePersonId) : Versuchsergebnis;
    public sealed record Vergeben : Versuchsergebnis;
}
