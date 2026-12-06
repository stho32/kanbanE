using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.Tests.Personen.Verzeichnis;

internal sealed class ZaehlendesPersonenverzeichnis : IPersonenverzeichnis
{
    private readonly Personenzeile[] _zeilen;

    public ZaehlendesPersonenverzeichnis(params Personenzeile[] zeilen)
    {
        _zeilen = zeilen;
    }

    public int Lesezugriffe { get; private set; }

    public Personenlistenform? LetzteForm { get; private set; }

    public (string Suchtext, int Hoechstens)? LetzteSuchfrage { get; private set; }

    public Task<Personenseite> LiesSeiteAsync(Personenlistenform form, CancellationToken ct)
    {
        Lesezugriffe++;
        LetzteForm = form;
        return Task.FromResult(new Personenseite(_zeilen, Enumerable.Range(1, _zeilen.Length), _zeilen.Length, new Lesezaehlung(2, _zeilen.Length + 1)));
    }

    public Task<Personensuchzeilen> SucheAsync(string suchtext, int hoechstensZeilen, CancellationToken ct)
    {
        Lesezugriffe++;
        LetzteSuchfrage = (suchtext, hoechstensZeilen);
        var gelieferte = _zeilen.Take(hoechstensZeilen).Select(zeile => new Personentreffer(zeile.Kuerzel, zeile.Name, zeile.Art, zeile.MitBenutzer)).ToArray();
        return Task.FromResult(new Personensuchzeilen(gelieferte, new Lesezaehlung(1, gelieferte.Length)));
    }
}
