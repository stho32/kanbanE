namespace KanbanE.BL.Benutzer;

public sealed class Sitzung
{
    private readonly IBenutzerRepository _repository;
    private readonly TimeProvider _uhr;

    public Sitzung(IBenutzerRepository repository, TimeProvider uhr)
    {
        _repository = repository;
        _uhr = uhr;
    }

    public async Task<AngemeldeterBenutzer?> AufloesenAsync(string wert, CancellationToken ct = default)
    {
        var idHash = Sitzungswert.IdHashVon(wert);
        var gespeichert = await _repository.LiesSitzungAsync(idHash, ct);
        if (gespeichert is null)
        {
            return null;
        }

        var jetzt = _uhr.GetUtcNow();
        var istGueltig = Sitzungsgueltigkeit.IstGueltig(gespeichert, jetzt);
        if (!istGueltig)
        {
            return null;
        }

        var mussVermerken = Sitzungsgueltigkeit.IstZuletztGesehenZuVermerken(gespeichert, jetzt);
        if (mussVermerken)
        {
            await _repository.VermerkeZuletztGesehenAsync(idHash, jetzt, ct);
        }

        return new AngemeldeterBenutzer(gespeichert.BenutzerId, gespeichert.Anmeldename, gespeichert.Kuerzel,
            gespeichert.IstSuperadmin, idHash, gespeichert.PersonId);
    }

    public async Task<bool> BeendenAsync(string? wert, CancellationToken ct = default)
    {
        var kommtOhneWert = string.IsNullOrEmpty(wert);
        if (kommtOhneWert)
        {
            return false;
        }

        return await _repository.LoescheSitzungAsync(Sitzungswert.IdHashVon(wert!), ct);
    }
}
