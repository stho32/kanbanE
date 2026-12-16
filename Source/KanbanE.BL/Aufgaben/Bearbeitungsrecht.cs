using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;

namespace KanbanE.BL.Aufgaben;

// Die eine Regel für Lesen (darfBearbeiten) und Ändern (ADR-0048 Entscheidung 8-A): bearbeiten auf mindestens einem
// nicht gelöschten Board der Aufgabe, oder Superadmin, oder die Aufgabe ist ohne Board und gehört dem Aufrufer (ADR-0123 Nr. 2).
internal static class Bearbeitungsrecht
{
    public static bool Gilt(AngemeldeterBenutzer benutzer, SichtbarePlaetze plaetze)
    {
        if (benutzer.IstSuperadmin || plaetze.IstEigeneOhneBoard)
        {
            return true;
        }

        foreach (var platz in plaetze)
        {
            if (platz.Bearbeitbar)
            {
                return true;
            }
        }

        return false;
    }
}
