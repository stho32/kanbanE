using KanbanE.BL.Boards.Platzierung;

namespace KanbanE.BL.Aufgaben.Abhaengigkeiten;

// „wartet auf“ der Karten einer Seite (ADR-0120 Entscheidung 5, B1788): eine Anweisung für alle Karten, Arbeit ∝ Kanten der Karten × Plätze der Vorgänger, nie ∝ Größe der Erledigt-Spalte.
// Die Hinweise FORCE ORDER und LOOP JOIN halten den Plan an den Kanten der Karten: ohne ihn wählt der Optimierer bei wenigen tausend Aufgaben einen Hash-Join mit Durchlauf der ganzen Aufgabentabelle, und die
// gelesenen Zeilen wachsen mit der Zahl der Aufgaben des Hauses (Probe B1783: 1 731 bei 1 000, 10 731 bei 10 000 Karten der Erledigt-Spalte). Mit ihm sucht jede Kante ihren Vorgänger über den Schlüssel.
// Nur sichtbare offene Vorgänger zählen (Sichtbarkeit in derselben Anweisung); die Nummer steht nur, wenn der Leser den Kreis der Nummer sieht.
internal static class Kartenwartet
{
    // Parameter: @AufgabeIds (JSON-Liste der Karten-Ids) und Sichtbarkeitsfilter.Parameter(benutzer).
    public static readonly string LiesWartende = $$"""
        SELECT ab.AufgabeId, {{Kreissichtbarkeit.Spalte("n", "v.Nummer")}} AS Nummer
          FROM OPENJSON(@AufgabeIds) WITH (Id UNIQUEIDENTIFIER '$') k
          JOIN dbo.AufgabeBraucht ab ON ab.AufgabeId = k.Id
          JOIN dbo.Aufgabe v ON v.Id = ab.VorgaengerId
          LEFT JOIN dbo.Nummernkreis n ON n.Id = v.NummernkreisId
         WHERE {{Wartesicht.Offen("v.Id")}}
           AND {{Aufgabensichtbarkeit.IstSichtbar("v")}}
        OPTION (FORCE ORDER, LOOP JOIN);
        """;
}
