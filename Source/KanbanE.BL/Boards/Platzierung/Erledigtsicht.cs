using KanbanE.BL.Boards.Berichtsbasis;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Platzierung;

// Die eine Antwort auf „ist die Aufgabe noch offen“ als SQL-Prädikat (PO #109 (1), (1b), ADR-0120 Entscheidung 5): erledigt heißt, die Aufgabe liegt auf mindestens einem aktiven Board
// und auf jedem ihrer aktiven Boards in dessen wirksamer Erledigt-Spalte; ohne Platz auf einem aktiven Board ist sie nicht erledigt. Der Zustand rechnet über alle Plätze, nicht nur über die
// sichtbaren — er hängt nie vom Leser ab. Die Arbeit hängt an den Plätzen der einen Aufgabe (IX_Platz_Aufgabe), nie an der Größe einer Spalte. Gelesen wird nur hier und über die Lesestelle
// der Berichtsbasis; ab I0111 kommt „archiviert“ als eine Zeile dazu.
internal static class Erledigtsicht
{
    // `aufgabeId` ist der SQL-Ausdruck der Aufgaben-Id.
    public static string Offen(string aufgabeId) => $$"""
        (NOT EXISTS
            (
                SELECT 1
                  FROM dbo.Platz ap
                  JOIN dbo.Board ab ON ab.Id = ap.BoardId
                 WHERE ap.AufgabeId = {{aufgabeId}}
                   AND {{Boardzustand.Aktiv("ab")}}
            )
            OR EXISTS
            (
                SELECT 1
                  FROM dbo.Platz op
                  JOIN dbo.Board ob ON ob.Id = op.BoardId
                 WHERE op.AufgabeId = {{aufgabeId}}
                   AND {{Boardzustand.Aktiv("ob")}}
                   AND op.SpalteId <> {{Boardberichtsbasis.WirksameErledigtSpalte("ob")}}
            ))
        """;
}
