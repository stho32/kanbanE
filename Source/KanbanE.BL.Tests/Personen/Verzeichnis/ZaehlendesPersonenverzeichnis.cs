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

    public Task<Personenseite> LiesSeiteAsync(Personenlistenform form, CancellationToken ct)
    {
        Lesezugriffe++;
        LetzteForm = form;
        return Task.FromResult(new Personenseite(_zeilen, _zeilen.Length, new Lesezaehlung(2, _zeilen.Length + 1)));
    }
}
