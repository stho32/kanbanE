using KanbanE.BL.Benutzer;

namespace KanbanE.BL.IntegrationTests.Benutzer;

internal sealed class RepositoryMitHaken : IBenutzerRepository
{
    private readonly IBenutzerRepository _echtes;
    private readonly Func<Task> _vorDemAnlegen;

    public RepositoryMitHaken(IBenutzerRepository echtes, Func<Task> vorDemAnlegen)
    {
        _echtes = echtes;
        _vorDemAnlegen = vorDemAnlegen;
    }

    public Task<bool> IstSuperadminVorhandenAsync(CancellationToken ct)
    {
        return _echtes.IstSuperadminVorhandenAsync(ct);
    }

    public async Task<Festlegeergebnis> LegeSuperadminMitSitzungAnAsync(Passworthash hash, NeueSitzung sitzung, CancellationToken ct)
    {
        await _vorDemAnlegen();
        return await _echtes.LegeSuperadminMitSitzungAnAsync(hash, sitzung, ct);
    }

    public Task<GespeicherteSitzung?> LiesSitzungAsync(string idHash, CancellationToken ct)
    {
        return _echtes.LiesSitzungAsync(idHash, ct);
    }

    public Task VermerkeZuletztGesehenAsync(string idHash, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        return _echtes.VermerkeZuletztGesehenAsync(idHash, zeitpunkt, ct);
    }
}
