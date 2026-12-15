using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine der Testfälle „viele Aufgaben in einem Aufruf ändern“ (R00144, A00153): PATCH /api/aufgaben.
internal sealed partial class AufgabeLesen
{
    public const string Sammelpfad = "/api/aufgaben";

    public Task<Apiantwort> WennSammelGesendetWirdAsync(string? cookie, string inhalt, string? inhaltstyp = "application/json", string? autorisierung = null,
        string? herkunft = null, bool gestueckelt = false, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null, bool http2 = false) =>
        _welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Patch, Sammelpfad, inhalt, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt, Autorisierung: autorisierung,
            KoerperbytesLesen: true, Zusatzkoepfe: zusatzkoepfe, Http2: http2));

    public Task<Apiantwort> WennSammelBytesGesendetWirdAsync(string? cookie, byte[] inhalt, bool gestueckelt = false) =>
        _welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Patch, Sammelpfad, null, "application/json", cookie, Gestueckelt: gestueckelt, KoerperbytesLesen: true,
            Inhaltsbytes: inhalt));

    public static string Sammelkoerper(params (Guid Aufgabe, string Felder)[] eintraege) =>
        "{\"aenderungen\":[" + string.Join(',', eintraege.Select(eintrag => eintrag.Felder.Length == 0
            ? $"{{\"aufgabe\":\"{eintrag.Aufgabe}\"}}"
            : $"{{\"aufgabe\":\"{eintrag.Aufgabe}\",{eintrag.Felder}}}")) + "]}";

    public Task<Apiantwort> WennMitMethodeAufDenSammelpfadGerufenWirdAsync(HttpMethod methode, string? cookie, string? inhalt, string ziel = Sammelpfad,
        IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null) =>
        _welt.Instanz.SendeAsync(new Apianfrage(methode, ziel, inhalt, inhalt is null ? null : "application/json", cookie, KoerperbytesLesen: true, Zusatzkoepfe: zusatzkoepfe));

    public Task<Apiantwort> WennSammelBytesMitKoepfenGesendetWirdAsync(string? cookie, byte[] inhalt, IReadOnlyList<KeyValuePair<string, string>> zusatzkoepfe) =>
        _welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Patch, Sammelpfad, null, "application/json", cookie, KoerperbytesLesen: true, Inhaltsbytes: inhalt, Zusatzkoepfe: zusatzkoepfe));

    // Das Request-Target geht Byte für Byte hinaus (kein Auflösen von Punktsegmenten durch den Client).
    public Task<Rohantwort> WennSammelRohGesendetWirdAsync(string ziel, string cookie, string rumpf, bool ohneCookie = false) =>
        _welt.Instanz.SendeRohMitMethodeAsync("PATCH", ziel, ohneCookie ? ["Content-Type: application/json"] : [$"Cookie: {cookie}", "Content-Type: application/json"], rumpf);

    public Task<Apiantwort> WennDieEndpunkteGelesenWerdenAsync(string abfrage = "") =>
        _welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/endpunkte" + abfrage, KoerperbytesLesen: true));

    public Testinstanz Instanz => _welt.Instanz;
}
