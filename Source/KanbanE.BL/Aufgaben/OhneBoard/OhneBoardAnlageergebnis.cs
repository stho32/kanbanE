namespace KanbanE.BL.Aufgaben.OhneBoard;

public abstract record OhneBoardAnlageergebnis
{
    // Ohne Board, Spalte und Nummer: die Aufgabe hat noch keinen Platz (ADR-0108).
    public sealed record Angelegt(Guid Id, string Titel, Kuerzelliste Zustaendige) : OhneBoardAnlageergebnis;
    public sealed record TitelAbgelehnt : OhneBoardAnlageergebnis;
    public sealed record ZustaendigeAbgelehnt : OhneBoardAnlageergebnis;
    public sealed record UnbekannteZustaendige(Kuerzelliste Kuerzel) : OhneBoardAnlageergebnis;
    public sealed record StillgelegteZustaendige(Kuerzelliste Kuerzel) : OhneBoardAnlageergebnis;
}
