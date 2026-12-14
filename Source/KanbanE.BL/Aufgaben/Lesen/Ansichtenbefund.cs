namespace KanbanE.BL.Aufgaben.Lesen;

// Welche Daten eine Aufgabe für die wahlfreien Ansichten hat; I0119/I0120 und I0125 setzen ihr Flag, wenn ihre Daten stehen.
internal sealed record Ansichtenbefund(bool HatKosten, bool HatCommits, bool HatLaeufe)
{
    public static readonly Ansichtenbefund Keiner = new(false, false, false);
}
