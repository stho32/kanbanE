namespace KanbanE.BL.Ablage;

public sealed class GeschuetzteOrte
{
    private readonly char _trenner;
    private readonly StringComparer _vergleich;
    private readonly string[][] _baeume;
    private readonly string[][] _einzelorte;
    private readonly string[][] _systemordner;

    public GeschuetzteOrte(bool windows, IEnumerable<string> baeume, IEnumerable<string> einzelorte,
        IEnumerable<string> systemordner)
    {
        _trenner = windows ? '\\' : '/';
        _vergleich = windows ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        _baeume = baeume.Select(Pfadteile).ToArray();
        _einzelorte = einzelorte.Select(Pfadteile).ToArray();
        _systemordner = systemordner.Select(Pfadteile).ToArray();
    }

    public bool Erlaubt(string normalisierterPfad)
    {
        var teile = Pfadteile(normalisierterPfad);
        var istWurzel = teile.Length <= 1;
        return !istWurzel
            && !_baeume.Any(ort => Enthaelt(ort, teile) || Enthaelt(teile, ort))
            && !_einzelorte.Any(ort => Enthaelt(teile, ort))
            && !_systemordner.Any(ort => Enthaelt(ort, teile));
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
