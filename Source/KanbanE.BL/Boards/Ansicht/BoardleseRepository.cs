using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Nummernkreise;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards.Ansicht;

internal sealed class BoardleseRepository(string verbindung)
{
    private const string Kartenspalten = """
        k.AufgabeId, k.Position, k.Titel, k.Kennung, k.Nummer, k.Zustaendige, k.Signale, k.Klasse, k.Labels, k.Faellig, k.Herkunft,
        k.KreisArt, f.Prozent, f.Kurzstatus, f.GesetztAm
        """;

    private const string Fortschrittszuordnung = "LEFT JOIN dbo.AufgabeFortschritt f WITH (FORCESEEK) ON f.AufgabeId = k.AufgabeId";

    private const string Kartenprojektion = """
                   SELECT TOP (@KartenMitFortsetzung) p.AufgabeId, p.Position, a.Titel, n.Kennung, a.Nummer,
                          (
                              SELECT STRING_AGG(zp.Kuerzel, ',') WITHIN GROUP (ORDER BY zp.Kuerzel)
                                FROM dbo.AufgabeZustaendige z
                                JOIN dbo.Person             zp ON zp.Id = z.PersonId
                               WHERE z.AufgabeId = p.AufgabeId
                          ) AS Zustaendige,
                          (
                              SELECT STRING_AGG(sg.Schluessel, ',')
                                     WITHIN GROUP (ORDER BY CASE
                                                                WHEN se.SignalId IS NULL
                                                                THEN 1
                                                                ELSE 0
                                                            END,
                                                            se.Position, sg.Schluessel)
                                FROM dbo.AufgabeSignal          asg
                                JOIN dbo.Signal                 sg ON sg.Id = asg.SignalId
                                LEFT JOIN dbo.Signaleinrichtung se ON se.SignalId = sg.Id
                               WHERE asg.AufgabeId = p.AufgabeId
                          ) AS Signale,
                          kl.Schluessel AS Klasse,
                          (
                              SELECT l.Label AS label
                                FROM dbo.AufgabeLabel l
                               WHERE l.AufgabeId = p.AufgabeId
                               ORDER BY l.Position
                                 FOR JSON PATH
                          ) AS Labels,
                          a.Faellig,
                          (
                              SELECT an.Kuerzel AS anwendung, h.Verweis AS verweis
                                FROM dbo.AufgabeHerkunft h
                                JOIN dbo.Anwendung       an ON an.Id = h.AnwendungId
                               WHERE h.AufgabeId = p.AufgabeId
                               ORDER BY an.Kuerzel, h.Verweis
                                 FOR JSON PATH
                          ) AS Herkunft,
                          n.Art AS KreisArt
                     FROM dbo.Platz           p
                     JOIN dbo.Aufgabe         a ON a.Id = p.AufgabeId
                     LEFT JOIN dbo.Nummernkreis n ON n.Id = a.NummernkreisId
                     LEFT JOIN dbo.Klasse      kl ON kl.Id = a.KlasseId
        """;

    private static readonly string LiesSpaltenMitErsterSeite = $$"""
        SELECT s.Id, s.Name,
               CASE
                   WHEN s.Position = MAX(s.Position) OVER ()
                   THEN CAST(1 AS BIT)
                   ELSE CAST(0 AS BIT)
               END AS IstAbschluss,
               z.Anzahl, {{Kartenspalten}}
          FROM dbo.Spalte s
          JOIN dbo.Board b ON b.Id = s.BoardId
         CROSS APPLY
               (
                   SELECT COUNT(*) AS Anzahl
                     FROM dbo.Platz p
                    WHERE p.BoardId = s.BoardId
                      AND p.SpalteId = s.Id
               ) z
         OUTER APPLY
               (
        {{Kartenprojektion}}
                    WHERE p.BoardId = s.BoardId
                      AND p.SpalteId = s.Id
                    ORDER BY p.Position
               ) k
          {{Fortschrittszuordnung}}
         WHERE s.BoardId = @BoardId
           AND {{Boardzustand.Aktiv("b")}}
           AND s.EntferntAm IS NULL
         ORDER BY s.Position, k.Position;
        """;

    private static readonly string LiesErsteSeite = $$"""
        SELECT z.Anzahl, {{Kartenspalten}}
          FROM dbo.Spalte s
          JOIN dbo.Board b ON b.Id = s.BoardId
         CROSS APPLY
               (
                   SELECT COUNT(*) AS Anzahl
                     FROM dbo.Platz p
                    WHERE p.BoardId = s.BoardId
                      AND p.SpalteId = s.Id
               ) z
         OUTER APPLY
               (
        {{Kartenprojektion}}
                    WHERE p.BoardId = s.BoardId
                      AND p.SpalteId = s.Id
                    ORDER BY p.Position
               ) k
          {{Fortschrittszuordnung}}
         WHERE s.Id = @SpalteId
           AND s.BoardId = @BoardId
           AND {{Boardzustand.Aktiv("b")}}
           AND s.EntferntAm IS NULL
         ORDER BY k.Position;
        """;

    private static readonly string LiesSeiteNachCursor = $$"""
        SELECT z.Anzahl, {{Kartenspalten}}
          FROM dbo.Spalte s
          JOIN dbo.Board b ON b.Id = s.BoardId
         CROSS APPLY
               (
                   SELECT COUNT(*) AS Anzahl
                     FROM dbo.Platz p
                    WHERE p.BoardId = s.BoardId
                      AND p.SpalteId = s.Id
               ) z
         OUTER APPLY
               (
        {{Kartenprojektion}}
                    WHERE p.BoardId = s.BoardId
                      AND p.SpalteId = s.Id
                      AND p.Position > @Nach
                    ORDER BY p.Position
               ) k
          {{Fortschrittszuordnung}}
         WHERE s.Id = @SpalteId
           AND s.BoardId = @BoardId
           AND {{Boardzustand.Aktiv("b")}}
           AND s.EntferntAm IS NULL
         ORDER BY k.Position;
        """;

    private readonly SqlZugriff _sql = new();

    public async Task<(Spaltensichten Spalten, long GelieferteZeilen, long Abfragen)> LiesSpaltenAsync(int boardId, Boardleseform form, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@KartenMitFortsetzung", KartenMitFortsetzung(form.KartenProSpalte))];
        var (zeilen, geliefert, abfragen) = await LiesGezaehltAsync(LiesSpaltenMitErsterSeite, parameter, LiesSpaltenzeile, ct);
        var spalten = Spaltenbildung.Bilde(zeilen, form.KartenProSpalte);
        return (spalten, geliefert, abfragen);
    }

    public async Task<(Kartenseite? Seite, long GelieferteZeilen, long Abfragen)> LiesSeiteAsync(int boardId, int spalteId, Kartenseitenform form,
        CancellationToken ct)
    {
        List<Abfrageparameter> parameter =
        [
            new("@BoardId", boardId), new("@SpalteId", spalteId), new("@KartenMitFortsetzung", KartenMitFortsetzung(form.Limit))
        ];
        var sql = LiesErsteSeite;
        if (form.Nach is not null)
        {
            sql = LiesSeiteNachCursor;
            parameter.Add(new("@Nach", form.Nach.Position));
        }

        var (zeilen, geliefert, abfragen) = await LiesGezaehltAsync(sql, parameter, LiesSeitenzeile, ct);
        var seite = Spaltenbildung.BildeSeite(spalteId, zeilen, form.Limit);
        return (seite, geliefert, abfragen);
    }

    private static int KartenMitFortsetzung(int karten)
    {
        var sollNurDenKopfLiefern = karten == 0;
        if (sollNurDenKopfLiefern)
        {
            return 0;
        }

        return karten + 1;
    }

    private async Task<(List<T> Zeilen, long GelieferteZeilen, long Abfragen)> LiesGezaehltAsync<T>(string sql, IReadOnlyCollection<Abfrageparameter> parameter,
        Func<SqlDataReader, T> liesZeile, CancellationToken ct)
    {
        return await _sql.MitVerbindungAsync(verbindung, async sqlVerbindung =>
        {
            sqlVerbindung.ZaehleGelieferteZeilen();
            var zeilen = await sqlVerbindung.LiesAsync(sql, parameter, liesZeile, ct);
            return (zeilen, sqlVerbindung.GelieferteZeilen(), sqlVerbindung.GelieferteAbfragen());
        }, ct);
    }

    private static Spaltenzeile LiesSpaltenzeile(SqlDataReader leser) =>
        new(leser.GetInt32(0), leser.GetString(1), leser.GetBoolean(2), leser.GetInt32(3), LiesPlatz(leser, 4));

    private static Seitenzeile LiesSeitenzeile(SqlDataReader leser) => new(leser.GetInt32(0), LiesPlatz(leser, 1));

    private static Platzzeile? LiesPlatz(SqlDataReader leser, int erstesFeld)
    {
        var hatKeineKarte = leser.IsDBNull(erstesFeld);
        if (hatKeineKarte)
        {
            return null;
        }

        Aufgabennummer? nummer = null;
        var hatNummer = !leser.IsDBNull(erstesFeld + 4);
        if (hatNummer)
        {
            var art = Nummernkreisarten.Aus(leser.GetString(erstesFeld + 11));
            nummer = new Aufgabennummer(art, leser.GetString(erstesFeld + 3), leser.GetInt64(erstesFeld + 4));
        }

        var zustaendige = TextOderNichts(leser, erstesFeld + 5);
        var signale = TextOderNichts(leser, erstesFeld + 6);
        var klasse = TextOderNichts(leser, erstesFeld + 7);
        var labels = Kartenmetadatenjson.Labels(leser, erstesFeld + 8);
        DateOnly? faellig = null;
        var hatFaelligkeit = !leser.IsDBNull(erstesFeld + 9);
        if (hatFaelligkeit)
        {
            faellig = leser.GetFieldValue<DateOnly>(erstesFeld + 9);
        }

        var herkunft = Kartenmetadatenjson.Herkunft(leser, erstesFeld + 10);
        var fortschritt = LiesFortschritt(leser, erstesFeld + 12);
        return new Platzzeile(leser.GetGuid(erstesFeld), leser.GetInt64(erstesFeld + 1), leser.GetString(erstesFeld + 2), nummer, zustaendige,
            signale, klasse, labels, faellig, herkunft, fortschritt);
    }

    private static Kartenfortschritt? LiesFortschritt(SqlDataReader leser, int start)
    {
        var fehlt = leser.IsDBNull(start + 2);
        if (fehlt)
        {
            return null;
        }

        int? prozent = null;
        if (!leser.IsDBNull(start))
        {
            prozent = leser.GetByte(start);
        }

        return new Kartenfortschritt(prozent, TextOderNichts(leser, start + 1), leser.GetDateTimeOffset(start + 2));
    }

    private static string? TextOderNichts(SqlDataReader leser, int feld)
    {
        if (leser.IsDBNull(feld))
        {
            return null;
        }

        return leser.GetString(feld);
    }
}
