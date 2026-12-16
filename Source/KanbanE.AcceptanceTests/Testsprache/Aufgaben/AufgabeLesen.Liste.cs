using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine der Testfälle „mehrere Aufgaben aus einer Liste anlegen“ (R00171, A00182): POST /api/aufgaben/mehrere.
internal sealed partial class AufgabeLesen
{
    public const string Listenpfad = "/api/aufgaben/mehrere";

    public Task<Apiantwort> WennEineListeGesendetWirdAsync(string? cookie, string inhalt, string? inhaltstyp = "application/json", string? autorisierung = null,
        string? herkunft = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null, string ziel = Listenpfad, HttpMethod? methode = null) =>
        _welt.Instanz.SendeAsync(new Apianfrage(methode ?? HttpMethod.Post, ziel, inhalt, inhaltstyp, cookie, herkunft, Autorisierung: autorisierung, KoerperbytesLesen: true,
            Zusatzkoepfe: zusatzkoepfe));

    public Task<Apiantwort> WennEineAufgabeEinzelAngelegtWirdAsync(string? cookie, string titel, string board = "entwicklung", string? autorisierung = null) =>
        _welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/aufgaben", $"{{\"titel\":\"{titel}\",\"board\":\"{board}\"}}", "application/json", cookie, Autorisierung: autorisierung,
            KoerperbytesLesen: true));

    public Task<Apiantwort> WennEineAufgabeEinzelMitHerkunftAngelegtWirdAsync(string? cookie, string titel, string herkunft) =>
        _welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/aufgaben", $"{{\"titel\":\"{titel}\",\"board\":\"entwicklung\"}}", "application/json", cookie, herkunft,
            KoerperbytesLesen: true));

    public static string Liste(string board, params string[] titel) =>
        $"{{\"board\":\"{board}\",\"aufgaben\":[{string.Join(',', titel.Select(text => $"\"{text}\""))}]}}";

    public Task<int> AufgabenGesamtAsync() => Datenbankleser.LiesIntAsync(Testdatenbank, "SELECT COUNT(*) FROM dbo.Aufgabe");
}
