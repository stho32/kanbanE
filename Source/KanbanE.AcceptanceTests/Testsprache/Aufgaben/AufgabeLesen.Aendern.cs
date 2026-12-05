using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine der Testfälle „Beschreibung über die API ändern“ (R00043 K8–K10, B0499) in der Testwelt aus R00042.
internal sealed partial class AufgabeLesen
{
    public const string Pfadanfang = "/api/aufgaben/";

    public Task<Apiantwort> WennBeschreibungGespeichertWirdAsync(string? cookie, Guid aufgabe, string? beschreibung, int? version = null) =>
        WennGeaendertWirdAsync(cookie, aufgabe.ToString(), Koerper(beschreibung, version));

    public Task<Apiantwort> WennGeaendertWirdAsync(string? cookie, string kennung, string inhalt, string inhaltstyp = "application/json",
        string? autorisierung = null, string? herkunft = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null,
        bool gestueckelt = false) =>
        _welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Patch, Pfadanfang + kennung, inhalt, inhaltstyp, cookie, herkunft,
            Gestueckelt: gestueckelt, Autorisierung: autorisierung, KoerperbytesLesen: true, Zusatzkoepfe: zusatzkoepfe));

    public Task<string?> WennNurDerKopfAngekuendigtWirdAsync(string cookie, Guid aufgabe, int inhaltslaenge) =>
        _welt.Instanz.SendeNurKopfAsync(Pfadanfang + aufgabe, cookie, inhaltslaenge, "PATCH");

    public Task<string?> WennEinUnendlicherChunkKommtAsync(string cookie, Guid aufgabe) =>
        _welt.Instanz.SendeOffenenChunkAsync(Pfadanfang + aufgabe, cookie, new string(' ', 256 * 1024 + 1), "PATCH");

    public Task<string> BestandVonAsync(Guid aufgabe) => Beschreibungsbestand.BestandAsync(_welt.Testdatenbank, aufgabe);

    public Task<string> HistorieVonAsync(Guid aufgabe) => Beschreibungsbestand.HistorieAsync(_welt.Testdatenbank, aufgabe);

    public Task LiesStromAsync(string cookie, string board, Func<Func<Task<Stromrahmen?>>, Task> pruefe, string? letzteId = null) =>
        _welt.Instanz.LiesStromrahmenAsync($"/api/ereignisse?board={board}", cookie, pruefe, 20, letzteId);

    public async Task<IReadOnlyList<Protokollzeile>> AenderungszeilenAsync(int erfolgreiche)
    {
        await _welt.ProtokollEnthaeltAsync(_ => Aenderungszeilen().Count(zeile => zeile.Ereignis == "aufgabe.geaendert") >= erfolgreiche);
        return Aenderungszeilen();
    }

    private IReadOnlyList<Protokollzeile> Aenderungszeilen() =>
        _welt.Konsolenprotokoll().Where(zeile => zeile.Ereignis.StartsWith("aufgabe.geaendert", StringComparison.Ordinal)
            || zeile.Ereignis.StartsWith("aufgabe.aendern", StringComparison.Ordinal)).ToList();

    public static string Koerper(string? beschreibung, int? version)
    {
        var felder = new Dictionary<string, object?>();
        if (beschreibung is not null)
        {
            felder["beschreibung"] = beschreibung;
        }

        if (version is int stand)
        {
            felder["version"] = stand;
        }

        return JsonSerializer.Serialize(felder);
    }

    public static JsonElement DannIstGespeichert(Apiantwort antwort, string beschreibung, int version)
    {
        var aufgabe = DannIstGelesen(antwort);
        Assert.That(aufgabe.GetProperty("beschreibung").GetString(), Is.EqualTo(beschreibung));
        Assert.That(aufgabe.GetProperty("version").GetInt32(), Is.EqualTo(version));
        return aufgabe;
    }
}
