using System.Globalization;
using KanbanE.BL.Aufgaben.Kommentare;

namespace KanbanE.Web.Aufgaben;

// limit und frueher von Hand aus der Abfrage (Angriffsmatrix I0105 E3, L3, L4): je genau ein Wert, nur ASCII-Ziffern ohne führende Null,
// limit 1–200, frueher 1–2^63−1; sonst anfrage.ungueltig. Abgewandelte Namen (frueher[], limit.x) sind kein unbekannter Parameter,
// sondern ein Formfehler; alle übrigen Parameter bleiben ohne Wirkung (L8).
internal static class Kommentarabfrageleser
{
    private const string Limitname = "limit";
    private const string Cursorname = "frueher";

    public static Kommentarseitenwahl? Lies(IQueryCollection abfrage)
    {
        var hatAbgewandelteNamen = abfrage.Keys.Any(IstAbgewandelterName);
        if (hatAbgewandelteNamen)
        {
            return null;
        }

        var limit = LiesZahl(abfrage, Limitname, Kommentarseitenwahl.VorgabeLimit);
        var istLimitImBereich = limit is >= 1 and <= Kommentarseitenwahl.HoechstesLimit;
        if (!istLimitImBereich)
        {
            return null;
        }

        var seitengroesse = (int)limit.GetValueOrDefault();
        var istCursorGesendet = abfrage.ContainsKey(Cursorname);
        if (!istCursorGesendet)
        {
            return new Kommentarseitenwahl(seitengroesse, null);
        }

        var frueher = LiesZahl(abfrage, Cursorname, 0);
        if (frueher is null)
        {
            return null;
        }

        return new Kommentarseitenwahl(seitengroesse, frueher);
    }

    private static bool IstAbgewandelterName(string name)
    {
        var istGenau = string.Equals(name, Limitname, StringComparison.OrdinalIgnoreCase) || string.Equals(name, Cursorname, StringComparison.OrdinalIgnoreCase);
        var beginntWieEinBekannter = name.StartsWith(Limitname, StringComparison.OrdinalIgnoreCase) || name.StartsWith(Cursorname, StringComparison.OrdinalIgnoreCase);
        return beginntWieEinBekannter && !istGenau;
    }

    // null: gesendet, aber keine positive Ganzzahl in ASCII-Ziffern im Bereich von long.
    private static long? LiesZahl(IQueryCollection abfrage, string name, long vorgabe)
    {
        var istGesendet = abfrage.TryGetValue(name, out var werte);
        if (!istGesendet)
        {
            return vorgabe;
        }

        var istGenauEinWert = werte.Count == 1 && werte[0] is not null;
        if (!istGenauEinWert)
        {
            return null;
        }

        var text = werte[0]!;
        var istZiffernfolgeOhneFuehrendeNull = text.Length > 0 && text[0] != '0' && text.All(char.IsAsciiDigit);
        if (!istZiffernfolgeOhneFuehrendeNull)
        {
            return null;
        }

        var istLesbar = long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var zahl);
        if (!istLesbar)
        {
            return null;
        }

        return zahl;
    }
}
