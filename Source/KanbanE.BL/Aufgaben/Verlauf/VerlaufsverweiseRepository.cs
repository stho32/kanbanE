using System.Text.Json;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben.Verlauf;

// Löst die Verweise einer Seite des Verlaufs auf (ADR-0121 Festlegung 6): alle Verweisarten in EINER Abfrage (UNION ALL, je Art eine Menge als JSON-Parameter), die der neuen Aufgaben einer Ausgliederung
// in einer zweiten — die Zahl der Abfragen hängt nie von der Zahl der Einträge ab. Boards und ihre Spalten kommen nur, wenn der Betrachter das Board heute sieht (aktiv und mit Recht); die Namen
// einer Person sind heutige Namen über den Primärschlüssel, nie der Anmeldename.
internal sealed class VerlaufsverweiseRepository
{
    private readonly AufgabenangabenRepository _aufgaben = new();

    private static readonly string LiesVerweise = $$"""
        (SELECT N'P' AS Art, p.Id AS Schluessel, CAST(p.Kuerzel AS NVARCHAR(400)) COLLATE DATABASE_DEFAULT AS A, CAST(p.Name AS NVARCHAR(400)) COLLATE DATABASE_DEFAULT AS B, CAST(NULL AS NVARCHAR(400)) AS C, CASE WHEN p.StillgelegtAm IS NULL THEN 0 ELSE 1 END AS Z1, CAST(NULL AS INT) AS Z2
          FROM dbo.Person p
         WHERE p.Id IN (SELECT j.Id FROM OPENJSON(@Personen) WITH (Id INT '$') j))
         UNION ALL
        (SELECT N'B', bn.Id, CAST(p.Kuerzel AS NVARCHAR(400)) COLLATE DATABASE_DEFAULT, CAST(p.Name AS NVARCHAR(400)) COLLATE DATABASE_DEFAULT, NULL, CASE WHEN p.StillgelegtAm IS NULL THEN 0 ELSE 1 END, p.Id
          FROM dbo.Benutzer bn
          JOIN dbo.Person   p ON p.Id = bn.PersonId
         WHERE bn.Id IN (SELECT j.Id FROM OPENJSON(@Benutzer) WITH (Id INT '$') j))
         UNION ALL
        (SELECT N'T', b.Id, CAST(b.Slug AS NVARCHAR(400)) COLLATE DATABASE_DEFAULT, CAST(b.Titel AS NVARCHAR(400)) COLLATE DATABASE_DEFAULT, NULL, 0, NULL
          FROM dbo.Board b
         WHERE b.Id IN (SELECT j.Id FROM OPENJSON(@Boards) WITH (Id INT '$') j)
           AND {{Boardzustand.Aktiv("b")}}
           AND {{Sichtbarkeitsfilter.BoardBIstSichtbar}})
         UNION ALL
        (SELECT N'S', s.Id, CAST(CASE WHEN s.EntferntAm IS NULL THEN s.Name END AS NVARCHAR(400)) COLLATE DATABASE_DEFAULT, NULL, NULL, CASE WHEN s.EntferntAm IS NULL THEN 0 ELSE 1 END, s.BoardId
          FROM dbo.Spalte s
          JOIN dbo.Board  b ON b.Id = s.BoardId
         WHERE s.Id IN (SELECT j.Id FROM OPENJSON(@Spalten) WITH (Id INT '$') j)
           AND {{Boardzustand.Aktiv("b")}}
           AND {{Sichtbarkeitsfilter.BoardBIstSichtbar}})
         UNION ALL
        (SELECT N'K', k.Id, CAST(k.Schluessel AS NVARCHAR(400)) COLLATE DATABASE_DEFAULT, NULL, NULL, 0, NULL
          FROM dbo.Klasse k
         WHERE k.Id IN (SELECT j.Id FROM OPENJSON(@Klassen) WITH (Id INT '$') j))
         UNION ALL
        (SELECT N'G', s.Id, CAST(s.Schluessel AS NVARCHAR(400)) COLLATE DATABASE_DEFAULT, CAST(e.Bezeichnung AS NVARCHAR(400)) COLLATE DATABASE_DEFAULT, NULL, 0, NULL
          FROM dbo.Signal         s
          JOIN dbo.Signaleinrichtung e ON e.SignalId = s.Id
         WHERE s.Id IN (SELECT j.Id FROM OPENJSON(@Signale) WITH (Id INT '$') j))
         UNION ALL
        (SELECT N'A', a.Id, CAST(a.Kuerzel AS NVARCHAR(400)) COLLATE DATABASE_DEFAULT, NULL, NULL, 0, NULL
          FROM dbo.Anwendung a
         WHERE a.Id IN (SELECT j.Id FROM OPENJSON(@Anwendungen) WITH (Id INT '$') j))
         UNION ALL
        (SELECT N'L', 0, CAST(r.Kuerzel AS NVARCHAR(400)) COLLATE DATABASE_DEFAULT, CAST(p.Kuerzel AS NVARCHAR(400)) COLLATE DATABASE_DEFAULT, CAST(p.Name AS NVARCHAR(400)) COLLATE DATABASE_DEFAULT, CASE WHEN p.StillgelegtAm IS NULL THEN 0 ELSE 1 END, p.Id
          FROM dbo.Kuerzelregister r
          JOIN dbo.Person          p ON p.Id = r.PersonId
         WHERE r.Kuerzel IN (SELECT j.Kuerzel FROM OPENJSON(@Kuerzel) WITH (Kuerzel NVARCHAR(8) '$') j))
         UNION ALL
        (SELECT N'U', 0, CAST(t.Id AS NVARCHAR(36)) COLLATE DATABASE_DEFAULT, CAST(t.Text AS NVARCHAR(400)) COLLATE DATABASE_DEFAULT, NULL, 0, NULL
          FROM dbo.AufgabeTeilaufgabe t
         WHERE t.AufgabeId = @AufgabeId
           AND t.Id IN (SELECT j.Id FROM OPENJSON(@Teilaufgaben) WITH (Id UNIQUEIDENTIFIER '$') j));
        """;

    public async Task<AufgeloesteVerweise> LiesAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Guid aufgabe, Verweisbedarf bedarf, CancellationToken ct)
    {
        var verweise = AufgeloesteVerweise.Leer;
        if (bedarf.BrauchtVerweise)
        {
            Abfrageparameter[] parameter =
            [
                .. Sichtbarkeitsfilter.Parameter(benutzer),
                new("@AufgabeId", aufgabe), new("@Personen", Json(bedarf.Personen)), new("@Benutzer", Json(bedarf.Benutzer)), new("@Boards", Json(bedarf.Boards)),
                new("@Spalten", Json(bedarf.Spalten)), new("@Klassen", Json(bedarf.Klassen)), new("@Signale", Json(bedarf.Signale)), new("@Anwendungen", Json(bedarf.Anwendungen)),
                new("@Kuerzel", Json(bedarf.Kuerzel)), new("@Teilaufgaben", Json(bedarf.Teilaufgaben.Select(id => id.ToString("D"))))
            ];
            var zeilen = await sql.LiesAsync(LiesVerweise, parameter, leser => new Verweiszeile(leser.GetString(0), leser.GetInt32(1), leser.IsDBNull(2) ? null : leser.GetString(2),
                leser.IsDBNull(3) ? null : leser.GetString(3), leser.IsDBNull(4) ? null : leser.GetString(4), leser.GetInt32(5), leser.IsDBNull(6) ? null : leser.GetInt32(6)), ct);
            verweise = Baue(zeilen);
        }

        var neueAufgaben = await LiesNeueAufgabenAsync(sql, benutzer, bedarf.NeueAufgaben, ct);
        return verweise with { NeueAufgaben = neueAufgaben };
    }

    private async Task<IReadOnlyDictionary<Guid, string>> LiesNeueAufgabenAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, IReadOnlySet<Guid> neue, CancellationToken ct)
    {
        var gibtEsKeine = neue.Count == 0;
        if (gibtEsKeine)
        {
            return new Dictionary<Guid, string>();
        }

        var sichtbar = await _aufgaben.LiesSichtbareAsync(sql, benutzer, neue, ct);
        return sichtbar.Where(paar => paar.Value.Nummer is not null).ToDictionary(paar => paar.Key, paar => paar.Value.Nummer!.Anzeige);
    }

    private static string Json<T>(IEnumerable<T> werte) => JsonSerializer.Serialize(werte);

    private static AufgeloesteVerweise Baue(List<Verweiszeile> zeilen)
    {
        IEnumerable<Verweiszeile> Art(string art) => zeilen.Where(zeile => zeile.Art == art);
        return new AufgeloesteVerweise(
            Art("P").ToDictionary(zeile => zeile.Schluessel, zeile => new Verlaufsperson(zeile.A!, zeile.B!, zeile.Z1 == 1)),
            Art("B").ToDictionary(zeile => zeile.Schluessel, zeile => (zeile.Z2!.Value, new Verlaufsperson(zeile.A!, zeile.B!, zeile.Z1 == 1))),
            Art("T").ToDictionary(zeile => zeile.Schluessel, zeile => (zeile.A!, zeile.B!)),
            Art("S").ToDictionary(zeile => zeile.Schluessel, zeile => zeile.A),
            Art("K").ToDictionary(zeile => zeile.Schluessel, zeile => zeile.A!),
            Art("G").ToDictionary(zeile => zeile.Schluessel, zeile => (zeile.A!, zeile.B!)),
            Art("A").ToDictionary(zeile => zeile.Schluessel, zeile => zeile.A!),
            Art("L").ToDictionary(zeile => zeile.A!, zeile => new Verlaufsperson(zeile.B!, zeile.C!, zeile.Z1 == 1), StringComparer.Ordinal),
            Art("U").ToDictionary(zeile => Guid.ParseExact(zeile.A!, "D"), zeile => zeile.B!),
            new Dictionary<Guid, string>());
    }

    private sealed record Verweiszeile(string Art, int Schluessel, string? A, string? B, string? C, int Z1, int? Z2);
}
