using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Aufgaben.Verlauf;

// Der lesende Zugang auf die beiden Historientabellen einer Aufgabe (ADR-0121 Festlegungen 4–7, A00180): UNION ALL von dbo.AufgabeEreignis und dbo.Spaltenwechsel je AufgabeId,
// der Anlegezugang auf dem Anlegeboard gefaltet, die Sicht je Zeile in SQL eingeordnet — Zählung und Seite stehen im selben Rumpf (V1), „Verborgen“ fehlt in beiden.
// Für „aufgabe.beschreibung“ und „aufgabe.commits“ liest die Abfrage nur die Länge bzw. die Zahl (V6), aus „aufgabe.angelegt“ entfernt sie den Idempotenzschlüssel.
// Jeder Wert des Aufrufers ist ein Parameter; der Text der Abfrage ist fest. Das Repository schreibt nie und kennt weder Rechte der Aufgabe noch Anzeige.
internal sealed class AufgabenverlaufRepository
{
    private const int Voll = (int)Verlaufssichtart.Voll;
    private const int OhneOrt = (int)Verlaufssichtart.OhneOrt;
    private const int Anonym = (int)Verlaufssichtart.Anonym;
    private const int Verborgen = (int)Verlaufssichtart.Verborgen;

    private static readonly string Rumpf = $$"""
        WITH Zeilen AS
        (
            SELECT e.Nr, e.Zeitpunkt, e.GeschriebenAm, e.Nachgetragen, e.BenutzerId, e.PersonId, 0 AS Herkunft, e.Art, e.BoardId,
                   CAST(NULL AS INT) AS VonSpalteId, CAST(NULL AS INT) AS NachSpalteId,
                   CASE e.Art
                       WHEN N'aufgabe.beschreibung' THEN CAST(ISNULL(DATALENGTH(e.NeuerWert) / 2, 0) AS NVARCHAR(20))
                       WHEN N'aufgabe.commits'      THEN CAST((SELECT COUNT(*) FROM OPENJSON(e.NeuerWert, '$.commits')) AS NVARCHAR(20))
                       WHEN N'aufgabe.angelegt'     THEN JSON_MODIFY(e.NeuerWert, '$.key', NULL)
                       ELSE e.NeuerWert
                   END AS NeuerWert,
                   CASE e.Art
                       WHEN N'aufgabe.beschreibung' THEN NULL
                       WHEN N'aufgabe.commits'      THEN NULL
                       ELSE e.AlterWert
                   END AS AlterWert
              FROM dbo.AufgabeEreignis e
             WHERE e.AufgabeId = @AufgabeId
             UNION ALL
            SELECT w.Nr, w.Zeitpunkt, w.GeschriebenAm, w.Nachgetragen, w.BenutzerId, w.PersonId, 1,
                   CASE WHEN w.VonSpalteId IS NULL THEN N'aufgabe.zugang' ELSE N'aufgabe.bewegt' END, w.BoardId,
                   w.VonSpalteId, w.NachSpalteId, CAST(NULL AS NVARCHAR(MAX)), CAST(NULL AS NVARCHAR(MAX))
              FROM dbo.Spaltenwechsel w
             WHERE w.AufgabeId = @AufgabeId
        ),
        SichtbareBoards AS
        (
            SELECT b.Id
              FROM dbo.Board b
             WHERE b.Id IN (SELECT z.BoardId FROM Zeilen z WHERE z.BoardId IS NOT NULL)
               AND {{Boardzustand.Aktiv("b")}}
               AND {{Sichtbarkeitsfilter.BoardBIstSichtbar}}
        ),
        Beurteilt AS
        (
            SELECT z.*,
                   CASE WHEN z.BoardId IS NOT NULL AND EXISTS (SELECT 1 FROM SichtbareBoards s WHERE s.Id = z.BoardId) THEN 1 ELSE 0 END AS BoardIstSichtbar,
                   CASE
                       WHEN z.Herkunft = 1
                        AND z.VonSpalteId IS NULL
                        AND z.Nr = MIN(CASE WHEN z.Herkunft = 1 THEN z.Nr END) OVER (PARTITION BY z.BoardId)
                        AND 1 = MAX(CASE WHEN z.Herkunft = 0 AND z.Art = N'aufgabe.angelegt' THEN 1 ELSE 0 END) OVER (PARTITION BY z.BoardId)
                       THEN 1
                       ELSE 0
                   END AS IstAnlegezugang
              FROM Zeilen z
        ),
        Eingeordnet AS
        (
            SELECT b.*,
                   CASE
                       WHEN b.BoardId IS NULL OR b.BoardIstSichtbar = 1 THEN {{Voll}}
                       WHEN b.Herkunft = 1 THEN {{Anonym}}
                       WHEN b.Art = N'aufgabe.angelegt' THEN {{OhneOrt}}
                       ELSE {{Verborgen}}
                   END AS Sicht
              FROM Beurteilt b
             WHERE b.IstAnlegezugang = 0
        )
        """;

    private static readonly string Zaehlung = $$"""
        {{Rumpf}}
        SELECT COUNT_BIG(*)
          FROM Eingeordnet
         WHERE Sicht <> {{Verborgen}};
        """;

    private static readonly string Seite = $$"""
        {{Rumpf}}
        SELECT TOP (@LimitMitFortsetzung)
               Nr, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, Herkunft, Art, BoardId, BoardIstSichtbar, VonSpalteId, NachSpalteId, AlterWert, NeuerWert, Sicht
          FROM Eingeordnet
         WHERE Sicht <> {{Verborgen}}
           AND (@HatSchranke = 0 OR Zeitpunkt < @NachZeitpunkt OR (Zeitpunkt = @NachZeitpunkt AND Nr < @NachNr))
         ORDER BY Zeitpunkt DESC, Nr DESC;
        """;

    public async Task<Verlauflesung> LiesAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Guid aufgabe, Verlaufswahl wahl, CancellationToken ct)
    {
        var anzahl = (await sql.LiesAsync(Zaehlung, Parameter(benutzer, aufgabe, wahl), leser => leser.GetInt64(0), ct)).Single();
        var zeilen = await sql.LiesAsync(Seite, Parameter(benutzer, aufgabe, wahl), LiesZeile, ct);
        var gelieferte = zeilen.Take(wahl.Limit).ToList();
        Verlaufsschranke? weiter = null;
        var folgtNochEine = zeilen.Count > wahl.Limit;
        if (folgtNochEine)
        {
            weiter = new Verlaufsschranke(gelieferte[^1].Zeitpunkt.UtcTicks, gelieferte[^1].Nr);
        }

        return new Verlauflesung(gelieferte, anzahl, weiter);
    }

    private static Abfrageparameter[] Parameter(AngemeldeterBenutzer benutzer, Guid aufgabe, Verlaufswahl wahl) =>
    [
        .. Sichtbarkeitsfilter.Parameter(benutzer),
        new("@AufgabeId", aufgabe),
        new("@LimitMitFortsetzung", wahl.Limit + 1),
        new("@HatSchranke", wahl.Nach is null ? 0 : 1),
        new("@NachZeitpunkt", new DateTimeOffset(wahl.Nach?.Ticks ?? 0, TimeSpan.Zero)),
        new("@NachNr", wahl.Nach?.Nr ?? 0L)
    ];

    private static Verlaufszeile LiesZeile(SqlDataReader leser) => new(
        leser.GetInt64(0), leser.GetDateTimeOffset(1), leser.GetDateTimeOffset(2), leser.GetBoolean(3), leser.GetInt32(4), leser.IsDBNull(5) ? null : leser.GetInt32(5),
        (Verlaufsherkunft)leser.GetInt32(6), leser.GetString(7), leser.IsDBNull(8) ? null : leser.GetInt32(8), leser.GetInt32(9) == 1,
        leser.IsDBNull(10) ? null : leser.GetInt32(10), leser.IsDBNull(11) ? null : leser.GetInt32(11),
        leser.IsDBNull(12) ? null : leser.GetString(12), leser.IsDBNull(13) ? null : leser.GetString(13), (Verlaufssichtart)leser.GetInt32(14));
}
