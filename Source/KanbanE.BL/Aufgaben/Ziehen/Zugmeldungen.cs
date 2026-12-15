using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Ziehen;

// Die Meldungen eines gelungenen Zuges (B1622, ADR-0110 Festlegung 5, Angriffsmatrix E4, F7, F8): `aufgabe.bewegt` einmal, nur am Board des Zuges — nur dort wechselt die Karte die
// Spalte —, und `aufgabe.geaendert` einmal an jedem Board der Aufgabe, wenn Reservierung oder Zuständigkeit geschrieben wurden (beide gelten für die Aufgabe). Gesendet wird erst
// nach dem Commit; ein Zug ohne Wirkung (204, Abweisung, Rückrollen) meldet nichts, weil es ihn hier nicht gibt.
internal static class Zugmeldungen
{
    private const string Aenderung = "aufgabe.geaendert";

    public static IReadOnlyList<GeschriebenesEreignis> Bilde(Zugbild bild, IEnumerable<int> boardsDerAufgabe, DateTimeOffset jetzt)
    {
        List<GeschriebenesEreignis> meldungen = [bild.Bewegt];
        if (bild.LetzteAufgabenzeile is long nummer)
        {
            meldungen.AddRange(boardsDerAufgabe.Select(board => new GeschriebenesEreignis(nummer, board, Aenderung, jetzt, bild.Aufgabe)));
        }

        return meldungen;
    }
}
