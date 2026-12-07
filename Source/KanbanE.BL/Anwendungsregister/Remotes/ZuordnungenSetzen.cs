using KanbanE.BL.Benutzer;
using Serilog;

namespace KanbanE.BL.Anwendungsregister.Remotes;

public sealed class ZuordnungenSetzen(ZuordnungRepository repository, ILogger protokoll)
{
    // Recht → Kürzel → Regeln der ganzen Liste (rein, ohne Datenbank) → eine Transaktion. Protokoll: Kürzel und Anzahl, nie Pfad oder Basis.
    public async Task<Zuordnungsergebnis> SetzeAsync(AngemeldeterBenutzer benutzer, string kuerzel, IReadOnlyList<Zuordnungseingabe> liste,
        CancellationToken ct = default)
    {
        var darfPflegen = Instanzrecht.DarfRemotesPflegen(benutzer);
        if (!darfPflegen)
        {
            return new(null, "recht.fehlt");
        }

        var fehler = Anwendungskuerzel.Pruefe(kuerzel) ?? Zuordnungsliste.Pruefe(liste);
        if (fehler is not null)
        {
            return Abgewiesen(fehler);
        }

        var stand = await repository.SetzeAsync(kuerzel, liste, ct);
        if (stand.Ausgang == Zuordnungsausgang.AnwendungUnbekannt)
        {
            return Abgewiesen("anwendung.unbekannt");
        }

        if (stand.Ausgang == Zuordnungsausgang.RemoteUnbekannt)
        {
            return Abgewiesen(Zuordnungsliste.RemoteUnbekannt);
        }

        if (stand.Ausgang == Zuordnungsausgang.RemoteGeaendert)
        {
            return Abgewiesen(Zuordnungsliste.RemoteGeaendert);
        }

        protokoll.Information("anwendung.remotes-gesetzt kuerzel={Kuerzel} anzahl={Anzahl} benutzerId={BenutzerId}", kuerzel, liste.Count, benutzer.Id);
        return new(stand.Anwendung, null);
    }

    // Die Abweisung protokolliert der Weg mit seinem Grund (wie bei den anderen Wegen des Registers); hier steht nur der Erfolg.
    private static Zuordnungsergebnis Abgewiesen(string fehler) => new(null, fehler);
}
