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

    public Task<AngemeldeterBenutzer?> AufloesenAsync(string wert, CancellationToken ct = default) =>
        LiesGueltigeSitzungAsync(Sitzungswert.IdHashVon(wert), mitVermerk: true, ct);

    public Task<AngemeldeterBenutzer?> PruefeOhneVermerkAsync(string idHash, CancellationToken ct) =>
        LiesGueltigeSitzungAsync(idHash, mitVermerk: false, ct);

    private async Task<AngemeldeterBenutzer?> LiesGueltigeSitzungAsync(string idHash, bool mitVermerk, CancellationToken ct)
    {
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

        var mussVermerken = mitVermerk && Sitzungsgueltigkeit.IstZuletztGesehenZuVermerken(gespeichert, jetzt);
        if (mussVermerken)
        {
            await _repository.VermerkeZuletztGesehenAsync(idHash, jetzt, ct);
        }

        return new AngemeldeterBenutzer(gespeichert.BenutzerId, gespeichert.Anmeldename, gespeichert.Kuerzel,
            gespeichert.IstSuperadmin, idHash, gespeichert.MussPasswortAendern, gespeichert.PersonId, Zugangsart.Sitzung);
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
