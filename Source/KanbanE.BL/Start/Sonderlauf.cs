namespace KanbanE.BL.Start;

public static class Sonderlauf
{
    private const string Stammzertifikatschalter = "--stammzertifikat";

    public static string? ErmittleStammzertifikatziel(string[] argumente)
    {
        var schalter = Array.IndexOf(argumente, Stammzertifikatschalter);
        var istServerlauf = schalter < 0;
        if (istServerlauf)
        {
            return null;
        }

        var istDoppelt = Array.IndexOf(argumente, Stammzertifikatschalter, schalter + 1) >= 0;
        if (istDoppelt)
        {
            throw new StartVerweigertException(Startcode.Konfiguration, $"{Stammzertifikatschalter} darf nur einmal angegeben werden.");
        }

        var zielposition = schalter + 1;
        var zielFehlt = zielposition == argumente.Length || string.IsNullOrWhiteSpace(argumente[zielposition]) ||
            argumente[zielposition].StartsWith("--", StringComparison.Ordinal);
        if (zielFehlt)
        {
            throw new StartVerweigertException(Startcode.Konfiguration, $"{Stammzertifikatschalter} braucht eine Zieldatei.");
        }

        return argumente[zielposition];
    }
}
