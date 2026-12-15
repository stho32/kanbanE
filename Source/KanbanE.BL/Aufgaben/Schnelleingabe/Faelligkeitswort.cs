using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Aufgaben.Schnelleingabe;

// Das Datumswort hinter `due:` (ADR-0104 Entscheidung 2): `heute`, `morgen`, `übermorgen`/`uebermorgen` (ohne Unterscheidung von Groß- und Kleinschreibung),
// `+N` (1–3650 Tage, nur ASCII-Ziffern), `JJJJ-MM-TT`, `TT.MM.JJJJ` und `TT.MM.` (nächstes Vorkommen ab heute). Alles, was nicht eindeutig lesbar ist, ist null und
// bleibt Text; nie eine Ausnahme. Der Tag rechnet in Kalendertagen, nie in Stunden.
internal static class Faelligkeitswort
{
    private const int HoechstensTage = 3650;
    private const int HoechstensStellenVonPlus = 4;

    public static DateOnly? Lies(string wert, DateOnly heute)
    {
        var wort = LiesWort(wert, heute);
        if (wort is not null)
        {
            return wort;
        }

        var istPlus = wert.Length > 1 && wert[0] == '+';
        if (istPlus)
        {
            return LiesPlus(wert[1..], heute);
        }

        var hatPunkt = wert.Contains('.', StringComparison.Ordinal);
        if (hatPunkt)
        {
            return LiesMitPunkten(wert, heute);
        }

        return Faelligkeitsregel.Pruefe(wert);
    }

    private static DateOnly? LiesWort(string wert, DateOnly heute)
    {
        if (string.Equals(wert, "heute", StringComparison.OrdinalIgnoreCase))
        {
            return heute;
        }

        if (string.Equals(wert, "morgen", StringComparison.OrdinalIgnoreCase))
        {
            return heute.AddDays(1);
        }

        var istUebermorgen = string.Equals(wert, "übermorgen", StringComparison.OrdinalIgnoreCase)
            || string.Equals(wert, "uebermorgen", StringComparison.OrdinalIgnoreCase);
        if (istUebermorgen)
        {
            return heute.AddDays(2);
        }

        return null;
    }

    private static DateOnly? LiesPlus(string ziffern, DateOnly heute)
    {
        var istZahl = ziffern.Length is >= 1 and <= HoechstensStellenVonPlus && ziffern.All(char.IsAsciiDigit);
        if (!istZahl)
        {
            return null;
        }

        var tage = int.Parse(ziffern, System.Globalization.CultureInfo.InvariantCulture);
        var liegtImBereich = tage is >= 1 and <= HoechstensTage;
        if (!liegtImBereich)
        {
            return null;
        }

        return heute.AddDays(tage);
    }

    // `TT.MM.JJJJ` (Pflichtform, zweistellig) oder `TT.MM.`; nie getrimmt, nie mit fremden Ziffern.
    private static DateOnly? LiesMitPunkten(string wert, DateOnly heute)
    {
        var teile = wert.Split('.');
        var tag = teile.Length == 3 ? Zweistellig(teile[0]) : null;
        var monat = teile.Length == 3 ? Zweistellig(teile[1]) : null;
        if (tag is not int tagwert || monat is not int monatwert)
        {
            return null;
        }

        var istOhneJahr = teile.Length == 3 && teile[2].Length == 0;
        if (istOhneJahr)
        {
            return NaechstesVorkommen(tagwert, monatwert, heute);
        }

        var hatVollesJahr = teile[2].Length == 4 && teile[2].All(char.IsAsciiDigit);
        if (!hatVollesJahr)
        {
            return null;
        }

        return Tag(int.Parse(teile[2], System.Globalization.CultureInfo.InvariantCulture), monatwert, tagwert);
    }

    // Heute oder später in diesem Jahr, sonst im Folgejahr; gibt es das Datum dort nicht (29.02. im Nichtschaltjahr), bleibt es Text (PO #95 (7)).
    private static DateOnly? NaechstesVorkommen(int tag, int monat, DateOnly heute)
    {
        var inDiesemJahr = Tag(heute.Year, monat, tag);
        var istNochNichtVorbei = inDiesemJahr is DateOnly kandidat && kandidat >= heute;
        if (istNochNichtVorbei)
        {
            return inDiesemJahr;
        }

        var hatDatumDiesesJahr = inDiesemJahr is not null;
        var kommtErstImFolgejahr = hatDatumDiesesJahr || IstSchonVorbei(monat, tag, heute);
        if (!kommtErstImFolgejahr)
        {
            return null;
        }

        return Tag(heute.Year + 1, monat, tag);
    }

    private static bool IstSchonVorbei(int monat, int tag, DateOnly heute) => (monat, tag).CompareTo((heute.Month, heute.Day)) < 0;

    private static DateOnly? Tag(int jahr, int monat, int tag)
    {
        var istGueltig = jahr is >= 1 and <= 9999 && monat is >= 1 and <= 12 && tag >= 1 && tag <= DateTime.DaysInMonth(jahr, monat);
        if (!istGueltig)
        {
            return null;
        }

        return new DateOnly(jahr, monat, tag);
    }

    private static int? Zweistellig(string text)
    {
        var istZweiAsciiZiffern = text.Length == 2 && text.All(char.IsAsciiDigit);
        if (!istZweiAsciiZiffern)
        {
            return null;
        }

        return ((text[0] - '0') * 10) + (text[1] - '0');
    }
}
