using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Platzierung;

// Die eine Sichtbarkeitsregel der Aufgaben als SQL-Prädikat (ADR-0097 Entscheidung 1, Angriffsmatrix I0035 B1): eine Aufgabe ist sichtbar, wenn sie einen Platz auf einem aktiven
// Board hat, das der Aufrufer sieht — oder wenn der Superadmin sie ansieht und sie gar keinen Platz hat (verwaist). Dieselbe Antwort wie
// PlatzRepository.LiesSichtbareDerAufgabeAsync(...).SiehtDieAufgabe; der Äquivalenztest hält beide zusammen. Parameter: Sichtbarkeitsfilter.Parameter(benutzer).
// Auch die Filter nach Board und Spalte stehen hier, denn sie sind Fragen an dieselben Plätze — nur das Topic Boards liest Platz und Board gemeinsam (ArchitekturTests R4).
internal static class Aufgabensichtbarkeit
{
    public static string IstSichtbar(string aufgabeId) => $$"""
        (EXISTS
            (
                SELECT 1
                  FROM dbo.Platz sp
                  JOIN dbo.Board b ON b.Id = sp.BoardId
                 WHERE sp.AufgabeId = {{aufgabeId}}
                   AND {{Boardzustand.Aktiv("b")}}
                   AND {{Sichtbarkeitsfilter.BoardBIstSichtbar}}
            )
            OR (@IstSuperadmin = 1
                AND NOT EXISTS
                    (
                        SELECT 1
                          FROM dbo.Platz vp
                         WHERE vp.AufgabeId = {{aufgabeId}}
                    )))
        """;

    // Ein Platz der Aufgabe auf dem gewählten, aktiven und sichtbaren Board (Parameter @BoardId), bei @SpalteId nur in dieser Spalte.
    public static string AufBoard(string aufgabeId, bool nurInSpalte)
    {
        var spaltenbedingung = string.Empty;
        if (nurInSpalte)
        {
            spaltenbedingung = "AND bp.SpalteId = @SpalteId";
        }

        return $$"""
            EXISTS
                (
                    SELECT 1
                      FROM dbo.Platz bp
                      JOIN dbo.Board b ON b.Id = bp.BoardId
                     WHERE bp.AufgabeId = {{aufgabeId}}
                       AND bp.BoardId = @BoardId
                       {{spaltenbedingung}}
                       AND {{Boardzustand.Aktiv("b")}}
                       AND {{Sichtbarkeitsfilter.BoardBIstSichtbar}}
                )
            """;
    }
}
