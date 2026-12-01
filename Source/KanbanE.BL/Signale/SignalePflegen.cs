using KanbanE.BL.Benutzer;
using Serilog;

namespace KanbanE.BL.Signale;

public sealed class SignalePflegen(SignalRepository repository, TimeProvider uhr, ILogger protokoll)
{
    public const string KeinRecht = "recht.fehlt";

    public async Task<SignalPflegeergebnis> AnlegenAsync(AngemeldeterBenutzer benutzer, string schluessel, string bezeichnung,
        string farbe, CancellationToken ct = default)
    {
        if (!Instanzrecht.DarfSignalePflegen(benutzer))
        {
            return new(null, KeinRecht);
        }

        var fehler = Signalschluessel.Pruefe(schluessel);
        if (fehler is not null)
        {
            return new(null, fehler);
        }

        var geprueft = PruefeSignal(schluessel, bezeichnung, farbe);
        if (geprueft.Signal is not { } signal)
        {
            return geprueft;
        }

        var ausgang = await repository.AnlegenAsync(signal, benutzer.Id, uhr.GetUtcNow(), ct);
        if (ausgang != SignalAusgang.Erfolg)
        {
            return Abgewiesen(ausgang);
        }

        protokoll.Information("signal.angelegt schluessel={Schluessel} benutzerId={BenutzerId}", schluessel, benutzer.Id);
        return geprueft;
    }

    public async Task<SignalPflegeergebnis> AendernAsync(AngemeldeterBenutzer benutzer, string schluessel, string bezeichnung,
        string farbe, CancellationToken ct = default)
    {
        var fehler = PruefeAenderbaresSignal(benutzer, schluessel);
        if (fehler is not null)
        {
            return new(null, fehler);
        }

        var geprueft = PruefeSignal(schluessel, bezeichnung, farbe);
        if (geprueft.Signal is not { } signal)
        {
            return geprueft;
        }

        var ausgang = await repository.AendernAsync(signal, benutzer.Id, uhr.GetUtcNow(), ct);
        if (ausgang != SignalAusgang.Erfolg)
        {
            return Abgewiesen(ausgang);
        }

        protokoll.Information("signal.geaendert schluessel={Schluessel} benutzerId={BenutzerId}", schluessel, benutzer.Id);
        return geprueft;
    }

    public async Task<SignalPflegeergebnis> EntfernenAsync(AngemeldeterBenutzer benutzer, string schluessel, CancellationToken ct = default)
    {
        var fehler = PruefeAenderbaresSignal(benutzer, schluessel);
        if (fehler is not null)
        {
            return new(null, fehler);
        }

        var ausgang = await repository.EntfernenAsync(schluessel, ct);
        if (ausgang != SignalAusgang.Erfolg)
        {
            return Abgewiesen(ausgang);
        }

        protokoll.Information("signal.entfernt schluessel={Schluessel} benutzerId={BenutzerId}", schluessel, benutzer.Id);
        return new(null, null);
    }

    private static string? PruefeAenderbaresSignal(AngemeldeterBenutzer benutzer, string schluessel)
    {
        if (!Instanzrecht.DarfSignalePflegen(benutzer))
        {
            return KeinRecht;
        }

        if (schluessel == Signalschluessel.Faellig)
        {
            return "signal.eingebaut";
        }

        return Signalschluessel.PruefeForm(schluessel);
    }

    private static SignalPflegeergebnis PruefeSignal(string schluessel, string bezeichnung, string farbe)
    {
        var getrimmt = Signalbezeichnung.GueltigerWert(bezeichnung);
        if (getrimmt is null)
        {
            return new(null, "signal.bezeichnung-ungueltig");
        }

        if (!Signalfarbe.IstGueltig(farbe))
        {
            return new(null, "signal.farbe-ungueltig");
        }

        return new(new Signal(schluessel, getrimmt, farbe), null);
    }

    private static SignalPflegeergebnis Abgewiesen(SignalAusgang ausgang)
    {
        var fehler = ausgang switch
        {
            SignalAusgang.Unbekannt => "signal.unbekannt",
            SignalAusgang.SchluesselVergeben => "signal.schluessel-vergeben",
            SignalAusgang.BezeichnungVergeben => "signal.bezeichnung-vergeben",
            SignalAusgang.ZuViele => "signal.zu-viele",
            _ => throw new ArgumentOutOfRangeException(nameof(ausgang), ausgang, "Kein Abweisungsgrund.")
        };
        return new(null, fehler);
    }
}

public sealed record SignalPflegeergebnis(Signal? Signal, string? Fehlercode);
