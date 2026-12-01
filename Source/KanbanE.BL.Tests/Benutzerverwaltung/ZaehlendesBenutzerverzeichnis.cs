using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Tests.Benutzerverwaltung;

internal sealed class ZaehlendesBenutzerverzeichnis : IBenutzerverzeichnis
{
    private readonly Verzeichniszeile[] _zeilen;

    public ZaehlendesBenutzerverzeichnis(params Verzeichniszeile[] zeilen)
    {
        _zeilen = zeilen;
    }

    public int Lesezugriffe { get; private set; }

    public (string Suchtext, long Ueberspringen, int ProSeite)? LetzteSeitenfrage { get; private set; }

    public (string Suchtext, int Hoechstens)? LetzteSuchfrage { get; private set; }

    public Task<Benutzerverzeichnisseite> LiesSeiteAsync(string suchtext, long ueberspringen, int proSeite, CancellationToken ct)
    {
        Lesezugriffe++;
        LetzteSeitenfrage = (suchtext, ueberspringen, proSeite);
        return Task.FromResult(new Benutzerverzeichnisseite(_zeilen, _zeilen.Length, new Lesemass(2, _zeilen.Length + 1)));
    }

    public Task<Benutzersuchzeilen> SucheAsync(string suchtext, int hoechstensZeilen, CancellationToken ct)
    {
        Lesezugriffe++;
        LetzteSuchfrage = (suchtext, hoechstensZeilen);
        var gelieferte = _zeilen.Take(hoechstensZeilen).Select(zeile => new Suchzeile(zeile.Kuerzel, zeile.Name)).ToArray();
        return Task.FromResult(new Benutzersuchzeilen(gelieferte, new Lesemass(1, gelieferte.Length)));
    }
}
