using KanbanE.BL.Benutzer;
using Serilog;

namespace KanbanE.BL.Anwendungsregister.Kuerzelwechsel;

public sealed class AnwendungskuerzelAendern(string verbindungszeichenfolge, TimeProvider uhr, ILogger protokoll)
{
    private readonly AnwendungskuerzelRepository _repository = new(verbindungszeichenfolge);

    // Für Wettlaufproben: die Haken des Repositorys (vor der Registersperre, vor dem Schreiben).
    internal AnwendungskuerzelAendern(string verbindungszeichenfolge, TimeProvider uhr, ILogger protokoll,
        Func<CancellationToken, Task>? vorDemSchreiben, Func<CancellationToken, Task>? vorDerRegistersperre)
        : this(verbindungszeichenfolge, uhr, protokoll)
    {
        _repository = new AnwendungskuerzelRepository(verbindungszeichenfolge, vorDemSchreiben, vorDerRegistersperre);
    }

    // Der Stand benennt die Anwendung, nicht ihr Kürzel: eine entfernte und unter demselben Kürzel neu angelegte Anwendung hat einen anderen.
    public static string StandVon(int anwendungId) => $"\"anwendung-{anwendungId}\"";

    public Task<AnwendungskuerzelErgebnis> LiesFolgenAsync(AngemeldeterBenutzer benutzer, string kuerzel, string neu, CancellationToken ct) =>
        MitGeprueftemZielAsync(benutzer, kuerzel, neu, null, async ziel =>
            new AnwendungskuerzelErgebnis.Gezaehlt(await _repository.ZaehleFolgenAsync(ziel, ct), StandVon(ziel.Id)), ct);

    // erwarteterStand: der Stand aus der Warnung; null heißt, der Aufrufer bindet die Bestätigung nicht an eine Anwendung.
    public Task<AnwendungskuerzelErgebnis> AendereAsync(AngemeldeterBenutzer benutzer, string kuerzel, string neu, bool bestaetigt,
        string? erwarteterStand, CancellationToken ct) =>
        MitGeprueftemZielAsync(benutzer, kuerzel, neu, erwarteterStand,
            ziel => WechsleBestaetigtAsync(benutzer.Id, ziel, neu, bestaetigt, erwarteterStand, ct), ct);

    private async Task<AnwendungskuerzelErgebnis> MitGeprueftemZielAsync(AngemeldeterBenutzer benutzer, string kuerzel, string neu,
        string? erwarteterStand, Func<AnwendungskuerzelZiel, Task<AnwendungskuerzelErgebnis>> aktion, CancellationToken ct)
    {
        var darfKuerzelAendern = Instanzrecht.DarfKuerzelAendern(benutzer);
        if (!darfKuerzelAendern)
        {
            return new AnwendungskuerzelErgebnis.Abgewiesen("recht.fehlt");
        }

        var ziel = await LiesGueltigesZielAsync(kuerzel, ct);
        if (ziel is null)
        {
            return new AnwendungskuerzelErgebnis.Abgewiesen("anwendung.unbekannt");
        }

        var istAusgetauscht = erwarteterStand is not null && erwarteterStand != StandVon(ziel.Id);
        if (istAusgetauscht)
        {
            return new AnwendungskuerzelErgebnis.Abgewiesen("anwendung.ausgetauscht");
        }

        var fehler = await PruefeNeuesKuerzelAsync(ziel, neu, ct);
        if (fehler is not null)
        {
            return new AnwendungskuerzelErgebnis.Abgewiesen(fehler);
        }

        return await aktion(ziel);
    }

    private async Task<AnwendungskuerzelZiel?> LiesGueltigesZielAsync(string kuerzel, CancellationToken ct)
    {
        var istUnbekannt = Anwendungskuerzel.Pruefe(kuerzel) is not null;
        if (istUnbekannt)
        {
            return null;
        }

        return await _repository.LiesZielAsync(kuerzel, ct);
    }

    private async Task<string?> PruefeNeuesKuerzelAsync(AnwendungskuerzelZiel ziel, string neu, CancellationToken ct)
    {
        var fehler = Anwendungskuerzel.Pruefe(neu);
        if (fehler is not null)
        {
            return fehler;
        }

        var istUnveraendert = ziel.Anwendung.Kuerzel == neu;
        if (istUnveraendert)
        {
            return "kuerzel.unveraendert";
        }

        var istVergeben = await _repository.IstVergebenAsync(neu, ct);
        if (istVergeben)
        {
            return "anwendung.kuerzel-vergeben";
        }

        return null;
    }

    private async Task<AnwendungskuerzelErgebnis> WechsleBestaetigtAsync(int benutzerId, AnwendungskuerzelZiel ziel, string neu,
        bool bestaetigt, string? erwarteterStand, CancellationToken ct)
    {
        if (!bestaetigt)
        {
            return new AnwendungskuerzelErgebnis.Abgewiesen("kuerzel.unbestaetigt");
        }

        int? bestaetigteAnwendungId = null;
        if (erwarteterStand is not null)
        {
            bestaetigteAnwendungId = ziel.Id;
        }

        var ergebnis = await _repository.WechsleAsync(ziel, neu, benutzerId, uhr.GetUtcNow(), ct, bestaetigteAnwendungId);
        if (ergebnis is AnwendungskuerzelErgebnis.Gewechselt gewechselt)
        {
            protokoll.Information("anwendung.kuerzel-geaendert anwendungId={AnwendungId} benutzerId={BenutzerId}", gewechselt.AnwendungId, benutzerId);
        }

        return ergebnis;
    }
}
