namespace KanbanE.BL.Ablage;

internal sealed class GeschuetzteOrte
{
    private readonly char _trenner;
    private readonly StringComparer _vergleich;
    private readonly string[][] _baeume;
    private readonly string[][] _einzelorte;
    private readonly string[][] _systemordner;

    internal GeschuetzteOrte(bool windows, IEnumerable<string> baeume, IEnumerable<string> einzelorte,
        IEnumerable<string> systemordner)
    {
        _trenner = windows ? '\\' : '/';
        _vergleich = windows ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        _baeume = baeume.Select(Pfadteile).ToArray();
        _einzelorte = einzelorte.Select(Pfadteile).ToArray();
        _systemordner = systemordner.Select(Pfadteile).ToArray();
    }

    internal static GeschuetzteOrte AmStart(string konfigurationsdatei, string zertifikate, string protokoll)
    {
        var windows = OperatingSystem.IsWindows();
        var system = new Ablagedateisystem();
        return new GeschuetzteOrte(windows,
            BeideSchreibweisen([zertifikate, protokoll], windows, system),
            BeideSchreibweisen([konfigurationsdatei, AppContext.BaseDirectory], windows, system),
            BeideSchreibweisen(Systemordner(windows), windows, system));
    }

    internal bool Erlaubt(string normalisierterPfad)
    {
        var teile = Pfadteile(normalisierterPfad);
        var istWurzel = teile.Length <= 1;
        return !istWurzel
            && !_baeume.Any(ort => Enthaelt(ort, teile) || Enthaelt(teile, ort))
            && !_einzelorte.Any(ort => Enthaelt(teile, ort))
            && !_systemordner.Any(ort => Enthaelt(ort, teile));
    }

    private static IEnumerable<string> BeideSchreibweisen(IEnumerable<string> orte, bool windows, IAblagedateisystem system)
    {
        foreach (var ort in orte)
        {
            var voll = Path.GetFullPath(ort);
            yield return NormalisiereOrt(voll, windows);
            yield return NormalisiereOrt(system.LoeseVerweiseAuf(voll), windows);
        }
    }

    private static string NormalisiereOrt(string ort, bool windows)
    {
        return Ablagepfad.Normalisiere(ort, windows) ?? throw new IOException("Ein geschützter Ort ist nicht prüfbar.");
    }

    private static IEnumerable<string> Systemordner(bool windows)
    {
        if (!windows)
        {
            return ["/etc", "/proc", "/sys", "/dev", "/boot", "/bin", "/sbin", "/lib", "/lib64", "/usr", "/run"];
        }

        return new[] { "SystemRoot", "ProgramFiles", "ProgramFiles(x86)" }
            .Select(Environment.GetEnvironmentVariable).OfType<string>().Where(ort => ort.Length > 0);
    }

    private string[] Pfadteile(string pfad)
    {
        return pfad.TrimEnd(_trenner).Split(_trenner);
    }

    private bool Enthaelt(string[] eltern, string[] kind)
    {
        return eltern.Length <= kind.Length && eltern.SequenceEqual(kind.Take(eltern.Length), _vergleich);
    }
}
