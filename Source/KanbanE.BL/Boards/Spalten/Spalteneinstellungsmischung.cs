using KanbanE.BL.Boards.Spalteneinstellungen;

namespace KanbanE.BL.Boards.Spalten;

// Der Stand nach einer Änderung (ADR-0103 Entscheidungen 2 und 8): ein fehlendes Feld bleibt, null setzt zurück, ein Wert setzt. Nur Felder, deren Wert sich wirklich ändert, zählen als geändert —
// eine Handlung ohne geänderte Felder schreibt nichts und meldet nichts. Rein: der alte Stand und die Änderung rein, der neue Stand und die Wechsel raus.
public static class Spalteneinstellungsmischung
{
    public static Spalteneinstellungsmischungsergebnis Mische(Spalteneinstellung alt, Spalteneinstellungsaenderung aenderung)
    {
        List<Spalteneinstellungswechsel> wechsel = [];
        var wip = Mische(alt.WipGrenze, aenderung.WipGrenze, Spalteneinstellungsfelder.WipGrenze, wechsel);
        var notiz = Mische(alt.Notiz, aenderung.Notiz, Spalteneinstellungsfelder.Notiz, wechsel);
        var farbe = Mische(alt.Farbe, aenderung.Farbe, Spalteneinstellungsfelder.Farbe, wechsel);
        var eigentuemer = Mische(alt.Eigentuemer, aenderung.Eigentuemer, Spalteneinstellungsfelder.Eigentuemer, wechsel);
        var trenner = alt.Datumstrenner;
        if (aenderung.Datumstrenner.HatWert && aenderung.Datumstrenner.Wert != alt.Datumstrenner)
        {
            trenner = aenderung.Datumstrenner.Wert;
            wechsel.Add(new Spalteneinstellungswechsel(Spalteneinstellungsfelder.Datumstrenner, alt.Datumstrenner, trenner));
        }

        return new Spalteneinstellungsmischungsergebnis(new Spalteneinstellung(wip, notiz, farbe, eigentuemer, trenner), wechsel);
    }

    private static int? Mische(int? alt, Spaltenangabe<int> angabe, string feld, List<Spalteneinstellungswechsel> wechsel)
    {
        var neu = alt;
        if (angabe.Genannt)
        {
            neu = angabe.HatWert ? angabe.Wert : null;
        }

        if (neu != alt)
        {
            wechsel.Add(new Spalteneinstellungswechsel(feld, alt, neu));
        }

        return neu;
    }

    private static string? Mische(string? alt, Spaltenangabe<string> angabe, string feld, List<Spalteneinstellungswechsel> wechsel)
    {
        var neu = alt;
        if (angabe.Genannt)
        {
            neu = angabe.HatWert ? angabe.Wert : null;
        }

        if (!string.Equals(neu, alt, StringComparison.Ordinal))
        {
            wechsel.Add(new Spalteneinstellungswechsel(feld, alt, neu));
        }

        return neu;
    }
}

public sealed record Spalteneinstellungswechsel(string Feld, object? Alt, object? Neu);

public sealed record Spalteneinstellungsmischungsergebnis(Spalteneinstellung Neu, IReadOnlyList<Spalteneinstellungswechsel> Wechsel)
{
    public bool IstUnveraendert => Wechsel.Count == 0;
}
