namespace KanbanE.BL.Personen.Verzeichnis;

// Die Wortlaute der Filter an einer Stelle: die Prüfung der Anfrage, das Protokoll und die Beschreibung lesen alle aus dieser Tabelle.
public static class Personenfiltercodes
{
    private static readonly (Personenfilter Filter, string Code)[] Tabelle =
    [
        (Personenfilter.Alle, "alle"),
        (Personenfilter.MitAnmeldung, "mit-anmeldung"),
        (Personenfilter.OhneAnmeldung, "ohne-anmeldung"),
        (Personenfilter.Agenten, "agenten"),
        (Personenfilter.Stillgelegte, "stillgelegte")
    ];

    // Die Codes der vier Filter, die die Menge zerlegen; „alle“ ist keiner von ihnen.
    public static IEnumerable<string> Zerlegende => Tabelle.Where(zeile => zeile.Filter != Personenfilter.Alle).Select(zeile => zeile.Code);

    public static Personenfilter? Lies(string code)
    {
        foreach (var zeile in Tabelle)
        {
            if (string.Equals(zeile.Code, code, StringComparison.Ordinal))
            {
                return zeile.Filter;
            }
        }

        return null;
    }

    public static string Code(Personenfilter filter)
    {
        foreach (var zeile in Tabelle)
        {
            if (zeile.Filter == filter)
            {
                return zeile.Code;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(filter), filter, "Unbekannter Filter der Personenliste.");
    }
}
