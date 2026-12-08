using KanbanE.BL.Boards;

namespace KanbanE.BL.Boardkopie;

public abstract record Kopierergebnis
{
    private Kopierergebnis() { }

    public sealed record Dupliziert(Board Board) : Kopierergebnis;
    public sealed record TitelAbgewiesen(Titelgrund Grund) : Kopierergebnis;
    public sealed record SlugVergeben(string Slug) : Kopierergebnis;
    public sealed record VorlageUnbekannt : Kopierergebnis;
    public sealed record RechtFehlt(int VorlageId) : Kopierergebnis;
    public sealed record OhneZugang(bool SitzungErforderlich) : Kopierergebnis;
}
