namespace KanbanE.BL.Benutzerverwaltung;

public abstract record Suchergebnis
{
    public sealed record MitTreffern(Benutzertreffer Treffer, bool Mehr) : Suchergebnis;
    public sealed record SuchtextUngueltig : Suchergebnis;
}
