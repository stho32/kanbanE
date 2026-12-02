namespace KanbanE.BL.Ablage;

// Vergleich ganzer Pfadteile, nie per Zeichenkettenanfang: /srv/ab liegt nicht in /srv/a (R00041).
internal static class Ordnerbezug
{
    internal static Ordnerlage Vergleiche(string neu, string bekannt, bool windows)
    {
        var neueTeile = Pfadteile(neu, windows);
        var bekannteTeile = Pfadteile(bekannt, windows);
        var vergleich = StringComparer.Ordinal;
        if (windows)
        {
            vergleich = StringComparer.OrdinalIgnoreCase;
        }

        var gemeinsameLaenge = Math.Min(neueTeile.Length, bekannteTeile.Length);
        var gemeinsamerAnfangStimmt = neueTeile.Take(gemeinsameLaenge).SequenceEqual(bekannteTeile.Take(gemeinsameLaenge), vergleich);
        if (!gemeinsamerAnfangStimmt)
        {
            return Ordnerlage.Getrennt;
        }

        var sindGleichLang = neueTeile.Length == bekannteTeile.Length;
        if (sindGleichLang)
        {
            return Ordnerlage.Gleich;
        }

        return Ordnerlage.Ineinander;
    }

    private static string[] Pfadteile(string pfad, bool windows)
    {
        char[] trenner = ['/'];
        if (windows)
        {
            trenner = ['/', '\\'];
        }

        var teile = pfad.Split(trenner, StringSplitOptions.RemoveEmptyEntries);
        if (windows)
        {
            return teile.Select(teil => teil.TrimEnd('.', ' ')).ToArray();
        }

        return teile;
    }
}

public enum Ordnerlage
{
    Getrennt,
    Gleich,
    Ineinander
}
