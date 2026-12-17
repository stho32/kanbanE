using System.Collections.ObjectModel;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Aufgaben.Lesen;

// Die Kanten einer Aufgabe für den Leser in einer Anweisung (ADR-0120 Entscheidungen 5 und 6, A00179): „braucht“, „gebraucht von“ und „verwandt“ nur mit Gegenstücken, die der Leser nach
// Aufgabensichtbarkeit sehen darf — die Sichtbarkeit steht in derselben Anweisung, nie in einer zweiten Runde. Der Zustand „wartet“ rechnet über alle Plätze des Vorgängers (Wartesicht), nie über die
// sichtbaren; gezeigt wird je Eintrag nur dieses eine Bit. Kreis und Zahl der Nummer stehen nur unter Kreissichtbarkeit; die Reihenfolge ist Kreis, Nummer, Kennung der Aufgabe.
internal sealed class Abhaengigkeitensicht
{
    private const int Braucht = 0;
    private const int GebrauchtVon = 1;
    private const int Verwandt = 2;

    // Parameter: @AufgabeId und Sichtbarkeitsfilter.Parameter(benutzer). Spalten: Gruppe, Gegenstück-Id, Kreis, Nummer, Art des Kreises, Titel, wartet.
    private static readonly string LiesKanten = $$"""
        SELECT x.Gruppe, x.GegenId, x.Kreis, x.Nummer, x.KreisArt, x.Titel, x.Wartet
          FROM
               (
                   SELECT {{Braucht}} AS Gruppe, g.Id AS GegenId, {{Kreissichtbarkeit.Spalte("n", "n.Kennung")}} AS Kreis, {{Kreissichtbarkeit.Spalte("n", "g.Nummer")}} AS Nummer,
                          {{Kreissichtbarkeit.Spalte("n", "n.Art")}} AS KreisArt, g.Titel,
                          CASE
                              WHEN {{Wartesicht.Offen("g.Id")}}
                              THEN CAST(1 AS BIT)
                              ELSE CAST(0 AS BIT)
                          END AS Wartet
                     FROM dbo.AufgabeBraucht ab
                     JOIN dbo.Aufgabe g ON g.Id = ab.VorgaengerId
                     LEFT JOIN dbo.Nummernkreis n ON n.Id = g.NummernkreisId
                    WHERE ab.AufgabeId = @AufgabeId
                      AND {{Aufgabensichtbarkeit.IstSichtbar("g")}}
                   UNION ALL
                   SELECT {{GebrauchtVon}}, g.Id, {{Kreissichtbarkeit.Spalte("n", "n.Kennung")}}, {{Kreissichtbarkeit.Spalte("n", "g.Nummer")}}, {{Kreissichtbarkeit.Spalte("n", "n.Art")}}, g.Titel,
                          CASE
                              WHEN {{Wartesicht.Offen("@AufgabeId")}}
                              THEN CAST(1 AS BIT)
                              ELSE CAST(0 AS BIT)
                          END
                     FROM dbo.AufgabeBraucht ab
                     JOIN dbo.Aufgabe g ON g.Id = ab.AufgabeId
                     LEFT JOIN dbo.Nummernkreis n ON n.Id = g.NummernkreisId
                    WHERE ab.VorgaengerId = @AufgabeId
                      AND {{Aufgabensichtbarkeit.IstSichtbar("g")}}
                   UNION ALL
                   SELECT {{Verwandt}}, g.Id, {{Kreissichtbarkeit.Spalte("n", "n.Kennung")}}, {{Kreissichtbarkeit.Spalte("n", "g.Nummer")}}, {{Kreissichtbarkeit.Spalte("n", "n.Art")}}, g.Titel,
                          CAST(0 AS BIT)
                     FROM dbo.AufgabeVerwandt av
                     JOIN dbo.Aufgabe g ON g.Id = CASE WHEN av.NiedrigId = @AufgabeId THEN av.HochId ELSE av.NiedrigId END
                     LEFT JOIN dbo.Nummernkreis n ON n.Id = g.NummernkreisId
                    WHERE (av.NiedrigId = @AufgabeId OR av.HochId = @AufgabeId)
                      AND {{Aufgabensichtbarkeit.IstSichtbar("g")}}
               ) x
         ORDER BY x.Gruppe, x.Kreis, x.Nummer, x.GegenId;
        """;

    public async Task<Abhaengigkeitenbild> LiesAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Guid aufgabe, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [.. Sichtbarkeitsfilter.Parameter(benutzer), new("@AufgabeId", aufgabe)];
        var zeilen = await sql.LiesAsync(LiesKanten, parameter, leser =>
        {
            Aufgabennummer? nummer = null;
            var hatNummer = !leser.IsDBNull(3);
            if (hatNummer)
            {
                nummer = new Aufgabennummer(Nummernkreisarten.Aus(leser.GetString(4)), leser.GetString(2), leser.GetInt64(3));
            }

            return (Gruppe: leser.GetInt32(0), Eintrag: new Abhaengigkeitseintrag(new Aufgabenkennung(leser.GetGuid(1)), nummer, leser.GetString(5), leser.GetBoolean(6)));
        }, ct);
        return new Abhaengigkeitenbild(Gruppe(zeilen, Braucht), Gruppe(zeilen, GebrauchtVon), Gruppe(zeilen, Verwandt));
    }

    private static ReadOnlyCollection<Abhaengigkeitseintrag> Gruppe(List<(int Gruppe, Abhaengigkeitseintrag Eintrag)> zeilen, int gruppe) =>
        zeilen.Where(zeile => zeile.Gruppe == gruppe).Select(zeile => zeile.Eintrag).ToList().AsReadOnly();
}
