using KanbanE.BL.Personen.Kuerzelwechsel;

namespace KanbanE.BL.Benutzerverwaltung.Kuerzelwechsel;

public abstract record Kuerzelaenderung
{
    private Kuerzelaenderung() { }

    public sealed record FolgenGezaehlt(Kuerzelfolgen Folgen, string Stand) : Kuerzelaenderung;
    public sealed record Gewechselt(string Kuerzel, string Name, int PersonId, int? BenutzerId) : Kuerzelaenderung;
    public sealed record OhneKuerzelrecht : Kuerzelaenderung;
    public sealed record PersonUnbekannt : Kuerzelaenderung;
    public sealed record Ausgetauscht : Kuerzelaenderung;
    public sealed record NeuesUngueltig : Kuerzelaenderung;
    public sealed record NeuesGleichAltes : Kuerzelaenderung;
    public sealed record NeuesVergeben : Kuerzelaenderung;
    public sealed record Unbestaetigt : Kuerzelaenderung;
}
