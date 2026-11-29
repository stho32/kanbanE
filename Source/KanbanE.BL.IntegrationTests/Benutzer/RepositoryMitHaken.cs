using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.Benutzer.Anmelden;

namespace KanbanE.BL.IntegrationTests.Benutzer;

internal sealed class RepositoryMitHaken : IBenutzerRepository
{
    private readonly IBenutzerRepository _echtes;
    private readonly Func<Task> _vorDemAnlegen;
    private readonly Func<Task>? _vorDemTausch;

    public RepositoryMitHaken(IBenutzerRepository echtes, Func<Task> vorDemAnlegen, Func<Task>? vorDemTausch = null)
    {
        _echtes = echtes;
        _vorDemAnlegen = vorDemAnlegen;
        _vorDemTausch = vorDemTausch;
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

    public Task<Anlegeausgang> LegeBenutzerMitPersonAnAsync(NeuerBenutzer neu, CancellationToken ct)
    {
        return _echtes.LegeBenutzerMitPersonAnAsync(neu, ct);
    }

    public Task<GespeicherteSitzung?> LiesSitzungAsync(string idHash, CancellationToken ct)
    {
        return _echtes.LiesSitzungAsync(idHash, ct);
    }

    public Task VermerkeZuletztGesehenAsync(string idHash, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        return _echtes.VermerkeZuletztGesehenAsync(idHash, zeitpunkt, ct);
    }

    public Task<Anmeldekandidat?> LiesAnmeldekandidatAsync(string anmeldename, CancellationToken ct)
    {
        return _echtes.LiesAnmeldekandidatAsync(anmeldename, ct);
    }

    public async Task<bool> TauscheSitzungAsync(int benutzerId, Passworthash erwartet, NeueSitzung neu, string? alterIdHash, CancellationToken ct)
    {
        if (_vorDemTausch is not null)
        {
            await _vorDemTausch();
        }

        return await _echtes.TauscheSitzungAsync(benutzerId, erwartet, neu, alterIdHash, ct);
    }

    public Task<bool> LoescheSitzungAsync(string idHash, CancellationToken ct)
    {
        return _echtes.LoescheSitzungAsync(idHash, ct);
    }

    public Task<bool> ErsetzePasswortHashAsync(int benutzerId, Passworthash alt, Passworthash neu, CancellationToken ct)
    {
        return _echtes.ErsetzePasswortHashAsync(benutzerId, alt, neu, ct);
    }
}
