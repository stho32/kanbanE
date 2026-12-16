using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Klassenvorgabe.Boardklassen;

namespace KanbanE.BL.Aufgaben.Liste;

// Die Abfragen der Liste (ADR-0097, ADR-0123): höchstens drei, mit der Zahl auf Wunsch vier; ihre Zahl hängt weder von limit noch von der Zahl der Verborgenen ab —
// 1. Auflösung der Filterwerte (nur wenn einer gesetzt ist), 2. die Seite (limit + 1 Zeilen, neueste zuerst, nur Sichtbares, zwei Zweige: Plätze auf sichtbaren Boards und eigene Aufgaben
// ohne Board, je mit TOP (limit + 1) und OPTION (RECOMPILE)), 3. die Boards der gelieferten Aufgaben, 4. nur mit `gesamt=ja`: die Zahl, aus den Rechten gezählt.
// Jeder Wert des Aufrufers ist ein Parameter; der Text der Abfragen hängt nur davon ab, WELCHE Filter gesetzt sind, nie von ihrem Wert.
internal sealed class AufgabenlisteRepository
{
    private readonly PlatzRepository _plaetze = new();

    private static readonly string LiesAufloesung = $$"""
        SELECT board.Id,
               CAST(
                   CASE
                       WHEN @Spalte IS NOT NULL
                        AND EXISTS
                            (
                                SELECT 1
                                  FROM dbo.Spalte s
                                  JOIN dbo.Board  sb ON sb.Id = s.BoardId
                                 WHERE s.Id = @Spalte
                                   AND s.BoardId = board.Id
                                   AND s.EntferntAm IS NULL
                                   AND {{Boardzustand.Aktiv("sb")}}
                            )
                       THEN 1
                       ELSE 0
                   END AS BIT),
               CAST(
                   CASE
                       WHEN @Klasse IS NOT NULL
                        AND {{WirksameKlassen.Bekannt("@Klasse")}}
                       THEN 1
                       ELSE 0
                   END AS BIT),
               CAST(
                   CASE
                       WHEN @Signal IS NOT NULL
                        AND EXISTS (SELECT 1 FROM dbo.Signal sg WHERE sg.Schluessel = @Signal)
                       THEN 1
                       ELSE 0
                   END AS BIT),
               CAST(
                   CASE
                       WHEN @Zustaendige IS NOT NULL
                        AND EXISTS (SELECT 1 FROM dbo.Person pe WHERE pe.Kuerzel COLLATE Latin1_General_100_BIN2 = @Zustaendige COLLATE Latin1_General_100_BIN2 AND DATALENGTH(pe.Kuerzel) = DATALENGTH(@Zustaendige))
                       THEN 1
                       ELSE 0
                   END AS BIT)
          FROM (VALUES (1)) eins (Zeile)
          LEFT JOIN
               (
                   SELECT b.Id
                     FROM dbo.Board b
                    WHERE b.Slug = @Board
                      AND {{Boardzustand.Aktiv("b")}}
                      AND {{Sichtbarkeitsfilter.BoardBIstSichtbar}}
               ) board ON 1 = 1;
        """;

    private const string Fortschrittszuordnung = "LEFT JOIN dbo.AufgabeFortschritt f WITH (FORCESEEK) ON f.AufgabeId = a.Id";

    // Die Filter der Positivliste als Bedingungen auf `a` — für jeden Zweig und für die Zahl dieselben, nie der Cursor.
    private static List<string> Filterbedingungen(Aufgabenabfrage abfrage)
    {
        var bedingungen = new List<string>();
        if (abfrage.Klasse == Aufgabenabfrage.OhneKlasse)
        {
            bedingungen.Add("a.KlasseId IS NULL");
        }
        else if (abfrage.Klasse is not null)
        {
            bedingungen.Add("EXISTS (SELECT 1 FROM dbo.Klasse kl WHERE kl.Id = a.KlasseId AND kl.Schluessel = @Klasse)");
        }

        if (abfrage.Signal == Aufgabenabfrage.IrgendeinSignal)
        {
            bedingungen.Add("EXISTS (SELECT 1 FROM dbo.AufgabeSignal fs WHERE fs.AufgabeId = a.Id)");
        }
        else if (abfrage.Signal is not null)
        {
            bedingungen.Add("EXISTS (SELECT 1 FROM dbo.AufgabeSignal fs JOIN dbo.Signal fsg ON fsg.Id = fs.SignalId WHERE fs.AufgabeId = a.Id AND fsg.Schluessel = @Signal)");
        }

        if (abfrage.Zustaendige is not null)
        {
            bedingungen.Add("EXISTS (SELECT 1 FROM dbo.AufgabeZustaendige fz JOIN dbo.Person fp ON fp.Id = fz.PersonId WHERE fz.AufgabeId = a.Id AND fp.Kuerzel COLLATE Latin1_General_100_BIN2 = @Zustaendige COLLATE Latin1_General_100_BIN2 AND DATALENGTH(fp.Kuerzel) = DATALENGTH(@Zustaendige))");
        }

        if (abfrage.Label is not null)
        {
            bedingungen.Add("EXISTS (SELECT 1 FROM dbo.AufgabeLabel fl WHERE fl.AufgabeId = a.Id AND fl.Faltschluessel = @Label)");
        }

        return bedingungen;
    }

    // Zweig 1: ein Platz auf einem aktiven Board, das der Aufrufer sieht; bei `board` (und `spalte`) genau dieses Board. Mit `ohneboard=ja` fehlt er.
    private static bool HatZweigMitPlaetzen(Aufgabenabfrage abfrage) => !abfrage.OhneBoard;

    // Zweig 2: die eigene Aufgabe ohne Board (Superadmin: jede). Eine Aufgabe ohne Board liegt auf keinem Board, also fehlt der Zweig bei `board` und `spalte`.
    private static bool HatZweigOhneBoard(Aufgabenabfrage abfrage) => abfrage.Board is null;

    private static List<string> BedingungenMitPlaetzen(Aufgabenabfrage abfrage, bool mitCursor)
    {
        var bedingungen = new List<string>();
        bedingungen.Add(Aufgabensichtbarkeit.AufSichtbarenBoard("a.Id"));
        if (mitCursor)
        {
            bedingungen.Add("a.Eingang < @Nach");
        }

        if (abfrage.Board is not null)
        {
            bedingungen.Add(Aufgabensichtbarkeit.AufBoard("a.Id", abfrage.Spalte is not null));
        }

        bedingungen.AddRange(Filterbedingungen(abfrage));
        return bedingungen;
    }

    private static List<string> BedingungenOhneBoard(Aufgabenabfrage abfrage, bool mitCursor)
    {
        var bedingungen = new List<string>();
        bedingungen.Add(Aufgabensichtbarkeit.OhneBoardSicht("a"));
        if (mitCursor)
        {
            bedingungen.Add("a.Eingang < @Nach");
        }

        bedingungen.AddRange(Filterbedingungen(abfrage));
        return bedingungen;
    }

    private static string ZweigMitPlaetzen(Aufgabenabfrage abfrage, bool mitCursor) => Zweig(BedingungenMitPlaetzen(abfrage, mitCursor));

    private static string ZweigOhneBoard(Aufgabenabfrage abfrage, bool mitCursor) => Zweig(BedingungenOhneBoard(abfrage, mitCursor));

    private static string Zweig(List<string> bedingungen) => $$"""
        (
            SELECT TOP (@LimitMitFortsetzung) a.Id, a.Eingang
              FROM dbo.Aufgabe a
             WHERE {{string.Join("\n               AND ", bedingungen)}}
             ORDER BY a.Eingang DESC
        )
        """;

    // Die Spalten stehen in der Reihenfolge, die BoardleseRepository.LiesPlatz liest; an der Stelle der Position steht der Eingang. Die Zweige liefern nur Id und Eingang, die Karte
    // wird einmal für die gelieferten Zeilen gelesen. Die Zweige sind disjunkt (Zweig 1 verlangt ein nicht gelöschtes Board, Zweig 2 verbietet es): kein Doppel, kein DISTINCT.
    internal static string SeitenabfrageFuer(Aufgabenabfrage abfrage)
    {
        var mitCursor = abfrage.Nach is not null;
        var zweige = new List<string>();
        if (HatZweigMitPlaetzen(abfrage))
        {
            zweige.Add(ZweigMitPlaetzen(abfrage, mitCursor));
        }

        if (HatZweigOhneBoard(abfrage))
        {
            zweige.Add(ZweigOhneBoard(abfrage, mitCursor));
        }

        return $$"""
            SELECT TOP (@LimitMitFortsetzung) a.Id, a.Eingang, a.Titel, {{Kreissichtbarkeit.Spalte("n", "n.Kennung")}} AS Kennung, {{Kreissichtbarkeit.Spalte("n", "a.Nummer")}} AS Nummer,
            {{Kartenfelder.Teilabfragen("a.Id")}}
                   {{Kreissichtbarkeit.Spalte("n", "n.Art")}} AS KreisArt,
                   f.Prozent, f.Kurzstatus, f.GesetztAm
              FROM
                   (
                       {{string.Join("\n                       UNION ALL\n                       ", zweige.Select(zweig => zweig.Trim()))}}
                   ) u
              JOIN dbo.Aufgabe a ON a.Id = u.Id
              LEFT JOIN dbo.Nummernkreis n ON n.Id = a.NummernkreisId
              LEFT JOIN dbo.Klasse      kl ON kl.Id = a.KlasseId
              {{Fortschrittszuordnung}}
             ORDER BY a.Eingang DESC
            OPTION (RECOMPILE);
            """;
    }

    // Die Zahl (ADR-0123 Entscheidung 4): wie viele Aufgaben der Aufrufer sieht und die zu den Filtern passen — ohne Cursor, ohne limit. Für Benutzer ohne Superadmin aus den Rechten
    // heraus gezählt (Rechte → aktives Board → Platz → je Aufgabe einmal, dazu die eigenen ohne Board), nie über die ganze Menge aller Aufgaben mit der Sichtbarkeitsfrage je Zeile;
    // für den Superadmin „alle mit einem Platz auf aktivem Board oder ohne Board“.
    internal static string ZahlabfrageFuer(Aufgabenabfrage abfrage, bool istSuperadmin)
    {
        if (istSuperadmin)
        {
            return ZahlDesSuperadmin(abfrage);
        }

        var mengen = new List<string>();
        if (HatZweigMitPlaetzen(abfrage))
        {
            mengen.Add(ZahlAusDenRechten(abfrage));
        }

        if (HatZweigOhneBoard(abfrage))
        {
            mengen.Add(ZahlOhneBoard(abfrage));
        }

        return $$"""
            SELECT COUNT(*)
              FROM
                   (
                       {{string.Join("\n                       UNION ALL\n                       ", mengen)}}
                   ) z
            OPTION (RECOMPILE);
            """;
    }

    private static string ZahlDesSuperadmin(Aufgabenabfrage abfrage)
    {
        var zweige = new List<string>();
        if (HatZweigMitPlaetzen(abfrage))
        {
            zweige.Add(string.Join("\n                   AND ", BedingungenMitPlaetzen(abfrage, false)));
        }

        if (HatZweigOhneBoard(abfrage))
        {
            zweige.Add(string.Join("\n                   AND ", BedingungenOhneBoard(abfrage, false)));
        }

        return $$"""
            SELECT COUNT(*)
              FROM dbo.Aufgabe a
             WHERE {{string.Join("\n                OR ", zweige.Select(zweig => $"({zweig})"))}}
            OPTION (RECOMPILE);
            """;
    }

    private static string ZahlAusDenRechten(Aufgabenabfrage abfrage)
    {
        var bedingungen = new List<string>();
        bedingungen.Add("r.BenutzerId = @BenutzerId");
        bedingungen.Add("r.Stufe >= @Eingeladen");
        if (abfrage.Board is not null)
        {
            bedingungen.Add("b.Id = @BoardId");
        }

        if (abfrage.Spalte is not null)
        {
            bedingungen.Add("p.SpalteId = @SpalteId");
        }

        bedingungen.AddRange(Filterbedingungen(abfrage));
        return $$"""
            SELECT a.Id
                         FROM dbo.BoardRecht r
                         JOIN dbo.Board      b ON b.Id = r.BoardId
                         JOIN dbo.Platz      p ON p.BoardId = b.Id
                         JOIN dbo.Aufgabe    a ON a.Id = p.AufgabeId
                        WHERE {{Boardzustand.Aktiv("b")}}
                          AND {{string.Join("\n                          AND ", bedingungen)}}
                        GROUP BY a.Id
            """;
    }

    private static string ZahlOhneBoard(Aufgabenabfrage abfrage)
    {
        var bedingungen = BedingungenOhneBoard(abfrage, false);
        return $$"""
            SELECT a.Id
                         FROM dbo.Aufgabe a
                        WHERE {{string.Join("\n                          AND ", bedingungen)}}
            """;
    }

    public async Task<Filteraufloesung> LoeseAufAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Aufgabenabfrage abfrage, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            .. Sichtbarkeitsfilter.Parameter(benutzer),
            new("@Board", (object?)abfrage.Board ?? DBNull.Value),
            new("@Spalte", (object?)abfrage.Spalte ?? DBNull.Value),
            new("@Klasse", KlasseZumNachschlagen(abfrage)),
            new("@Signal", SignalZumNachschlagen(abfrage)),
            new("@Zustaendige", (object?)abfrage.Zustaendige ?? DBNull.Value)
        ];
        var zeilen = await sql.LiesAsync(LiesAufloesung, parameter,
            leser => new Filteraufloesung(leser.IsDBNull(0) ? null : leser.GetInt32(0), leser.GetBoolean(1), leser.GetBoolean(2), leser.GetBoolean(3), leser.GetBoolean(4)), ct);
        return zeilen.Single();
    }

    // „none“ und „any“ sind keine Schlüssel: sie werden nicht nachgeschlagen.
    private static object KlasseZumNachschlagen(Aufgabenabfrage abfrage)
    {
        var istSonderwert = abfrage.Klasse is null or Aufgabenabfrage.OhneKlasse;
        if (istSonderwert)
        {
            return DBNull.Value;
        }

        return abfrage.Klasse!;
    }

    private static object SignalZumNachschlagen(Aufgabenabfrage abfrage)
    {
        var istSonderwert = abfrage.Signal is null or Aufgabenabfrage.IrgendeinSignal;
        if (istSonderwert)
        {
            return DBNull.Value;
        }

        return abfrage.Signal!;
    }

    public async Task<Aufgabenseite> LiesSeiteAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Aufgabenabfrage abfrage, int? boardId, CancellationToken ct)
    {
        var parameter = new List<Abfrageparameter>([.. Sichtbarkeitsfilter.Parameter(benutzer), new("@LimitMitFortsetzung", abfrage.Limit + 1)]);
        AddWennGesetzt(parameter, "@Nach", abfrage.Nach?.Eingang);
        parameter.AddRange(Filterparameter(abfrage, boardId));
        var zeilen = await sql.LiesAsync(SeitenabfrageFuer(abfrage), parameter, leser => BoardleseRepository.LiesPlatz(leser, 0)!, ct);
        var gelieferte = zeilen.Take(abfrage.Limit).ToList();
        var boards = await LiesBoardsAsync(sql, benutzer, gelieferte, ct);
        var elemente = gelieferte.Select(zeile => new Aufgabenlistenelement(Spaltenbildung.BildeKarte(zeile), boards.GetValueOrDefault(zeile.Aufgabe, []))).ToList();
        var gibtEsWeitere = zeilen.Count > abfrage.Limit;
        Aufgabencursor? weiter = null;
        if (gibtEsWeitere)
        {
            weiter = new Aufgabencursor(gelieferte[^1].Position);
        }

        return new Aufgabenseite(elemente, weiter);
    }

    // Die Zahl: eine Zeile, eine Abfrage; die Parameter sind die der Seite ohne Cursor und ohne limit.
    public async Task<int> ZaehleAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Aufgabenabfrage abfrage, int? boardId, CancellationToken ct)
    {
        var parameter = new List<Abfrageparameter>([.. Sichtbarkeitsfilter.Parameter(benutzer), .. Filterparameter(abfrage, boardId)]);
        var zahlen = await sql.LiesAsync(ZahlabfrageFuer(abfrage, benutzer.IstSuperadmin), parameter, leser => leser.GetInt32(0), ct);
        return zahlen.Single();
    }

    private static List<Abfrageparameter> Filterparameter(Aufgabenabfrage abfrage, int? boardId)
    {
        var parameter = new List<Abfrageparameter>();
        AddWennGesetzt(parameter, "@BoardId", boardId);
        AddWennGesetzt(parameter, "@SpalteId", abfrage.Spalte);
        AddWennGesetzt(parameter, "@Klasse", NurSchluessel(abfrage.Klasse, Aufgabenabfrage.OhneKlasse));
        AddWennGesetzt(parameter, "@Signal", NurSchluessel(abfrage.Signal, Aufgabenabfrage.IrgendeinSignal));
        AddWennGesetzt(parameter, "@Zustaendige", abfrage.Zustaendige);
        AddWennGesetzt(parameter, "@Label", abfrage.Label);
        return parameter;
    }

    private async Task<Dictionary<Guid, List<Aufgabenboard>>> LiesBoardsAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, List<Platzzeile> zeilen, CancellationToken ct)
    {
        var hatKeineAufgabe = zeilen.Count == 0;
        if (hatKeineAufgabe)
        {
            return [];
        }

        return await _plaetze.LiesSichtbareDerAufgabenAsync(sql, benutzer, zeilen.Select(zeile => zeile.Aufgabe).ToList(), ct);
    }

    private static string? NurSchluessel(string? wert, string sonderwert)
    {
        if (wert == sonderwert)
        {
            return null;
        }

        return wert;
    }

    private static void AddWennGesetzt(List<Abfrageparameter> parameter, string name, object? wert)
    {
        if (wert is not null)
        {
            parameter.Add(new(name, wert));
        }
    }
}
