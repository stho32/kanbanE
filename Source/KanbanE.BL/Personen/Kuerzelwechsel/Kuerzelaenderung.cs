namespace KanbanE.BL.Personen.Kuerzelwechsel;

public abstract record Kuerzelaenderung
{
    private Kuerzelaenderung() { }

    public sealed record FolgenGezaehlt(Kuerzelfolgen Folgen) : Kuerzelaenderung;
    public sealed record Gewechselt(string Kuerzel, string Name, int PersonId, int? BenutzerId) : Kuerzelaenderung;
    public sealed record KeinRecht : Kuerzelaenderung;
    public sealed record Unbekannt : Kuerzelaenderung;
    public sealed record NeuesUngueltig : Kuerzelaenderung;
    public sealed record Unveraendert : Kuerzelaenderung;
    public sealed record Vergeben : Kuerzelaenderung;
    public sealed record Unbestaetigt : Kuerzelaenderung;
}
