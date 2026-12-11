using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Nummernkreise;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Aufgaben.Lesen;

// Liest Kopf und Zuständige einer Aufgabe auf der Verbindung des Aufrufers, damit er die Abfragen eines Lesens zählen kann.
// Ob der Benutzer die Aufgabe sehen darf, entscheidet der Aufrufer vorher.
internal sealed class AufgabenleseRepository
{
    private const string LiesKennungImEigenenKreis = """
        SELECT a.Id
          FROM dbo.Aufgabe      a
          JOIN dbo.Nummernkreis n ON n.Id = a.NummernkreisId
         WHERE n.Art = 'eigen'
           AND n.Kennung = CONVERT(VARCHAR(40), @Kreis)
           AND a.Nummer = @Nummer;
        """;

    // Der Rückverweis (ADR-0056 Festlegung 7) hängt am Kopf: dieselbe Abfrage, keine weitere. Hier steht nur, was die Quelle ist; ob der Leser sie sehen darf,
    // entscheidet AufgabeLesen über die Plätze der Quelle (Platz und Aufgabe werden nur im Topic Boards gejoint, ArchitekturTests R4).
    private const string LiesKopf = """
        SELECT a.Titel, n.Kennung, a.Nummer, ISNULL(b.Text, N''), a.Version, g.QuelleAufgabeId,
               quelle.Titel, quelle.Kreis, quelle.Nummer, n.Art, quelle.Art,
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
               END
          FROM dbo.Aufgabe                  a
          LEFT JOIN dbo.Nummernkreis        n ON n.Id = a.NummernkreisId
          LEFT JOIN dbo.AufgabeBeschreibung b ON b.AufgabeId = a.Id
          LEFT JOIN dbo.AufgabeAusgliederung g ON g.AufgabeId = a.Id
          LEFT JOIN dbo.AufgabeFortschritt  f ON f.AufgabeId = a.Id
          LEFT JOIN dbo.Person             p ON p.Id = f.GesetztVonPersonId
          LEFT JOIN dbo.Benutzer           u ON u.Id = f.GesetztVonBenutzerId
          LEFT JOIN dbo.Person             eigentuemer ON eigentuemer.Id = u.PersonId
         OUTER APPLY
               (
                   SELECT q.Titel, qn.Kennung AS Kreis, q.Nummer, qn.Art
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
    // Wählbar ist heute die Vorgabe der Instanz für jedes sichtbare Board; ab I0077 die Klassen dieser Boards (Angriffsmatrix I0101 KL4).
    private const string LiesFelder = """
        SELECT k.Schluessel, v.Bezeichnung, v.Farbe, a.Faellig,
               (
                   SELECT l.Label AS label
                     FROM dbo.AufgabeLabel l
                    WHERE l.AufgabeId = a.Id
                    ORDER BY l.Position
                      FOR JSON PATH
               ),
               (
                   SELECT wk.Schluessel AS schluessel, w.Bezeichnung AS bezeichnung, w.Farbe AS farbe
                     FROM dbo.Klassenvorgabe w
                     JOIN dbo.Klasse         wk ON wk.Id = w.KlasseId
                    ORDER BY w.Position
                      FOR JSON PATH
               )
          FROM dbo.Aufgabe             a
          LEFT JOIN dbo.Klasse         k ON k.Id = a.KlasseId
          LEFT JOIN dbo.Klassenvorgabe v ON v.KlasseId = a.KlasseId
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

    internal async Task<Aufgabenkennung?> LiesKennungAsync(SqlVerbindung sql, EigeneAufgabenadresse adresse, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Kreis", adresse.Kreis), new("@Nummer", adresse.Nummer)];
        var aufgaben = await sql.LiesAsync(LiesKennungImEigenenKreis, parameter, leser => new Aufgabenkennung(leser.GetGuid(0)), ct);
        return aufgaben.SingleOrDefault();
    }

    public async Task<Aufgabenkopf?> LiesKopfAsync(SqlVerbindung sql, Aufgabenkennung kennung, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@AufgabeId", kennung.Wert)];
        var koepfe = await sql.LiesAsync(LiesKopf, parameter, leser => LiesKopfzeile(leser, kennung), ct);
        return koepfe.SingleOrDefault();
    }

    public async Task<Zustaendigenliste> LiesZustaendigeAsync(SqlVerbindung sql, Aufgabenkennung kennung, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@AufgabeId", kennung.Wert)];
        var zustaendige = await sql.LiesAsync(LiesZustaendigeMitNamen, parameter, leser => new Zustaendiger(leser.GetString(0), leser.GetString(1), leser.GetInt32(2) == 1), ct);
        return new Zustaendigenliste(zustaendige);
    }

    public async Task<Aufgabenfelder> LiesFelderAsync(SqlVerbindung sql, Aufgabenkennung kennung, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@AufgabeId", kennung.Wert)];
        var felder = await sql.LiesAsync(LiesFelder, parameter, LiesFelderzeile, ct);
        return felder.Single();
    }

    private static Aufgabenfelder LiesFelderzeile(SqlDataReader leser)
    {
        Aufgabenklasse? klasse = null;
        var hatKlasse = !leser.IsDBNull(0);
        if (hatKlasse)
        {
            klasse = new Aufgabenklasse(leser.GetString(0), OptionalerText(leser, 1), OptionalerText(leser, 2));
        }

        DateOnly? faellig = null;
        var hatFaelligkeit = !leser.IsDBNull(3);
        if (hatFaelligkeit)
        {
            faellig = leser.GetFieldValue<DateOnly>(3);
        }

        var labels = Feldjson.Labels(OptionalerText(leser, 4));
        var waehlbar = Feldjson.Klassen(OptionalerText(leser, 5));
        return new Aufgabenfelder(klasse, labels, faellig, waehlbar);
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
        return new Aufgabenkopf(kennung, nummer, leser.GetString(0), leser.GetString(3), leser.GetInt32(4), quelle, fortschritt);
    }
}
