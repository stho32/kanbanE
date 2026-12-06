using KanbanE.BL.Benutzer;
using Serilog;

namespace KanbanE.BL.Anwendungsregister.Remotes;

public sealed class RemoteregisterPflegen(GitRemoteRepository repository, TimeProvider uhr, ILogger protokoll)
{
    private const string KeinRecht = "recht.fehlt";

    public async Task<Remotepflegeergebnis> AnlegenAsync(AngemeldeterBenutzer benutzer, string kuerzel, string name, string basis,
        CancellationToken ct = default)
    {
        var geprueft = PruefeRechtUndAngaben(benutzer, kuerzel, name, basis);
        if (geprueft.Remote is not { } remote)
        {
            return geprueft;
        }

        var ausgang = await repository.AnlegenAsync(remote, benutzer.Id, uhr.GetUtcNow(), ct);
        return Ergebnis(ausgang, remote, basis, "remote.angelegt kuerzel={Kuerzel} benutzerId={BenutzerId}", benutzer);
    }

    public async Task<Remotepflegeergebnis> AendernAsync(AngemeldeterBenutzer benutzer, string bisher, string kuerzel, string name,
        string basis, CancellationToken ct = default)
    {
        var darfPflegen = Instanzrecht.DarfRemotesPflegen(benutzer);
        if (!darfPflegen)
        {
            return new(null, KeinRecht);
        }

        var bisherigerFehler = Remotekuerzel.Pruefe(bisher);
        if (bisherigerFehler is not null)
        {
            return Abgewiesen(bisherigerFehler, basis);
        }

        var geprueft = PruefeRechtUndAngaben(benutzer, kuerzel, name, basis);
        if (geprueft.Remote is not { } remote)
        {
            return geprueft;
        }

        var ausgang = await repository.AendernAsync(bisher, remote, benutzer.Id, uhr.GetUtcNow(), ct);
        return Ergebnis(ausgang, remote, basis, "remote.geaendert kuerzel={Kuerzel} benutzerId={BenutzerId}", benutzer);
    }

    public async Task<Remotepflegeergebnis> EntfernenAsync(AngemeldeterBenutzer benutzer, string kuerzel, CancellationToken ct = default)
    {
        var darfPflegen = Instanzrecht.DarfRemotesPflegen(benutzer);
        if (!darfPflegen)
        {
            return new(null, KeinRecht);
        }

        var fehler = Remotekuerzel.Pruefe(kuerzel);
        if (fehler is not null)
        {
            return Abgewiesen(fehler, null);
        }

        var entfernt = await repository.EntfernenAsync(kuerzel, ct);
        if (entfernt.Ausgang == Remoteausgang.Verwendet)
        {
            protokoll.Information("remote.abgewiesen grund={Grund}", "remote.verwendet");
            return new(null, "remote.verwendet", entfernt.Anwendungen);
        }

        if (entfernt.Ausgang != Remoteausgang.Erfolg)
        {
            return Abgewiesen(FehlercodeVon(entfernt.Ausgang), null);
        }

        protokoll.Information("remote.entfernt kuerzel={Kuerzel} benutzerId={BenutzerId}", kuerzel, benutzer.Id);
        return new(null, null);
    }

    private Remotepflegeergebnis PruefeRechtUndAngaben(AngemeldeterBenutzer benutzer, string kuerzel, string name, string basis)
    {
        var darfPflegen = Instanzrecht.DarfRemotesPflegen(benutzer);
        if (!darfPflegen)
        {
            return new(null, KeinRecht);
        }

        var kuerzelfehler = Remotekuerzel.Pruefe(kuerzel);
        if (kuerzelfehler is not null)
        {
            return Abgewiesen(kuerzelfehler, basis);
        }

        var gueltigerName = Remotename.GueltigerWert(name);
        if (gueltigerName is null)
        {
            return Abgewiesen(Remotename.Ungueltig, basis);
        }

        var basisfehler = Remotebasis.Pruefe(basis);
        if (basisfehler is not null)
        {
            return Abgewiesen(basisfehler, basis);
        }

        return new(new GitRemoteeingabe(kuerzel, gueltigerName, basis), null);
    }

    private Remotepflegeergebnis Ergebnis(Remoteausgang ausgang, GitRemoteeingabe remote, string basis, string erfolgsvorlage,
        AngemeldeterBenutzer benutzer)
    {
        if (ausgang != Remoteausgang.Erfolg)
        {
            return Abgewiesen(FehlercodeVon(ausgang), basis);
        }

        protokoll.Information(erfolgsvorlage, remote.Kuerzel, benutzer.Id);
        return new(remote, null);
    }

    // Ins Protokoll gehört nur der Grund und die Länge der Basis, nie ihr Wert: ein abgewiesener Wert könnte ein Geheimnis sein (ADR-0050).
    private Remotepflegeergebnis Abgewiesen(string fehler, string? basis)
    {
        if (basis is null)
        {
            protokoll.Information("remote.abgewiesen grund={Grund}", fehler);
        }
        else
        {
            protokoll.Information("remote.abgewiesen grund={Grund} laenge={Laenge}", fehler, basis.Length);
        }

        return new(null, fehler);
    }

    private static string FehlercodeVon(Remoteausgang ausgang) => ausgang switch
    {
        Remoteausgang.Unbekannt => "remote.unbekannt",
        Remoteausgang.KuerzelVergeben => "remote.kuerzel-vergeben",
        Remoteausgang.NameVergeben => "remote.name-vergeben",
        Remoteausgang.ZuViele => "remote.zu-viele",
        _ => throw new ArgumentOutOfRangeException(nameof(ausgang), ausgang, "Kein Abweisungsgrund.")
    };
}
