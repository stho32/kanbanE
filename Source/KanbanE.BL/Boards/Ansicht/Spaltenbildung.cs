namespace KanbanE.BL.Boards.Ansicht;

internal static class Spaltenbildung
{
    public static Spaltensichten Bilde(IReadOnlyList<Spaltenzeile> zeilen, int kartenProSpalte)
    {
        var spalten = new List<Spaltensicht>();
        var zeilenJeSpalte = zeilen.GroupBy(zeile => zeile.SpalteId);
        foreach (var spaltenzeilen in zeilenJeSpalte)
        {
            var erste = spaltenzeilen.First();
            var plaetze = spaltenzeilen.Select(zeile => zeile.Platz).OfType<Platzzeile>().ToList();
            var seite = BildeKartenseite(erste.SpalteId, erste.Anzahl, plaetze, kartenProSpalte);
            spalten.Add(new Spaltensicht(erste.SpalteId, erste.Name, erste.IstAbschluss, seite));
        }

        return new Spaltensichten(spalten);
    }

    public static Kartenseite? BildeSeite(int spalteId, IReadOnlyList<Seitenzeile> zeilen, int limit)
    {
        var gehoertDieSpalteNichtZumBoard = zeilen.Count == 0;
        if (gehoertDieSpalteNichtZumBoard)
        {
            return null;
        }

        var plaetze = zeilen.Select(zeile => zeile.Platz).OfType<Platzzeile>().ToList();
        return BildeKartenseite(spalteId, zeilen[0].Anzahl, plaetze, limit);
    }

    private static Kartenseite BildeKartenseite(int spalteId, int anzahl, List<Platzzeile> plaetze, int seitengroesse)
    {
        var gelieferte = plaetze.Take(seitengroesse).ToList();
        Kartencursor? weiter = null;
        var gibtEsWeitereKarten = plaetze.Count > seitengroesse && gelieferte.Count > 0;
        if (gibtEsWeitereKarten)
        {
            weiter = new Kartencursor(spalteId, gelieferte[^1].Position);
        }

        var karten = new Karten(gelieferte.Select(BildeKarte));
        return new Kartenseite(anzahl, karten, weiter);
    }

    private static Karte BildeKarte(Platzzeile platz)
    {
        Kartennummer? nummer = null;
        if (platz.Kreis is not null && platz.Nummer is long gezogen)
        {
            nummer = new Kartennummer(platz.Kreis, gezogen);
        }

        var kuerzel = Array.Empty<string>();
        if (platz.Zustaendige is not null)
        {
            kuerzel = platz.Zustaendige.Split(',');
        }

        var signale = Array.Empty<string>();
        if (platz.Signale is not null)
        {
            signale = platz.Signale.Split(',');
        }

        return new Karte(platz.Aufgabe, nummer, platz.Titel, new Kartenzustaendige(kuerzel), new Kartensignale(signale),
            platz.Klasse, platz.Labels, platz.Faellig, platz.Herkunft);
    }
}
