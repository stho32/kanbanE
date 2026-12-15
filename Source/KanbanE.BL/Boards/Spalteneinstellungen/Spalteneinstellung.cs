namespace KanbanE.BL.Boards.Spalteneinstellungen;

// Der ganze Stand der fünf Einstellungen einer Spalte (ADR-0103 Entscheidung 1). Die Vorgabe einer Spalte ohne Einstellung: keine Grenze, keine Notiz, keine Farbe, kein Eigentümer, Trenner aus.
public sealed record Spalteneinstellung(int? WipGrenze, string? Notiz, string? Farbe, string? Eigentuemer, bool Datumstrenner)
{
    public static Spalteneinstellung Vorgabe { get; } = new(null, null, null, null, false);
}
