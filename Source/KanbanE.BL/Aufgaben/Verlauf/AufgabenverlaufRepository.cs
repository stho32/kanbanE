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

    // Kopf: nur die leichten Spalten beider Tabellen (aus dem abdeckenden Index IX_*_Aufgabe_Verlauf), nie ein JSON-Wert. Sicht, Faltung und Zählung rechnen auf dem Kopf.
    private static readonly string Rumpf = $$"""
        WITH Zeilen AS
        (
            SELECT e.Nr, e.Zeitpunkt, e.GeschriebenAm, e.Nachgetragen, e.BenutzerId, e.PersonId, 0 AS Herkunft, e.Art, e.BoardId,
                   CAST(NULL AS INT) AS VonSpalteId, CAST(NULL AS INT) AS NachSpalteId
              FROM dbo.AufgabeEreignis e
             WHERE e.AufgabeId = @AufgabeId
             UNION ALL
            SELECT w.Nr, w.Zeitpunkt, w.GeschriebenAm, w.Nachgetragen, w.BenutzerId, w.PersonId, 1,
                   CASE WHEN w.VonSpalteId IS NULL THEN N'aufgabe.zugang' ELSE N'aufgabe.bewegt' END, w.BoardId,
                   w.VonSpalteId, w.NachSpalteId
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
        JeBoard AS
        (
            SELECT ISNULL(z.BoardId, 0) AS Boardschluessel,
                   MIN(CASE WHEN z.Herkunft = 1 THEN z.Nr END) AS ErsterZugang,
                   MAX(CASE WHEN z.Herkunft = 0 AND z.Art = N'aufgabe.angelegt' THEN 1 ELSE 0 END) AS HatAngelegt
              FROM Zeilen z
             GROUP BY ISNULL(z.BoardId, 0)
        ),
        Beurteilt AS
        (
            SELECT z.*,
                   CASE WHEN s.Id IS NOT NULL THEN 1 ELSE 0 END AS BoardIstSichtbar,
                   CASE
                       WHEN z.Herkunft = 1
                        AND z.VonSpalteId IS NULL
                        AND z.Nr = j.ErsterZugang
                        AND j.HatAngelegt = 1
                       THEN 1
                       ELSE 0
                   END AS IstAnlegezugang
              FROM Zeilen z
              LEFT JOIN SichtbareBoards s ON s.Id = z.BoardId
              JOIN JeBoard j ON j.Boardschluessel = ISNULL(z.BoardId, 0)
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

    // Seite zuerst (TOP über die Reihenfolge der Anzeige), erst danach die Werte der Seitenzeilen: nur diese lesen JSON, Länge, Zahl und den Idempotenzschlüssel.
    private static readonly string Seite = $$"""
        {{Rumpf}},
        Seitenkopf AS
        (
            SELECT TOP (@LimitMitFortsetzung)
                   Nr, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, Herkunft, Art, BoardId, BoardIstSichtbar, VonSpalteId, NachSpalteId, Sicht
              FROM Eingeordnet
             WHERE Sicht <> {{Verborgen}}
               AND (@HatSchranke = 0 OR Zeitpunkt < @NachZeitpunkt OR (Zeitpunkt = @NachZeitpunkt AND Nr < @NachNr))
             ORDER BY Zeitpunkt DESC, Nr DESC
        )
        SELECT k.Nr, k.Zeitpunkt, k.GeschriebenAm, k.Nachgetragen, k.BenutzerId, k.PersonId, k.Herkunft, k.Art, k.BoardId, k.BoardIstSichtbar, k.VonSpalteId, k.NachSpalteId,
               CASE
                   WHEN k.Herkunft = 1 OR k.Art IN (N'aufgabe.beschreibung', N'aufgabe.commits') THEN CAST(NULL AS NVARCHAR(MAX))
                   ELSE e.AlterWert
               END AS AlterWert,
               CASE
                   WHEN k.Herkunft = 1 THEN CAST(NULL AS NVARCHAR(MAX))
                   WHEN k.Art = N'aufgabe.beschreibung' THEN CAST(ISNULL(DATALENGTH(e.NeuerWert) / 2, 0) AS NVARCHAR(20))
                   WHEN k.Art = N'aufgabe.commits'      THEN CAST((SELECT COUNT(*) FROM OPENJSON(e.NeuerWert, '$.commits')) AS NVARCHAR(20))
                   WHEN k.Art = N'aufgabe.angelegt'     THEN JSON_MODIFY(e.NeuerWert, '$.key', NULL)
                   ELSE e.NeuerWert
               END AS NeuerWert,
               k.Sicht
          FROM Seitenkopf k
          LEFT JOIN dbo.AufgabeEreignis e ON k.Herkunft = 0 AND e.Nr = k.Nr
         ORDER BY k.Zeitpunkt DESC, k.Nr DESC;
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
