using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Platzierung;

// Die eine Sichtbarkeitsregel der Aufgaben als SQL-Prädikat (ADR-0097 Entscheidung 1, ADR-0123 mit Nachtrag 2026-12-16, Angriffsmatrix I0035 B1, I0128 B): eine Aufgabe ist sichtbar,
// wenn sie einen Platz auf einem aktiven Board hat, das der Aufrufer sieht (Zweig 1) — oder wenn sie „ohne Board“ ist und der Aufrufer Superadmin oder ihr Anleger ist (Zweig 2).
// „Ohne Board“ heißt: auf keinem nicht gelöschten Board; ein archiviertes Board ist ein Board, eine Aufgabe nur darauf sieht niemand. Der Anleger sieht eine Aufgabe, die nur noch auf
// gelöschten Boards liegt, nur, solange er auf einem davon noch eine BoardRecht-Zeile hat (Q1 = B: ein Entzug wirkt auch nach dem Löschen des Boards). Zuständige sehen nicht.
// Dieselbe Antwort wie PlatzRepository.LiesSichtbareDerAufgabeAsync(...).SiehtDieAufgabe; der Äquivalenztest hält die Fassungen zusammen. Parameter: Sichtbarkeitsfilter.Parameter(benutzer).
// Auch die Filter nach Board und Spalte stehen hier, denn sie sind Fragen an dieselben Plätze — nur das Topic Boards liest Platz und Board gemeinsam (ArchitekturTests R4).
internal static class Aufgabensichtbarkeit
{
    // Beide Zweige zusammen: für Einzelwege, den Nummernweg und die Zahl des Superadmin.
    public static string IstSichtbar(string aufgabe) => $$"""
        ({{AufSichtbarenBoard($"{aufgabe}.Id")}}
            OR {{OhneBoardSicht(aufgabe)}})
        """;

    // Zweig 1: ein Platz der Aufgabe auf einem aktiven Board, das der Aufrufer sieht.
    public static string AufSichtbarenBoard(string aufgabeId) => $$"""
        EXISTS
            (
                SELECT 1
                  FROM dbo.Platz sp
                  JOIN dbo.Board b ON b.Id = sp.BoardId
                 WHERE sp.AufgabeId = {{aufgabeId}}
                   AND {{Boardzustand.Aktiv("b")}}
                   AND {{Sichtbarkeitsfilter.BoardBIstSichtbar}}
            )
        """;

    // Zweig 2: die Aufgabe ist ohne Board und der Aufrufer Superadmin oder ihr Anleger — der Anleger bei nur gelöschten Boards mit verbliebenem Recht auf einem davon.
    // `aufgabe` ist der Alias der Aufgabenzeile (Spalten Id und AngelegtVonBenutzerId). Ein Platz auf einem nicht gelöschten Board schließt den Zweig aus; Zweig 1 und 2 sind disjunkt.
    public static string OhneBoardSicht(string aufgabe) => $$"""
        (NOT EXISTS
            (
                SELECT 1
                  FROM dbo.Platz vp
                  JOIN dbo.Board vb ON vb.Id = vp.BoardId
                 WHERE vp.AufgabeId = {{aufgabe}}.Id
                   AND {{Boardzustand.NichtGeloescht("vb")}}
            )
            AND (@IstSuperadmin = 1
                OR ({{aufgabe}}.AngelegtVonBenutzerId = @BenutzerId
                    AND (NOT EXISTS
                            (
                                SELECT 1
                                  FROM dbo.Platz ap
                                  JOIN dbo.Board ab ON ab.Id = ap.BoardId
                                 WHERE ap.AufgabeId = {{aufgabe}}.Id
                                   AND {{Boardzustand.Geloescht("ab")}}
                            )
                        OR EXISTS
                            (
                                SELECT 1
                                  FROM dbo.Platz gp
                                  JOIN dbo.Board gb ON gb.Id = gp.BoardId
                                  JOIN dbo.BoardRecht gr ON gr.BoardId = gb.Id
                                 WHERE gp.AufgabeId = {{aufgabe}}.Id
                                   AND {{Boardzustand.Geloescht("gb")}}
                                   AND gr.BenutzerId = @BenutzerId
                                   AND gr.Stufe >= @Eingeladen
                            )))))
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
