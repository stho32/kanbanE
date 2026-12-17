using KanbanE.BL.Abfragen;
using KanbanE.BL.Aufgaben.Reservierung;

namespace KanbanE.BL.Boards.Ansicht;

public static class Leseformpruefung
{
    private const string SortierungZuletzt = "zuletzt";

    public static Leseformergebnis PruefeBoarduebersicht(Abfragewert zustand, Abfragewert sortierung, Abfragewert seite,
        Abfragewert proSeite, Abfragewert q)
    {
        var suche = Suchtext.LiesNachCodepunkten(q, 100);
        if (suche is Suchtextergebnis.Ungueltig)
        {
            return new LeseformUngueltig(Leseformgrund.Suche);
        }
        var text = suche as Suchtextergebnis.Text;
        var fehler = PruefeSortierung(sortierung, text is not null, erlaubtTitel: true);
        if (fehler is not null)
        {
            return fehler;
        }
        var nummer = Ziffernspanne.Lies(seite, 1, 1, int.MaxValue);
        if (nummer is null)
        {
            return new LeseformUngueltig(Leseformgrund.Seite);
        }
        var groesse = Ziffernspanne.Lies(proSeite, 25, 1, 50);
        if (groesse is null)
        {
            return new LeseformUngueltig(Leseformgrund.ProSeite);
        }
        if (zustand.KommtMehrfach || zustand.Text is not (null or "aktiv" or "archiviert"))
        {
            return new LeseformUngueltig(Leseformgrund.Zustand);
        }
        return new Boarduebersichtsform(zustand.Text ?? "aktiv", sortierung.Text ?? SortierungZuletzt,
            (int)nummer.Value, (int)groesse.Value, text?.Wert, text?.Laenge ?? 0);
    }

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

    // Die Form der Liste der Reservierungen (R00165, Angriffsmatrix I0074 B1–B5): limit 1 bis 100 (Vorgabe 50; die Grenze der Kartenseiten, 200, wird nicht geerbt), nach nur in der Form von „weiter“, beides vor der Sicht.
    public static Leseformergebnis PruefeReservierungen(Abfragewert nach, Abfragewert limit)
    {
        if (nach.KommtMehrfach)
        {
            return new LeseformUngueltig(Leseformgrund.Cursor);
        }

        Reservierungscursor? cursor = null;
        if (nach.Text is not null)
        {
            cursor = Reservierungscursor.AusText(nach.Text);
            if (cursor is null)
            {
                return new LeseformUngueltig(Leseformgrund.Cursor);
            }
        }

        var seitengroesse = Ziffernspanne.Lies(limit, vorgabe: 50, kleinste: 1, groesste: 100);
        if (seitengroesse is null)
        {
            return new LeseformUngueltig(Leseformgrund.Limit);
        }

        return new Reservierungsleseform(cursor, (int)seitengroesse.Value);
    }

    public static Leseformergebnis PruefeBoardauswahl(Abfragewert sortierung, Abfragewert seite, Abfragewert proSeite, Abfragewert q)
    {
        const int hoechsteSuchlaenge = 100;
        var suche = Suchtext.Lies(q, hoechsteSuchlaenge);
        if (suche is Suchtextergebnis.Ungueltig)
        {
            return new LeseformUngueltig(Leseformgrund.Suche);
        }

        var hatSuchtext = suche is Suchtextergebnis.Text;
        var sortierfehler = PruefeSortierung(sortierung, hatSuchtext);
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

        return BildeBoardauswahlform(suche, (int)seitennummer.Value, (int)seitengroesse.Value);
    }

    private static LeseformUngueltig? PruefeSortierung(Abfragewert sortierung, bool hatSuchtext, bool erlaubtTitel = false)
    {
        if (sortierung.KommtMehrfach)
        {
            return new LeseformUngueltig(Leseformgrund.Sortierung);
        }

        if (sortierung.Text is null)
        {
            return null;
        }
        if (hatSuchtext)
        {
            return new LeseformUngueltig(Leseformgrund.SortierungMitSuche);
        }

        var istSortierungUnbekannt = sortierung.Text != SortierungZuletzt && !(erlaubtTitel && sortierung.Text == "titel");
        if (istSortierungUnbekannt)
        {
            return new LeseformUngueltig(Leseformgrund.Sortierung);
        }

        return null;
    }

    private static Leseformergebnis BildeBoardauswahlform(Suchtextergebnis suche, int seite, int proSeite)
    {
        return suche switch
        {
            Suchtextergebnis.Text text => new Suchform(text.Wert, text.Laenge, seite, proSeite),
            Suchtextergebnis.Leer or Suchtextergebnis.Fehlt => new Boardauswahlform(seite, proSeite),
            _ => throw new InvalidOperationException("Nur eine gültige Suche ergibt eine Boardauswahl.")
        };
    }
}
