using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Klassenvorgabe;
using KanbanE.BL.Klassenvorgabe.Boardklassen;
using KanbanE.BL.Nummernkreise;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Aufgaben.Lesen;

// Liest Kopf und Zuständige einer Aufgabe auf der Verbindung des Aufrufers, damit er die Abfragen eines Lesens zählen kann.
// Ob der Benutzer die Aufgabe sehen darf, entscheidet der Aufrufer vorher.
internal sealed class AufgabenleseRepository
{
    // Die Rautenform slug#nr (R00158, Angriffsmatrix I0260 B3): wie die Kreisadresse eine Abfrage für Auflösung und Sichtbarkeit — ein unbekannter Kreis, ein verborgener Kreis,
    // eine Nummer ohne Aufgabe und eine unsichtbare Aufgabe kosten dasselbe und liefern dasselbe (nichts).
    private static readonly string LiesSichtbareKennungImEigenenKreis = $$"""
        SELECT a.Id
          FROM dbo.Aufgabe      a
          JOIN dbo.Nummernkreis n ON n.Id = a.NummernkreisId
         WHERE n.Art = '{{Nummernkreisarten.EigenWert}}'
           AND n.Kennung = CONVERT(VARCHAR(40), @Kreis)
           AND a.Nummer = @Nummer
           AND {{Kreissichtbarkeit.IstSichtbar("n")}}
           AND {{Aufgabensichtbarkeit.IstSichtbar("a")}};
        """;

    // Der Rückverweis (ADR-0056 Festlegung 7) hängt am Kopf: dieselbe Abfrage, keine weitere. Hier steht nur, was die Quelle ist; ob der Leser sie sehen darf,
    // entscheidet AufgabeLesen über die Plätze der Quelle (Platz und Aufgabe werden nur im Topic Boards gejoint, ArchitekturTests R4). Kreis, Zahl und Art der Nummer — der Aufgabe wie
    // ihrer Quelle — liefert die Abfrage nur unter Kreissichtbarkeit (R00158, ADR-0112), sonst alle drei NULL; so geht jeder Weg, der den Kopf liest, durch dieselbe Regel.
    private static readonly string LiesKopf = $"""
        SELECT a.Titel, {Kreissichtbarkeit.Spalte("n", "n.Kennung")}, {Kreissichtbarkeit.Spalte("n", "a.Nummer")}, ISNULL(b.Text, N''), a.Version, g.QuelleAufgabeId,
               quelle.Titel, quelle.Kreis, quelle.Nummer, {Kreissichtbarkeit.Spalte("n", "n.Art")}, quelle.Art,
               f.Prozent, f.Kurzstatus, f.GesetztAm, p.Kuerzel, p.Name,
               CASE
                   WHEN eigentuemer.Id = p.Id
                   THEN NULL
                   ELSE eigentuemer.Kuerzel
               END,
               CASE
                   WHEN eigentuemer.Id = p.Id
                   THEN NULL
                   ELSE eigentuemer.Name
               END,
               r.Beginn, r.Instanz, rp.Kuerzel, rp.Name
          FROM dbo.Aufgabe                  a
          LEFT JOIN dbo.Nummernkreis        n ON n.Id = a.NummernkreisId
          LEFT JOIN dbo.AufgabeBeschreibung b ON b.AufgabeId = a.Id
          LEFT JOIN dbo.AufgabeAusgliederung g ON g.AufgabeId = a.Id
          LEFT JOIN dbo.AufgabeFortschritt  f ON f.AufgabeId = a.Id
          LEFT JOIN dbo.Person             p ON p.Id = f.GesetztVonPersonId
          LEFT JOIN dbo.Benutzer           u ON u.Id = f.GesetztVonBenutzerId
          LEFT JOIN dbo.Person             eigentuemer ON eigentuemer.Id = u.PersonId
          LEFT JOIN dbo.AufgabeReservierung r ON r.AufgabeId = a.Id
                                             AND {Reservierungssicht.Lebend}
          LEFT JOIN dbo.Person             rp ON rp.Id = r.PersonId
         OUTER APPLY
               (
                   SELECT q.Titel, {Kreissichtbarkeit.Spalte("qn", "qn.Kennung")} AS Kreis, {Kreissichtbarkeit.Spalte("qn", "q.Nummer")} AS Nummer,
                          {Kreissichtbarkeit.Spalte("qn", "qn.Art")} AS Art
                     FROM dbo.Aufgabe           q
                     LEFT JOIN dbo.Nummernkreis qn ON qn.Id = q.NummernkreisId
                    WHERE q.Id = g.QuelleAufgabeId
               ) quelle
         WHERE a.Id = @AufgabeId;
        """;

    private const string LiesZustaendigeMitNamen = """
        SELECT p.Kuerzel, p.Name,
               CASE
                   WHEN p.StillgelegtAm IS NULL
                   THEN 0
                   ELSE 1
               END
          FROM dbo.AufgabeZustaendige z
          JOIN dbo.Person             p ON p.Id = z.PersonId
         WHERE z.AufgabeId = @AufgabeId
         ORDER BY p.Kuerzel;
        """;

    // Eine Abfrage für Klasse, Fälligkeit, Labels und wählbare Klassen, gleich teuer bei 1, 10 und 30 Labels und Boards (R00045).
    // Wählbar sind die wirksamen Klassen der Boards, die der Leser an der Aufgabe sieht (ADR-0082 Entscheidung 3, Angriffsmatrix I0101 KL4, I0077 E2–E4): der eine Baustein
    // des Topics Klassenvorgabe, hier eingesetzt, nie ein eigener Join auf die Vorgabe. Reihenfolge: Boards in der Reihenfolge der Leseantwort, je Board in seiner Reihenfolge.
    private const string LiesFelder = $"""
        WITH {WirksameKlassen.Baustein}
        SELECT k.Schluessel, a.Faellig,
               (
                   SELECT l.Label AS label
                     FROM dbo.AufgabeLabel l
                    WHERE l.AufgabeId = a.Id
                    ORDER BY l.Position
                      FOR JSON PATH
               ),
               (
                   SELECT w.Schluessel AS schluessel, w.Bezeichnung AS bezeichnung, w.Farbe AS farbe
                     FROM Wirksam w
                    WHERE w.Schluessel IS NOT NULL
                    ORDER BY w.Ordnung, w.Position
                      FOR JSON PATH
               )
          FROM dbo.Aufgabe     a
          LEFT JOIN dbo.Klasse k ON k.Id = a.KlasseId
         WHERE a.Id = @AufgabeId;
        """;

    // Kürzel und Verweis sind BIN2: die Reihenfolge ist binär, gleich für jede Sicht (Angriffsmatrix I0108 E9).
    private const string LiesHerkunftMitKuerzel = """
        SELECT an.Kuerzel, h.Verweis
          FROM dbo.AufgabeHerkunft h
          JOIN dbo.Anwendung       an ON an.Id = h.AnwendungId
         WHERE h.AufgabeId = @AufgabeId
         ORDER BY an.Kuerzel, h.Verweis;
        """;

    // Nr ist die Reihenfolge der Aufnahme; das Kürzel ist das heutige der Anwendung (Verweis per Id, ADR-0092 Festlegung 9). Eine Abfrage, gleich teuer bei 0, 1 und 500.
    private const string LiesCommitsMitKuerzel = """
        SELECT an.Kuerzel, c.Hash
          FROM dbo.AufgabeCommit c
          JOIN dbo.Anwendung     an ON an.Id = c.AnwendungId
         WHERE c.AufgabeId = @AufgabeId
         ORDER BY c.Nr;
        """;

    // Eine Abfrage für alle Teilaufgaben in ihrer Reihenfolge, gleich teuer bei 0, 1 und 100 (R00051); die Obergrenze steht im Schreibweg.
    private const string LiesTeilaufgabenInReihenfolge = """
        SELECT t.Id, t.Text, t.Erledigt, t.Version
          FROM dbo.AufgabeTeilaufgabe t
         WHERE t.AufgabeId = @AufgabeId
         ORDER BY t.Position;
        """;

    // Eingerichtete in Anlegereihenfolge, entfernte (ohne Einrichtung) danach binär nach Schlüssel; „Fällig“ ist kein getragenes Signal.
    private const string LiesSignaleMitEinrichtung = """
        SELECT s.Schluessel, e.Bezeichnung, e.Farbe
          FROM dbo.AufgabeSignal          a
          JOIN dbo.Signal                 s ON s.Id = a.SignalId
          LEFT JOIN dbo.Signaleinrichtung e ON e.SignalId = s.Id
         WHERE a.AufgabeId = @AufgabeId
         ORDER BY CASE
                      WHEN e.SignalId IS NULL
                      THEN 1
                      ELSE 0
                  END,
                  e.Position, s.Schluessel;
        """;

    // Auflösung und Sichtbarkeit in EINER Abfrage: ein unbekannter Kreis, eine Nummer ohne Aufgabe und eine unsichtbare Aufgabe kosten dasselbe und liefern dasselbe (nichts).
    // Der Vergleich ist ordinal (Binärkollation): kein Zugang über die Schreibweise des Kreises.
    private static readonly string LiesSichtbareKennungImKreis = $$"""
        SELECT a.Id
          FROM dbo.Aufgabe      a
          JOIN dbo.Nummernkreis n ON n.Id = a.NummernkreisId
         WHERE n.Art = @Art
           AND n.Kennung COLLATE Latin1_General_100_BIN2 = CONVERT(VARCHAR(40), @Kreis) COLLATE Latin1_General_100_BIN2
           AND a.Nummer = @Nummer
           AND {{Kreissichtbarkeit.IstSichtbar("n")}}
           AND {{Aufgabensichtbarkeit.IstSichtbar("a")}};
        """;

    internal async Task<Aufgabenkennung?> LiesSichtbareKennungAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Nummernadresse adresse, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            .. Sichtbarkeitsfilter.Parameter(benutzer),
            new("@Art", Nummernkreisarten.Wortlaut(adresse.Art)),
            new("@Kreis", adresse.Kreis),
            new("@Nummer", adresse.Nummer)
        ];
        var aufgaben = await sql.LiesAsync(LiesSichtbareKennungImKreis, parameter, leser => new Aufgabenkennung(leser.GetGuid(0)), ct);
        return aufgaben.SingleOrDefault();
    }

    internal async Task<Aufgabenkennung?> LiesSichtbareKennungAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, EigeneAufgabenadresse adresse, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [.. Sichtbarkeitsfilter.Parameter(benutzer), new("@Kreis", adresse.Kreis), new("@Nummer", adresse.Nummer)];
        var aufgaben = await sql.LiesAsync(LiesSichtbareKennungImEigenenKreis, parameter, leser => new Aufgabenkennung(leser.GetGuid(0)), ct);
        return aufgaben.SingleOrDefault();
    }

    public async Task<Aufgabenkopf?> LiesKopfAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [.. Sichtbarkeitsfilter.Parameter(benutzer), new("@AufgabeId", kennung.Wert), new("@Jetzt", jetzt)];
        var koepfe = await sql.LiesAsync(LiesKopf, parameter, leser => LiesKopfzeile(leser, kennung), ct);
        return koepfe.SingleOrDefault();
    }

    public async Task<Zustaendigenliste> LiesZustaendigeAsync(SqlVerbindung sql, Aufgabenkennung kennung, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@AufgabeId", kennung.Wert)];
        var zustaendige = await sql.LiesAsync(LiesZustaendigeMitNamen, parameter, leser => new Zustaendiger(leser.GetString(0), leser.GetString(1), leser.GetInt32(2) == 1), ct);
        return new Zustaendigenliste(zustaendige);
    }

    // Die Boards sind die Plätze, die der Leser sieht; ohne eines (der Superadmin an einer Aufgabe ohne Platz) gilt wie bisher die Vorgabe.
    public async Task<Aufgabenfelder> LiesFelderAsync(SqlVerbindung sql, Aufgabenkennung kennung, SichtbarePlaetze plaetze, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@AufgabeId", kennung.Wert), .. WirksameKlassen.Parameter(BoardsDer(plaetze))];
        var felder = await sql.LiesAsync(LiesFelder, parameter, LiesFelderzeile, ct);
        return felder.Single();
    }

    private static List<int> BoardsDer(SichtbarePlaetze plaetze)
    {
        var boards = new List<int>(plaetze.Platzanzahl);
        for (var i = 0; i < plaetze.Platzanzahl; i++)
        {
            var platz = plaetze[i];
            var istNeu = !boards.Contains(platz.BoardId);
            if (istNeu)
            {
                boards.Add(platz.BoardId);
            }
        }

        return boards;
    }

    private static Aufgabenfelder LiesFelderzeile(SqlDataReader leser)
    {
        DateOnly? faellig = null;
        var hatFaelligkeit = !leser.IsDBNull(1);
        if (hatFaelligkeit)
        {
            faellig = leser.GetFieldValue<DateOnly>(1);
        }

        var labels = Feldjson.Labels(OptionalerText(leser, 2));
        var waehlbar = Feldjson.Klassen(OptionalerText(leser, 3));
        return new Aufgabenfelder(KlasseDerAufgabe(OptionalerText(leser, 0), waehlbar), labels, faellig, waehlbar);
    }

    // Bezeichnung und Farbe der Klasse stammen vom ersten sichtbaren Board, das den Schlüssel führt; führt keines ihn, steht der Schlüssel als Text ohne Farbe.
    private static Aufgabenklasse? KlasseDerAufgabe(string? schluessel, Klassenliste waehlbar)
    {
        if (schluessel is null)
        {
            return null;
        }

        foreach (var klasse in waehlbar)
        {
            var istDie = string.Equals(klasse.Schluessel, schluessel, StringComparison.Ordinal);
            if (istDie)
            {
                return new Aufgabenklasse(schluessel, klasse.Bezeichnung, klasse.Farbe);
            }
        }

        return new Aufgabenklasse(schluessel, null, null);
    }

    private static string? OptionalerText(SqlDataReader leser, int spalte)
    {
        if (leser.IsDBNull(spalte))
        {
            return null;
        }

        return leser.GetString(spalte);
    }

    public async Task<Herkunftsliste> LiesHerkunftAsync(SqlVerbindung sql, Aufgabenkennung kennung, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@AufgabeId", kennung.Wert)];
        var eintraege = await sql.LiesAsync(LiesHerkunftMitKuerzel, parameter, leser => new Herkunftseintrag(leser.GetString(0), leser.GetString(1)), ct);
        return new Herkunftsliste(eintraege);
    }

    public async Task<Commitliste> LiesCommitsAsync(SqlVerbindung sql, Aufgabenkennung kennung, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@AufgabeId", kennung.Wert)];
        var eintraege = await sql.LiesAsync(LiesCommitsMitKuerzel, parameter, leser => new Commiteintrag(leser.GetString(0), leser.GetString(1)), ct);
        return new Commitliste(eintraege);
    }

    public async Task<Teilaufgabenliste> LiesTeilaufgabenAsync(SqlVerbindung sql, Aufgabenkennung kennung, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@AufgabeId", kennung.Wert)];
        var eintraege = await sql.LiesAsync(LiesTeilaufgabenInReihenfolge, parameter,
            leser => new Teilaufgabeneintrag(leser.GetGuid(0), leser.GetString(1), leser.GetBoolean(2), leser.GetInt32(3)), ct);
        return new Teilaufgabenliste(eintraege);
    }

    public async Task<Aufgabensignalliste> LiesSignaleAsync(SqlVerbindung sql, Aufgabenkennung kennung, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@AufgabeId", kennung.Wert)];
        var signale = await sql.LiesAsync(LiesSignaleMitEinrichtung, parameter, LiesSignalzeile, ct);
        return new Aufgabensignalliste(signale);
    }

    private static Aufgabensignal LiesSignalzeile(SqlDataReader leser)
    {
        var istEingerichtet = !leser.IsDBNull(1);
        if (!istEingerichtet)
        {
            return new Aufgabensignal(leser.GetString(0), null, null);
        }

        return new Aufgabensignal(leser.GetString(0), leser.GetString(1), leser.GetString(2));
    }

    private static Aufgabenkopf LiesKopfzeile(SqlDataReader leser, Aufgabenkennung kennung)
    {
        Aufgabennummer? nummer = null;
        var hatNummer = !leser.IsDBNull(1) && !leser.IsDBNull(2);
        if (hatNummer)
        {
            nummer = new Aufgabennummer(Nummernkreisarten.Aus(leser.GetString(9)), leser.GetString(1), leser.GetInt64(2));
        }

        Aufgabenquelle? quelle = null;
        var hatQuelle = !leser.IsDBNull(5);
        if (hatQuelle)
        {
            Aufgabennummer? quellnummer = null;
            var istNummeriert = !leser.IsDBNull(7) && !leser.IsDBNull(8);
            if (istNummeriert)
            {
                quellnummer = new Aufgabennummer(Nummernkreisarten.Aus(leser.GetString(10)), leser.GetString(7), leser.GetInt64(8));
            }

            quelle = new Aufgabenquelle(new Aufgabenkennung(leser.GetGuid(5)), quellnummer, leser.GetString(6));
        }

        var fortschritt = Fortschrittsbildzeile.Lies(leser, 11);
        var reservierung = LiesReservierung(leser, 18);
        return new Aufgabenkopf(kennung, nummer, leser.GetString(0), leser.GetString(3), leser.GetInt32(4), quelle, fortschritt, reservierung);
    }

    private static Reservierungsbild? LiesReservierung(SqlDataReader leser, int start)
    {
        var istReserviert = !leser.IsDBNull(start);
        if (!istReserviert)
        {
            return null;
        }

        var beginn = leser.GetFieldValue<DateTimeOffset>(start);
        var person = new Reservierungsperson(leser.GetString(start + 2), leser.GetString(start + 3));
        return new Reservierungsbild(person, leser.GetString(start + 1), beginn, Reservierungsfrist.LaeuftAb(beginn));
    }
}
