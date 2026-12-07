using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Benutzerverwaltung;

public static class Benutzersuchpruefung
{
    private const int KleinsteSuchlaenge = 1;

    public static string? Pruefe(Abfragewert q)
    {
        if (q.Text is null)
        {
            return null;
        }

        return Suchtextregel.Bereinige(q.Text, KleinsteSuchlaenge);
    }
}
