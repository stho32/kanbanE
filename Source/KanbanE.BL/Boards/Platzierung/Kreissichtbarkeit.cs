using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Boards.Platzierung;

// Die eine Regel, wer den Kreis einer Aufgabennummer sehen darf (ADR-0112, R00158, Angriffsmatrix I0260): der Kreis ist global (Art, nie der Slug) — oder der Leser ist
// Superadmin — oder er sieht das aktive Board, dessen Slug der Kreis ist (Recht ab „eingeladen“, wie jedes Board). Sonst fehlen Kreis, Zahl und Art der Nummer gemeinsam, und die
// Kreisadresse antwortet wie für einen Kreis, den es nicht gibt. Parameter: Sichtbarkeitsfilter.Parameter(benutzer). Der Slug eines Boards ist unveränderlich und wird nie neu
// vergeben (UQ_Board_Slug zählt gelöschte mit, Trigger TR_Nummernkreis_Kennung_Fest), also meint der Kreis für immer dasselbe Board.
internal static class Kreissichtbarkeit
{
    public static string IstSichtbar(string kreisAlias) => $$"""
        ({{kreisAlias}}.Art = '{{Nummernkreisarten.GlobalWert}}'
            OR @IstSuperadmin = 1
            OR EXISTS
               (
                   SELECT 1
                     FROM dbo.Board b
                    WHERE b.Slug = {{kreisAlias}}.Kennung
                      AND {{Boardzustand.Aktiv("b")}}
                      AND {{Sichtbarkeitsfilter.BoardBIstSichtbar}}
               ))
        """;

    // Der Wert einer Spalte der Nummer (Kennung, Nummer oder Art) nur für den, der den Kreis sehen darf: alle drei Spalten gehen durch denselben Baustein und werden
    // gemeinsam NULL (Matrix A8: der Leser der Karte prüft nur die Nummer und liest dann die Kennung).
    public static string Spalte(string kreisAlias, string wert) => $$"""
        CASE
            WHEN {{IstSichtbar(kreisAlias)}}
            THEN {{wert}}
        END
        """;
}
