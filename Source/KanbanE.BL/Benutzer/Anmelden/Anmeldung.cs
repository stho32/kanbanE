namespace KanbanE.BL.Benutzer.Anmelden;

public sealed class Anmeldung
{
    private readonly IBenutzerRepository _repository;
    private readonly IPasswortverfahren _passwort;
    private readonly Passworthash _scheinhash;
    private readonly IZufall _zufall;
    private readonly TimeProvider _uhr;

    public Anmeldung(IBenutzerRepository repository, IPasswortverfahren passwort, Passworthash scheinhash, IZufall zufall, TimeProvider uhr)
    {
        _repository = repository;
        _passwort = passwort;
        _scheinhash = scheinhash;
        _zufall = zufall;
        _uhr = uhr;
    }

    public async Task<Anmeldeergebnis> AnmeldenAsync(string anmeldename, string passwort, string? alterWert, CancellationToken ct = default)
    {
        var kandidat = await _repository.LiesAnmeldekandidatAsync(anmeldename, ct);
        var passwortStimmt = PruefeGenauEinenHash(kandidat, passwort);
        if (kandidat is null || !passwortStimmt)
        {
            return Anmeldeergebnis.Fehlgeschlagen;
        }

        var geprueft = await HasheNeuBeiVeraltetenRundenAsync(kandidat, passwort, ct);
        var sitzung = Sitzungswert.StelleAus(_zufall.Bytes(Sitzungswert.ZufallInByte), _uhr.GetUtcNow());
        var istAngelegt = await _repository.TauscheSitzungAsync(kandidat.Id, geprueft, sitzung, IdHashDesAltenWerts(alterWert), ct);
        if (!istAngelegt)
        {
            return Anmeldeergebnis.Fehlgeschlagen;
        }

        return new Anmeldeergebnis(sitzung, kandidat.Anmeldename);
    }

    private bool PruefeGenauEinenHash(Anmeldekandidat? kandidat, string passwort)
    {
        var hash = _scheinhash;
        if (kandidat is not null)
        {
            hash = kandidat.Hash;
        }

        return _passwort.Stimmt(hash, passwort);
    }

    private async Task<Passworthash> HasheNeuBeiVeraltetenRundenAsync(Anmeldekandidat kandidat, string passwort, CancellationToken ct)
    {
        var brauchtNeuHash = _passwort.BrauchtNeuHash(kandidat.Hash);
        if (!brauchtNeuHash)
        {
            return kandidat.Hash;
        }

        var neu = _passwort.Hashe(passwort);
        var istErsetzt = await _repository.ErsetzePasswortHashAsync(kandidat.Id, kandidat.Hash, neu, ct);
        if (!istErsetzt)
        {
            return kandidat.Hash;
        }

        return neu;
    }

    private static string? IdHashDesAltenWerts(string? alterWert)
    {
        var kommtOhneAltenWert = string.IsNullOrEmpty(alterWert);
        if (kommtOhneAltenWert)
        {
            return null;
        }

        return Sitzungswert.IdHashVon(alterWert!);
    }
}
