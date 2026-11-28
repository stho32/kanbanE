using KanbanE.BL.Benutzer.Bremse;

namespace KanbanE.BL.Benutzer.Anmelden;

public sealed class Anmeldung
{
    private readonly IBenutzerRepository _repository;
    private readonly IPasswortverfahren _passwort;
    private readonly Passworthash _scheinhash;
    private readonly IZufall _zufall;
    private readonly TimeProvider _uhr;
    private readonly Fehlversuchsbremse _bremse;
    private readonly Pruefplatz.Pruefplatz _pruefplatz;

    public Anmeldung(
        IBenutzerRepository repository,
        IPasswortverfahren passwort,
        Passworthash scheinhash,
        IZufall zufall,
        TimeProvider uhr,
        Fehlversuchsbremse bremse,
        Pruefplatz.Pruefplatz pruefplatz)
    {
        _bremse = bremse;
        _pruefplatz = pruefplatz;
        _repository = repository;
        _passwort = passwort;
        _scheinhash = scheinhash;
        _zufall = zufall;
        _uhr = uhr;
    }

    public async Task<Anmeldeergebnis> AnmeldenAsync(string anmeldename, string passwort, string? alterWert, CancellationToken ct = default)
    {
        var kandidat = await _repository.LiesAnmeldekandidatAsync(anmeldename, ct);
        var entscheid = _bremse.Buche(Zaehlschluessel.Aus(kandidat, anmeldename));
        if (entscheid.IstGesperrt)
        {
            return Anmeldeergebnis.Gesperrt(entscheid.Wartezeit!.Value);
        }

        var buchung = entscheid.Buchung!;
        var platz = await BelegeEinenPlatzOderNimmZurueckAsync(buchung, ct);
        if (platz is null)
        {
            return Anmeldeergebnis.Ueberlastet();
        }

        var geprueft = await PruefeUnterDemPlatzAsync(platz, kandidat, passwort, ct);
        if (kandidat is null || geprueft is null)
        {
            return Anmeldeergebnis.Fehlgeschlagen(BeschreibeBegonneneWartezeit(buchung));
        }

        var sitzung = Sitzungswert.StelleAus(_zufall.Bytes(Sitzungswert.ZufallInByte), _uhr.GetUtcNow());
        var istAngelegt = await _repository.TauscheSitzungAsync(kandidat.Id, geprueft, sitzung, IdHashDesAltenWerts(alterWert), ct);
        if (!istAngelegt)
        {
            return Anmeldeergebnis.Fehlgeschlagen(BeschreibeBegonneneWartezeit(buchung));
        }

        buchung.Erfolg();
        return Anmeldeergebnis.Angemeldet(sitzung, kandidat.Anmeldename);
    }

    private async Task<IDisposable?> BelegeEinenPlatzOderNimmZurueckAsync(Buchung buchung, CancellationToken ct)
    {
        try
        {
            var platz = await _pruefplatz.BelegeAsync(ct);
            if (platz is null)
            {
                buchung.Zuruecknehmen();
            }

            return platz;
        }
        catch
        {
            buchung.Zuruecknehmen();
            throw;
        }
    }

    private async Task<Passworthash?> PruefeUnterDemPlatzAsync(IDisposable platz, Anmeldekandidat? kandidat, string passwort, CancellationToken ct)
    {
        using (platz)
        {
            var passwortStimmt = PruefeGenauEinenHash(kandidat, passwort);
            if (kandidat is null || !passwortStimmt)
            {
                return null;
            }

            return await HasheNeuBeiVeraltetenRundenAsync(kandidat, passwort, ct);
        }
    }

    private static BegonneneWartezeit? BeschreibeBegonneneWartezeit(Buchung buchung)
    {
        var wartezeit = buchung.WartezeitNachFehlversuch;
        if (wartezeit is null)
        {
            return null;
        }

        return new BegonneneWartezeit(buchung.Fehlversuche, wartezeit.Value);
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
