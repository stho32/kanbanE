using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Tests.Benutzer;

internal sealed class TestBenutzerRepository : IBenutzerRepository
{
    public bool SuperadminIstVorhanden { get; set; }

    public int AnzahlZustandsabfragen { get; private set; }

    public int AnzahlAnlegeversuche { get; private set; }

    public Festlegeergebnis AntwortBeimAnlegen { get; set; } = Festlegeergebnis.Festgelegt;

    public Task<bool> IstSuperadminVorhandenAsync(CancellationToken ct)
    {
        AnzahlZustandsabfragen++;
        return Task.FromResult(SuperadminIstVorhanden);
    }

    public Task<Festlegeergebnis> LegeSuperadminMitSitzungAnAsync(Passworthash hash, NeueSitzung sitzung, CancellationToken ct)
    {
        AnzahlAnlegeversuche++;
        return Task.FromResult(AntwortBeimAnlegen);
    }

    public Task<GespeicherteSitzung?> LiesSitzungAsync(string idHash, CancellationToken ct)
    {
        throw new NotSupportedException("Die Einrichtung liest keine Sitzung.");
    }

    public Task VermerkeZuletztGesehenAsync(string idHash, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        throw new NotSupportedException("Die Einrichtung vermerkt keine Sitzung.");
    }
}
