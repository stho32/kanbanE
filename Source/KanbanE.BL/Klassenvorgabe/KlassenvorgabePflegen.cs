using KanbanE.BL.Benutzer;
using Serilog;

namespace KanbanE.BL.Klassenvorgabe;

public sealed class KlassenvorgabePflegen
{
    private readonly KlassenRepository _repository;
    private readonly TimeProvider _uhr;
    private readonly ILogger _protokoll;
    private readonly Klassenthemen _themen;

    public KlassenvorgabePflegen(KlassenRepository repository, TimeProvider uhr, ILogger protokoll)
        : this(repository, uhr, protokoll, Klassenthemen.Instanz) { }

    internal KlassenvorgabePflegen(KlassenRepository repository, TimeProvider uhr, ILogger protokoll, Klassenthemen themen)
    {
        _repository = repository;
        _uhr = uhr;
        _protokoll = protokoll;
        _themen = themen;
    }

    public Task<Klassenpflegeergebnis> AnlegenAsync(AngemeldeterBenutzer benutzer, string schluessel, string bezeichnung,
        string farbe, CancellationToken ct = default) => SpeichernAsync(benutzer, schluessel, bezeichnung, farbe,
        _repository.AnlegenAsync, "klasse.angelegt schluessel={Schluessel} benutzerId={BenutzerId}", ct);

    public Task<Klassenpflegeergebnis> AendernAsync(AngemeldeterBenutzer benutzer, string schluessel, string bezeichnung,
        string farbe, CancellationToken ct = default) => SpeichernAsync(benutzer, schluessel, bezeichnung, farbe,
        _repository.AendernAsync, "klasse.geaendert schluessel={Schluessel} benutzerId={BenutzerId}", ct);

    public async Task<Klassenpflegeergebnis> EntfernenAsync(AngemeldeterBenutzer benutzer, string schluessel,
        CancellationToken ct = default)
    {
        var fehler = PruefePflegerechtUndSchluessel(benutzer, schluessel);
        if (fehler is not null)
        {
            return new(null, fehler);
        }

        var ausgang = await _repository.EntfernenAsync(schluessel, ct);
        if (ausgang != Klassenausgang.Erfolg)
        {
            return Abgewiesen(ausgang);
        }

        _protokoll.Information("klasse.entfernt schluessel={Schluessel} benutzerId={BenutzerId}", schluessel, benutzer.Id);
        return new(null, null);
    }

    private async Task<Klassenpflegeergebnis> SpeichernAsync(AngemeldeterBenutzer benutzer, string schluessel,
        string bezeichnung, string farbe, Func<Klasse, int, DateTimeOffset, CancellationToken, Task<Klassenausgang>> speichern,
        string protokollvorlage, CancellationToken ct)
    {
        var fehler = PruefePflegerechtUndSchluessel(benutzer, schluessel);
        if (fehler is not null)
        {
            return new(null, fehler);
        }

        var geprueft = PruefeKlasse(schluessel, bezeichnung, farbe);
        if (geprueft.Klasse is not { } klasse)
        {
            return geprueft;
        }

        var ausgang = await speichern(klasse, benutzer.Id, _uhr.GetUtcNow(), ct);
        if (ausgang != Klassenausgang.Erfolg)
        {
            return Abgewiesen(ausgang);
        }

        _protokoll.Information(protokollvorlage, schluessel, benutzer.Id);
        return geprueft;
    }

    private static string? PruefePflegerechtUndSchluessel(AngemeldeterBenutzer benutzer, string schluessel)
    {
        var darfPflegen = Instanzrecht.DarfKlassenvorgabePflegen(benutzer);
        if (!darfPflegen)
        {
            return "recht.fehlt";
        }

        return Klassenschluessel.Pruefe(schluessel);
    }

    private Klassenpflegeergebnis PruefeKlasse(string schluessel, string bezeichnung, string farbe)
    {
        var getrimmt = Klassenbezeichnung.GueltigerWert(bezeichnung);
        if (getrimmt is null)
        {
            return new(null, "klasse.bezeichnung-ungueltig");
        }

        var gepruefteFarbe = Klassenfarbe.Pruefe(farbe, _themen);
        if (gepruefteFarbe.Wert is not { } farbwert)
        {
            return new(null, gepruefteFarbe.Fehlercode);
        }

        return new(new Klasse(schluessel, getrimmt, farbwert), null);
    }

    private static Klassenpflegeergebnis Abgewiesen(Klassenausgang ausgang)
    {
        var fehler = ausgang switch
        {
            Klassenausgang.Unbekannt => "klasse.unbekannt",
            Klassenausgang.SchluesselVergeben => "klasse.schluessel-vergeben",
            Klassenausgang.BezeichnungVergeben => "klasse.bezeichnung-vergeben",
            Klassenausgang.ZuViele => "klasse.zu-viele",
            Klassenausgang.Erschoepft => "klasse.schluessel-erschoepft",
            _ => throw new ArgumentOutOfRangeException(nameof(ausgang), ausgang, "Kein Abweisungsgrund.")
        };
        return new(null, fehler);
    }
}
