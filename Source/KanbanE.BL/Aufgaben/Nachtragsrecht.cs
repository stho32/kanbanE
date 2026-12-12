using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;

namespace KanbanE.BL.Aufgaben;

// Das Recht, an einer Aufgabe einen Kommentar nachzutragen (ADR-0080 Festlegung 4, PO #269 I0241 (2)): Administrator auf mindestens einem für
// den Benutzer sichtbaren, nicht archivierten Board der Aufgabe, oder Superadmin. Die Aktion hat kein Board; wie beim Bearbeitungsrecht zählt
// nur, was sichtbar ist — kein Hinweis auf weitere Boards. Key erbt die Rechte des Eigentümers, die Wer-Person gibt keins (ADR-0072).
internal static class Nachtragsrecht
{
    public static bool Gilt(AngemeldeterBenutzer benutzer, SichtbarePlaetze plaetze)
    {
        if (benutzer.IstSuperadmin)
        {
            return true;
        }

        foreach (var platz in plaetze)
        {
            if (platz.Administrierbar)
            {
                return true;
            }
        }

        return false;
    }
}
