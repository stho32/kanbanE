namespace KanbanE.BL.Benutzerverwaltung;

public sealed record Benutzerlistenform(string Suchtext, int Seite, int ProSeite)
{
    public long Ueberspringen => (long)(Seite - 1) * ProSeite;
}
