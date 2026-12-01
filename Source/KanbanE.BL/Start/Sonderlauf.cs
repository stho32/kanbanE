namespace KanbanE.BL.Start;

public static class Sonderlauf
{
    private const string Stammzertifikatschluessel = "stammzertifikat";
    private const string Notwegschluessel = "superadmin-passwort";

    public static SonderlaufAuswahl Ermittle(string[] argumente)
    {
        var sonderpositionen = Enumerable.Range(0, argumente.Length)
            .Where(position => IstSonderlaufschalter(argumente[position])).ToArray();
        if (sonderpositionen.Length == 0)
        {
            return new SonderlaufAuswahl(null, false, argumente);
        }

        var sindMehrereSonderlaeufe = sonderpositionen.Length > 1;
        if (sindMehrereSonderlaeufe)
        {
            throw new StartVerweigertException(Startcode.Konfiguration,
                "--stammzertifikat und --superadmin-passwort sind nur einzeln zulässig.");
        }

        var position = sonderpositionen[0];
        var istNotweg = HatSchluessel(argumente[position], Notwegschluessel);
        if (istNotweg)
        {
            PruefeNotwegOhneWert(argumente, position);
            return new SonderlaufAuswahl(null, true, OhneArgumente(argumente, position, 1));
        }

        return LiesStammzertifikatauswahl(argumente, position);
    }

    private static bool IstSonderlaufschalter(string argument) =>
        HatSchluessel(argument, Stammzertifikatschluessel) || HatSchluessel(argument, Notwegschluessel);

    private static bool HatSchluessel(string argument, string gesucht)
    {
        var praefixlaenge = Praefixlaenge(argument);
        if (praefixlaenge == 0)
        {
            return false;
        }

        var schluessel = argument.AsSpan(praefixlaenge);
        var gleichheitszeichen = schluessel.IndexOf('=');
        if (gleichheitszeichen >= 0)
        {
            schluessel = schluessel[..gleichheitszeichen];
        }

        return schluessel.Equals(gesucht, StringComparison.OrdinalIgnoreCase);
    }

    private static int Praefixlaenge(string argument)
    {
        if (argument.StartsWith("--", StringComparison.Ordinal))
        {
            return 2;
        }

        if (argument.StartsWith('-') || argument.StartsWith('/'))
        {
            return 1;
        }

        return 0;
    }

    private static void PruefeNotwegOhneWert(string[] argumente, int position)
    {
        var hatWert = argumente[position].Contains('=') ||
            (position + 1 < argumente.Length && !argumente[position + 1].StartsWith("--", StringComparison.Ordinal));
        if (hatWert)
        {
            throw new StartVerweigertException(Startcode.Konfiguration, "--superadmin-passwort nimmt keinen Wert an.");
        }
    }

    private static SonderlaufAuswahl LiesStammzertifikatauswahl(string[] argumente, int position)
    {
        var gleichheitszeichen = argumente[position].IndexOf('=');
        var anzahlEntfernen = 1;
        string? ziel = null;
        if (gleichheitszeichen >= 0)
        {
            ziel = argumente[position][(gleichheitszeichen + 1)..];
        }
        else if (position + 1 < argumente.Length)
        {
            ziel = argumente[position + 1];
            anzahlEntfernen = 2;
        }

        var zielFehlt = string.IsNullOrWhiteSpace(ziel) || ziel.StartsWith("--", StringComparison.Ordinal);
        if (zielFehlt)
        {
            throw new StartVerweigertException(Startcode.Konfiguration, "--stammzertifikat braucht eine Zieldatei.");
        }

        return new SonderlaufAuswahl(ziel, false, OhneArgumente(argumente, position, anzahlEntfernen));
    }

    private static string[] OhneArgumente(string[] argumente, int position, int anzahl) =>
        [.. argumente.AsSpan(0, position), .. argumente.AsSpan(position + anzahl)];
}
