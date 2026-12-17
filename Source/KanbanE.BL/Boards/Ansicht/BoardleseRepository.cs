using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Spalteneinstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Nummernkreise;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards.Ansicht;

// „Jetzt“ für die Frist der Reservierungen an den Karten kommt aus dem TimeProvider (ADR-0119); ohne Angabe die Systemuhr.
internal sealed class BoardleseRepository(string verbindung, TimeProvider? uhr = null)
{
    private const string Kartenspalten = """
        k.AufgabeId, k.Position, k.Titel, k.Kennung, k.Nummer, k.Zustaendige, k.Signale, k.Klasse, k.Labels, k.Faellig, k.Herkunft,
        k.KreisArt, f.Prozent, f.Kurzstatus, f.GesetztAm, rp.Kuerzel, rp.Name, r.Instanz, r.Beginn
        """;

    // Das Schloss kommt aus demselben Lesen wie die Karte (ADR-0119): ein Join je Spalte, nie ein Aufruf je Karte, ohne Sperrhinweis; die Frist steht nur in Reservierungssicht.Lebend (@Jetzt aus dem TimeProvider).
    private static readonly string Fortschrittszuordnung = $"""
        LEFT JOIN dbo.AufgabeFortschritt f WITH (FORCESEEK) ON f.AufgabeId = k.AufgabeId
          LEFT JOIN dbo.AufgabeReservierung r WITH (FORCESEEK) ON r.AufgabeId = k.AufgabeId AND {Reservierungssicht.Lebend}
          LEFT JOIN dbo.Person rp ON rp.Id = r.PersonId
        """;

    // Kreis, Zahl und Art der Nummer stehen nur unter Kreissichtbarkeit (R00158): alle drei werden gemeinsam NULL, denn LiesPlatz prüft nur die Zahl und liest dann den Kreis.
    private static readonly string Kartenprojektion = $$"""
                   SELECT TOP (@KartenMitFortsetzung) p.AufgabeId, p.Position, a.Titel, {{Kreissichtbarkeit.Spalte("n", "n.Kennung")}} AS Kennung, {{Kreissichtbarkeit.Spalte("n", "a.Nummer")}} AS Nummer,
        {{Kartenfelder.Teilabfragen("p.AufgabeId")}}
                          {{Kreissichtbarkeit.Spalte("n", "n.Art")}} AS KreisArt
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
               z.Anzahl, s.WipGrenze, s.Notiz, s.Farbe, s.Eigentuemer, s.Datumstrenner, {{Kartenspalten}}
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

    public async Task<(Spaltensichten Spalten, long GelieferteZeilen, long Abfragen)> LiesSpaltenAsync(AngemeldeterBenutzer benutzer, int boardId, Boardleseform form,
        CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            .. Sichtbarkeitsfilter.Parameter(benutzer), new("@BoardId", boardId), new("@KartenMitFortsetzung", KartenMitFortsetzung(form.KartenProSpalte)), new("@Jetzt", (uhr ?? TimeProvider.System).GetUtcNow())
        ];
        return await _sql.MitVerbindungAsync(verbindung, async sqlVerbindung =>
        {
            sqlVerbindung.ZaehleGelieferteZeilen();
            var zeilen = await sqlVerbindung.LiesAsync(LiesSpaltenMitErsterSeite, parameter, LiesSpaltenzeile, ct);
            var spalten = Spaltenbildung.Bilde(zeilen, form.KartenProSpalte);
            var hinweise = await Kartenwartet.LiesAsync(sqlVerbindung, benutzer, Kartenwartemarken.Karten(spalten), ct);
            return (Kartenwartemarken.Setze(spalten, hinweise), sqlVerbindung.GelieferteZeilen(), sqlVerbindung.GelieferteAbfragen());
        }, ct);
    }

    public async Task<(Kartenseite? Seite, long GelieferteZeilen, long Abfragen)> LiesSeiteAsync(AngemeldeterBenutzer benutzer, int boardId, int spalteId,
        Kartenseitenform form, CancellationToken ct)
    {
        List<Abfrageparameter> parameter =
        [
            .. Sichtbarkeitsfilter.Parameter(benutzer), new("@BoardId", boardId), new("@SpalteId", spalteId), new("@KartenMitFortsetzung", KartenMitFortsetzung(form.Limit)), new("@Jetzt", (uhr ?? TimeProvider.System).GetUtcNow())
        ];
        var sql = LiesErsteSeite;
        if (form.Nach is not null)
        {
            sql = LiesSeiteNachCursor;
            parameter.Add(new("@Nach", form.Nach.Position));
        }

        return await _sql.MitVerbindungAsync(verbindung, async sqlVerbindung =>
        {
            sqlVerbindung.ZaehleGelieferteZeilen();
            var zeilen = await sqlVerbindung.LiesAsync(sql, parameter, LiesSeitenzeile, ct);
            var seite = Spaltenbildung.BildeSeite(spalteId, zeilen, form.Limit);
            if (seite is not null)
            {
                var hinweise = await Kartenwartet.LiesAsync(sqlVerbindung, benutzer, Kartenwartemarken.Karten(seite), ct);
                seite = Kartenwartemarken.Setze(seite, hinweise);
            }

            return (seite, sqlVerbindung.GelieferteZeilen(), sqlVerbindung.GelieferteAbfragen());
        }, ct);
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

    private static Spaltenzeile LiesSpaltenzeile(SqlDataReader leser) =>
        new(leser.GetInt32(0), leser.GetString(1), leser.GetBoolean(2), leser.GetInt32(3), LiesEinstellung(leser, 4), LiesPlatz(leser, 9, mitReservierung: true));

    private static Spalteneinstellung LiesEinstellung(SqlDataReader leser, int erstesFeld) => new(
        leser.IsDBNull(erstesFeld) ? null : leser.GetInt32(erstesFeld), leser.IsDBNull(erstesFeld + 1) ? null : leser.GetString(erstesFeld + 1),
        leser.IsDBNull(erstesFeld + 2) ? null : leser.GetString(erstesFeld + 2), leser.IsDBNull(erstesFeld + 3) ? null : leser.GetString(erstesFeld + 3),
        leser.GetBoolean(erstesFeld + 4));

    private static Seitenzeile LiesSeitenzeile(SqlDataReader leser) => new(leser.GetInt32(0), LiesPlatz(leser, 1, mitReservierung: true));

    // Die Spalten hinter dem Fortschritt (Kürzel, Name, Instanz, Beginn der Reservierung) liefern nur die Abfragen des Boards; die Liste der Aufgaben bringt sie nicht.
    internal static Platzzeile? LiesPlatz(SqlDataReader leser, int erstesFeld, bool mitReservierung = false)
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
        Reservierungsbild? reservierung = null;
        if (mitReservierung)
        {
            reservierung = LiesReservierung(leser, erstesFeld + 15);
        }

        return new Platzzeile(leser.GetGuid(erstesFeld), leser.GetInt64(erstesFeld + 1), leser.GetString(erstesFeld + 2), nummer, zustaendige,
            signale, klasse, labels, faellig, herkunft, fortschritt, reservierung);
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

    private static Reservierungsbild? LiesReservierung(SqlDataReader leser, int start)
    {
        var istNichtReserviert = leser.IsDBNull(start);
        if (istNichtReserviert)
        {
            return null;
        }

        var beginn = leser.GetFieldValue<DateTimeOffset>(start + 3);
        return new Reservierungsbild(new Reservierungsperson(leser.GetString(start), leser.GetString(start + 1)), leser.GetString(start + 2), beginn, Reservierungsfrist.LaeuftAb(beginn));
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
