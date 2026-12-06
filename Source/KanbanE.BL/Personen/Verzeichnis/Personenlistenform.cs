namespace KanbanE.BL.Personen.Verzeichnis;

public sealed record Personenlistenform(string Suchtext, Personenart? Art, int Seite, int ProSeite, Personenfilter Filter = Personenfilter.Alle,
    Suchbereich Suchbereich = Suchbereich.NameUndKuerzel)
{
    public long Ueberspringen => (long)(Seite - 1) * ProSeite;
}
