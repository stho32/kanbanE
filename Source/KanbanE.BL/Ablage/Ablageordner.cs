using KanbanE.BL.Benutzer;
using Serilog;

namespace KanbanE.BL.Ablage;

public sealed class Ablageordner
{
    private readonly AblageRepository _repository;
    private readonly Ablagepruefung _pruefung;
    private readonly Ablagezustand _zustand;
    private readonly TimeProvider _uhr;
    private readonly SemaphoreSlim _anfragen = new(1, 1);

    public Ablageordner(string datenbank, string konfigurationsdatei, string zertifikate, string protokoll)
        : this(new AblageRepository(datenbank), GeschuetzteOrte.AmStart(konfigurationsdatei, zertifikate, protokoll),
            new Ablagedateisystem(), TimeProvider.System)
    {
    }

    internal Ablageordner(AblageRepository repository, GeschuetzteOrte orte, IAblagedateisystem system, TimeProvider uhr)
    {
        _repository = repository;
        _pruefung = new Ablagepruefung(orte, system, uhr);
        _zustand = new Ablagezustand(orte, system, uhr, Log.Logger);
        _uhr = uhr;
    }

    public Task<string?> LiesAsync(CancellationToken ct = default) => _repository.LiesAsync(ct);

    public async Task<Ablageabfrage> LiesAuskunftAsync(AngemeldeterBenutzer benutzer, CancellationToken ct = default)
    {
        if (!Instanzrecht.DarfAblageFestlegen(benutzer))
        {
            return new(Ablageabfrageausgang.RechtFehlt);
        }

        var zeilen = await _repository.LiesZeilenAsync(ct);
        if (zeilen.Aktuelle is not { } aktuelle)
        {
            return new(Ablageabfrageausgang.NichtFestgelegt);
        }

        var zustand = await _zustand.LiesAsync(aktuelle, ct);
        return new(Ablageabfrageausgang.Gelesen, new Ablageauskunft(aktuelle, zustand, zeilen.Fruehere));
    }

    public async Task<Ablagefestlegung> FestlegenAsync(AngemeldeterBenutzer benutzer, string pfad, CancellationToken ct = default)
    {
        if (!Instanzrecht.DarfAblageFestlegen(benutzer))
        {
            return new(Ablageausgang.RechtFehlt);
        }

        await _anfragen.WaitAsync(ct);
        try
        {
            return await PruefeUndVermerkeAsync(benutzer.Id, pfad, ct);
        }
        finally
        {
            _anfragen.Release();
        }
    }

    private async Task<Ablagefestlegung> PruefeUndVermerkeAsync(int benutzerId, string pfad, CancellationToken ct)
    {
        if (await LiesAsync(ct) is not null)
        {
            return new(Ablageausgang.Abgeschlossen);
        }

        var geprueft = await _pruefung.PruefeAsync(pfad, ct);
        if (geprueft.Pfad is not { } aufgeloest)
        {
            return geprueft;
        }

        var vermerkt = await _repository.VermerkeAsync(aufgeloest, benutzerId, _uhr.GetUtcNow(), ct);
        return vermerkt ? geprueft : new(Ablageausgang.Abgeschlossen);
    }
}
