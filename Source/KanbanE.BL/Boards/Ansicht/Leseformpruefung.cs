using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Boards.Ansicht;

public static class Leseformpruefung
{
    private const string SortierungZuletzt = "zuletzt";

    public static Leseformergebnis PruefeBoardlesen(Abfragewert kartenProSpalte)
    {
        var karten = Ziffernspanne.Lies(kartenProSpalte, vorgabe: 50, kleinste: 0, groesste: 200);
        if (karten is null)
        {
            return new LeseformUngueltig(Leseformgrund.KartenProSpalte);
        }

        return new Boardleseform((int)karten.Value);
    }

    public static Leseformergebnis PruefeKartenseite(int spalteId, Abfragewert nach, Abfragewert limit)
    {
        if (nach.KommtMehrfach)
        {
            return new LeseformUngueltig(Leseformgrund.Cursor);
        }

        Kartencursor? cursor = null;
        if (nach.Text is not null)
        {
            cursor = Kartencursor.AusText(nach.Text);
            var istCursorDieserSpalte = cursor is not null && cursor.SpalteId == spalteId;
            if (!istCursorDieserSpalte)
            {
                return new LeseformUngueltig(Leseformgrund.Cursor);
            }
        }

        var seitengroesse = Ziffernspanne.Lies(limit, vorgabe: 50, kleinste: 1, groesste: 200);
        if (seitengroesse is null)
        {
            return new LeseformUngueltig(Leseformgrund.Limit);
        }

        return new Kartenseitenform(cursor, (int)seitengroesse.Value);
    }

    public static Leseformergebnis PruefeBoardauswahl(Abfragewert sortierung, Abfragewert seite, Abfragewert proSeite, Abfragewert q)
    {
        if (q.KommtMehrfach)
        {
            return new LeseformUngueltig(Leseformgrund.Suche);
        }

        var suchtext = q.Text?.Trim();
        const int hoechsteSuchlaenge = 100;
        var suchlaenge = suchtext?.EnumerateRunes().Count() ?? 0;
        if (suchlaenge > hoechsteSuchlaenge)
        {
            return new LeseformUngueltig(Leseformgrund.Suche);
        }

        var sortierfehler = PruefeSortierung(sortierung, q.Text);
        if (sortierfehler is not null)
        {
            return sortierfehler;
        }

        var seitennummer = Ziffernspanne.Lies(seite, vorgabe: 1, kleinste: 1, groesste: int.MaxValue);
        if (seitennummer is null)
        {
            return new LeseformUngueltig(Leseformgrund.Seite);
        }

        var seitengroesse = Ziffernspanne.Lies(proSeite, vorgabe: 40, kleinste: 1, groesste: 100);
        if (seitengroesse is null)
        {
            return new LeseformUngueltig(Leseformgrund.ProSeite);
        }

        return BildeBoardauswahlform(suchtext, suchlaenge, (int)seitennummer.Value, (int)seitengroesse.Value);
    }

    private static LeseformUngueltig? PruefeSortierung(Abfragewert sortierung, string? q)
    {
        if (sortierung.KommtMehrfach)
        {
            return new LeseformUngueltig(Leseformgrund.Sortierung);
        }

        if (sortierung.Text is null)
        {
            return null;
        }
        if (q is not null)
        {
            return new LeseformUngueltig(Leseformgrund.SortierungMitSuche);
        }

        var istSortierungUnbekannt = !string.Equals(sortierung.Text, SortierungZuletzt, StringComparison.Ordinal);
        if (istSortierungUnbekannt)
        {
            return new LeseformUngueltig(Leseformgrund.Sortierung);
        }

        return null;
    }

    private static Leseformergebnis BildeBoardauswahlform(string? suchtext, int suchlaenge, int seite, int proSeite)
    {
        if (suchtext is null or "")
        {
            return new Boardauswahlform(seite, proSeite);
        }

        return new Suchform(suchtext, suchlaenge, seite, proSeite);
    }
}
