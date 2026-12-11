namespace KanbanE.BL.Benutzer.Handelnde;

// Handelnder ist null, wenn der Eigentümer des Keys selbst handelt (kein Kopf oder sein eigenes Kürzel); Abweisungscode ist null, wenn der Aufruf zugelassen ist.
public sealed record Handelndenergebnis(Handelnder? Handelnder, string? Abweisungscode)
{
    public static readonly Handelndenergebnis Eigene = new(null, null);

    public static Handelndenergebnis Als(Handelnder handelnder) => new(handelnder, null);

    public static Handelndenergebnis Abgewiesen(string code) => new(null, code);

    public bool IstAbgewiesen => Abweisungscode is not null;
}
