using System.Globalization;

namespace KanbanE.BL.Boards.Ansicht;

public static class Leseformpruefung
{
    private const string SortierungZuletzt = "zuletzt";

    public static Leseformergebnis PruefeBoardlesen(string? kartenProSpalte)
    {
        var karten = LiesZahlInSpanne(kartenProSpalte, vorgabe: 50, kleinste: 0, groesste: 200);
        if (karten is null)
        {
            return new LeseformUngueltig(Leseformgrund.KartenProSpalte);
        }

        return new Boardleseform(karten.Value);
    }

    public static Leseformergebnis PruefeKartenseite(int spalteId, string? nach, string? limit)
    {
        Kartencursor? cursor = null;
        if (nach is not null)
        {
            cursor = Kartencursor.AusText(nach);
            var istCursorDieserSpalte = cursor is not null && cursor.SpalteId == spalteId;
            if (!istCursorDieserSpalte)
            {
                return new LeseformUngueltig(Leseformgrund.Cursor);
            }
        }

        var seitengroesse = LiesZahlInSpanne(limit, vorgabe: 50, kleinste: 1, groesste: 200);
        if (seitengroesse is null)
        {
            return new LeseformUngueltig(Leseformgrund.Limit);
        }

        return new Kartenseitenform(cursor, seitengroesse.Value);
    }

    public static Leseformergebnis PruefeBoardauswahl(string? sortierung, string? seite, string? proSeite, string? q = null)
    {
        var sindSucheUndSortierungGesetzt = q is not null && sortierung is not null;
        if (sindSucheUndSortierungGesetzt)
        {
            return new LeseformUngueltig(Leseformgrund.SortierungMitSuche);
        }

        var istSortierungUnbekannt = sortierung is not null && !string.Equals(sortierung, SortierungZuletzt, StringComparison.Ordinal);
        if (istSortierungUnbekannt)
        {
            return new LeseformUngueltig(Leseformgrund.Sortierung);
        }

        var seitennummer = LiesZahlInSpanne(seite, vorgabe: 1, kleinste: 1, groesste: int.MaxValue);
        if (seitennummer is null)
        {
            return new LeseformUngueltig(Leseformgrund.Seite);
        }

        var seitengroesse = LiesZahlInSpanne(proSeite, vorgabe: 40, kleinste: 1, groesste: 100);
        if (seitengroesse is null)
        {
            return new LeseformUngueltig(Leseformgrund.ProSeite);
        }

        return BildeBoardauswahlform(q?.Trim(), seitennummer.Value, seitengroesse.Value);
    }

    private static Leseformergebnis BildeBoardauswahlform(string? suchtext, int seite, int proSeite)
    {
        if (suchtext is null or "")
        {
            return new Boardauswahlform(seite, proSeite);
        }

        const int hoechsteSuchlaenge = 100;
        var suchlaenge = suchtext.EnumerateRunes().Count();
        var istZuLang = suchlaenge > hoechsteSuchlaenge;
        if (istZuLang)
        {
            return new LeseformUngueltig(Leseformgrund.Suche);
        }

        return new Suchform(suchtext, suchlaenge, seite, proSeite);
    }

    private static int? LiesZahlInSpanne(string? roh, int vorgabe, int kleinste, int groesste)
    {
        if (roh is null)
        {
            return vorgabe;
        }

        var istZiffernfolge = int.TryParse(roh, NumberStyles.None, CultureInfo.InvariantCulture, out var zahl);
        var liegtInDerSpanne = istZiffernfolge && zahl >= kleinste && zahl <= groesste;
        if (!liegtInDerSpanne)
        {
            return null;
        }

        return zahl;
    }
}
