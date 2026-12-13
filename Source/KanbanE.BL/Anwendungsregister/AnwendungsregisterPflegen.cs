using KanbanE.BL.Benutzer;
using Serilog;

namespace KanbanE.BL.Anwendungsregister;

public sealed class AnwendungsregisterPflegen(AnwendungRepository repository, TimeProvider uhr, ILogger protokoll)
{
    public Task<AnwendungspflegeErgebnis> AnlegenAsync(AngemeldeterBenutzer benutzer, string kuerzel,
        string name, string? repositorytext, CancellationToken ct = default) =>
        SpeichernAsync(benutzer, kuerzel, name, repositorytext, repository.AnlegenAsync,
            "anwendung.angelegt kuerzel={Kuerzel} benutzerId={BenutzerId}", ct);

    public Task<AnwendungspflegeErgebnis> AendernAsync(AngemeldeterBenutzer benutzer, string kuerzel,
        string name, string? repositorytext, CancellationToken ct = default) =>
        SpeichernAsync(benutzer, kuerzel, name, repositorytext, repository.AendernAsync,
            "anwendung.geaendert kuerzel={Kuerzel} benutzerId={BenutzerId}", ct);

    public async Task<AnwendungspflegeErgebnis> EntfernenAsync(AngemeldeterBenutzer benutzer, string kuerzel,
        CancellationToken ct = default)
    {
        var fehler = PruefePflegerechtUndKuerzel(benutzer, kuerzel);
        if (fehler is not null)
        {
            return new(null, fehler);
        }

        var entfernt = await repository.EntfernenAsync(kuerzel, ct);
        if (entfernt.Ausgang == Anwendungsausgang.Verwendet)
        {
            return new(null, "anwendung.verwendet", entfernt.Aufgaben);
        }

        if (entfernt.Ausgang == Anwendungsausgang.Gebunden)
        {
            return new(null, "anwendung.gebunden", null, entfernt.Boards, entfernt.Archiviert);
        }

        if (entfernt.Ausgang != Anwendungsausgang.Erfolg)
        {
            return Abgewiesen(entfernt.Ausgang);
        }

        protokoll.Information("anwendung.entfernt kuerzel={Kuerzel} benutzerId={BenutzerId}", kuerzel, benutzer.Id);
        return new(null, null);
    }

    private async Task<AnwendungspflegeErgebnis> SpeichernAsync(AngemeldeterBenutzer benutzer, string kuerzel,
        string name, string? repositorytext,
        Func<Anwendung, int, DateTimeOffset, CancellationToken, Task<Anwendungsausgang>> speichern,
        string protokollvorlage, CancellationToken ct)
    {
        var fehler = PruefePflegerechtUndKuerzel(benutzer, kuerzel);
        if (fehler is not null)
        {
            return new(null, fehler);
        }

        var geprueft = PruefeAngaben(kuerzel, name, repositorytext);
        if (geprueft.Anwendung is not { } anwendung)
        {
            return geprueft;
        }

        var ausgang = await speichern(anwendung, benutzer.Id, uhr.GetUtcNow(), ct);
        if (ausgang != Anwendungsausgang.Erfolg)
        {
            return Abgewiesen(ausgang);
        }

        protokoll.Information(protokollvorlage, kuerzel, benutzer.Id);
        return geprueft;
    }

    private static string? PruefePflegerechtUndKuerzel(AngemeldeterBenutzer benutzer, string kuerzel)
    {
        var darfPflegen = Instanzrecht.DarfAnwendungsregisterPflegen(benutzer);
        if (!darfPflegen)
        {
            return "recht.fehlt";
        }

        return Anwendungskuerzel.Pruefe(kuerzel);
    }

    private static AnwendungspflegeErgebnis PruefeAngaben(string kuerzel, string name, string? repositorytext)
    {
        var gueltigerName = Anwendungsname.GueltigerWert(name);
        if (gueltigerName is null)
        {
            return new(null, "anwendung.name-ungueltig");
        }

        var fehler = Repositorytext.Pruefe(repositorytext);
        if (fehler is not null)
        {
            return new(null, fehler);
        }

        return new(new Anwendung(kuerzel, gueltigerName, repositorytext), null);
    }

    private static AnwendungspflegeErgebnis Abgewiesen(Anwendungsausgang ausgang)
    {
        var fehler = ausgang switch
        {
            Anwendungsausgang.Unbekannt => "anwendung.unbekannt",
            Anwendungsausgang.KuerzelVergeben => "anwendung.kuerzel-vergeben",
            Anwendungsausgang.NameVergeben => "anwendung.name-vergeben",
            Anwendungsausgang.ZuViele => "anwendung.zu-viele",
            _ => throw new ArgumentOutOfRangeException(nameof(ausgang), ausgang, "Kein Abweisungsgrund.")
        };
        return new(null, fehler);
    }
}
