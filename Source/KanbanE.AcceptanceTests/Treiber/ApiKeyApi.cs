using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class ApiKeyApi(Testinstanz instanz)
{
    public const string Keys = "/api/wer/keys";
    private const string Wer = "/api/wer";
    private const string Json = "application/json";

    public Task<Apiantwort> LegeAnAsync(string name, string cookie) =>
        SendeAnlageAsync(JsonSerializer.Serialize(new { name }), cookie);

    public Task<Apiantwort> SendeAnlageAsync(string inhalt, string? cookie, string typ = Json, bool gestueckelt = false,
        string? autorisierung = null, string? herkunft = null, string? abrufStelle = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Keys, inhalt, typ, cookie, herkunft, abrufStelle,
            gestueckelt, autorisierung));

    public Task<Apiantwort> ListeAsync(string cookie) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Keys, Cookie: cookie));

    public Task<Apiantwort> WiderrufeAsync(string kennung, string? cookie = null, string? autorisierung = null, string? herkunft = null,
        string? abrufStelle = null, string? inhalt = null, string? typ = null, bool gestueckelt = false) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, $"{Keys}/{kennung}", inhalt, typ, cookie, herkunft, abrufStelle, gestueckelt,
            autorisierung, KoerperbytesLesen: true));

    public Task<Apiantwort> RufeKeyPfadAsync(string methode, string pfad, string? cookie, string? autorisierung = null,
        IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null) =>
        instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, Cookie: cookie, Autorisierung: autorisierung,
            Zusatzkoepfe: zusatzkoepfe, KoerperbytesLesen: true));

    public Task<Apiantwort> FrageWerAsync(string? autorisierung = null, string? cookie = null, string zusatz = "") =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Wer + zusatz, Cookie: cookie,
            Autorisierung: autorisierung, KoerperbytesLesen: true));

    public Task<Apiantwort> EndpunktlisteAsync() => instanz.RufeAsync("/api/endpunkte");

    public Task<Apiantwort> PasswortMitKeyAsync(string autorisierung, string inhalt, string typ) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Put, "/api/wer/passwort", inhalt, typ, Autorisierung: autorisierung));

    public Task<Apiantwort> VorabanfrageAsync(string herkunft) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Options, Wer, Herkunft: herkunft,
            Zusatzkoepfe: [new("Access-Control-Request-Headers", "authorization")]));

    public Task<Apiantwort> FrageWerVonFremderHerkunftAsync(string autorisierung, string herkunft) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Wer, Herkunft: herkunft, Autorisierung: autorisierung));

    // Zwei getrennte Authorization-Zeilen auf der Leitung, optional mit Sitzungscookie.
    public Task<Rohantwort> FrageWerMitZweiAuthorizationZeilenAsync(string erster, string zweiter, string? cookie)
    {
        var kopfzeilen = new List<string> { $"Authorization: {erster}", $"Authorization: {zweiter}" };
        if (cookie is not null)
        {
            kopfzeilen.Add($"Cookie: {cookie}");
        }
        return instanz.SendeRohAsync(Wer, kopfzeilen.ToArray());
    }

    public Task<Rohantwort> FrageWerRohOhneAusweisAsync() => instanz.SendeRohAsync(Wer);

    public IEnumerable<Task<Apiantwort>> RufePfadUndMethodenvariantenAsync(string autorisierung)
    {
        yield return RufeWegAsync("PUT", "/API/WER/PASSWORT", autorisierung);
        yield return RufeWegAsync("PUT", "/api/wer/passwort/", autorisierung);
        yield return RufeWegAsync("PUT", "//api/wer/passwort", autorisierung);
        yield return RufeWegAsync("PUT", "/api/wer/./passwort", autorisierung);
        yield return RufeWegAsync("GET", Keys + "/", autorisierung);
        yield return RufeWegAsync("HEAD", Keys, autorisierung);
        yield return RufeWegAsync("GET", "/api/gibt-es-nicht", autorisierung);
        yield return instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Wer, Autorisierung: autorisierung,
            Zusatzkoepfe: [new("X-HTTP-Method-Override", "PUT")]));
    }

    public IEnumerable<Task<Apiantwort>> FrageWerAndersAsync(string key)
    {
        yield return FrageWerAsync(zusatz: "?key=" + key);
        yield return FrageWerAsync(zusatz: "?access_token=" + key);
        yield return FrageWerAsync(cookie: $"__Host-kanbanE-sitzung={key}");
        yield return instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Wer, KoerperbytesLesen: true,
            Zusatzkoepfe: [new("X-Api-Key", key)]));
        yield return instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Wer,
            JsonSerializer.Serialize(new { schluessel = key }), Json, KoerperbytesLesen: true));
    }

    public async Task PruefeSitzungswegeMitSitzungAsync(string cookie, string admin)
    {
        var aenderung = PasswortaenderungApi.Aenderung(cookie, PersonenApi.EigenesPasswort, "Geaendert-fuer-die-Key-Probe", null, null);
        Assert.That((await instanz.SendeAsync(aenderung)).Status, Is.EqualTo(204));
        var boards = new BoardApi(instanz);
        Assert.That((await boards.LegeAnAsync("Probe", cookie)).Status, Is.EqualTo(201));
        Assert.That((await boards.MerkeAsync("probe", cookie)).Status, Is.EqualTo(204));
        var archiv = new BoardarchivApi(instanz, cookie);
        await archiv.ArchiviereAsync("probe", "Probe");
        await archiv.PruefeArchiveintragAsync("probe", "Probe", 0);
        await archiv.HoleZurueckAsync("probe", "Probe");
        var signale = new SignalApi(instanz);
        Assert.That((await signale.AnlegenAsync(admin, "probe", "Probe", "blue")).Status, Is.EqualTo(201));
        Assert.That((await LegeAnAsync("Sitzungsprobe", cookie)).Status, Is.EqualTo(201));
        Assert.That((await ListeAsync(cookie)).Status, Is.EqualTo(200));
    }

    public Task<Apiantwort> RufeWegAsync(string methode, string pfad, string autorisierung)
    {
        var httpMethode = HttpMethod.Get;
        if (methode != "*")
        {
            httpMethode = new HttpMethod(methode);
        }
        return instanz.SendeAsync(new Apianfrage(httpMethode, pfad, Autorisierung: autorisierung));
    }

    public async Task PruefeAbweisungVorRumpfAsync(string autorisierung, string cookie)
    {
        var abgewiesen = await instanz.SendeErwartungVorRumpfAsync(Keys, autorisierung, null);
        Assert.That(abgewiesen, Does.StartWith("HTTP/1.1 403 "));
        var darfLesen = await instanz.SendeErwartungVorRumpfAsync(Keys, null, cookie);
        Assert.That(darfLesen, Does.StartWith("HTTP/1.1 100 "));
    }

    public async Task PruefeAnlagegroesseVorRumpfAsync(string cookie, int groesse)
    {
        var status = await instanz.SendeNurKopfAsync(Keys, cookie, groesse);
        Assert.That(status, Does.StartWith("HTTP/1.1 413 "));
    }

    public IEnumerable<Task<Apiantwort>> RufeSitzungswegeAsync(string autorisierung, string adminAutorisierung)
    {
        yield return instanz.SendeAsync(new Apianfrage(HttpMethod.Put, "/api/wer/passwort", "{", Json, Autorisierung: autorisierung));
        yield return instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/boards/probe/benutzt", "{", Json, Autorisierung: autorisierung));
        yield return RufeWegAsync("PUT", "/api/boards/probe/archivierung", autorisierung);
        yield return RufeWegAsync("DELETE", "/api/boards/probe/archivierung", adminAutorisierung);
        yield return RufeWegAsync("GET", BeschreibungApi.Archivliste, adminAutorisierung);
        yield return RufeWegAsync("GET", BeschreibungApi.Boarduebersicht, adminAutorisierung);
        yield return RufeWegAsync("GET", "/api/boards/probe/loeschfolgen", autorisierung);
        yield return RufeWegAsync("DELETE", "/api/boards/probe", adminAutorisierung);
        yield return SendeAnlageAsync("{", null, autorisierung: autorisierung);
        yield return instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Keys, Autorisierung: autorisierung));
        yield return instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, "/api/sitzung", Autorisierung: autorisierung));
        yield return instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/signale", "{", Json, Autorisierung: adminAutorisierung));
        yield return instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/benutzer", "{", Json, Autorisierung: adminAutorisierung));
    }

    public static void PruefeAbgewiesen(Apiantwort antwort, int status, string fehler)
    {
        Assert.That(antwort.Status, Is.EqualTo(status));
        Assert.That(BenutzerAnlegen.FehlercodeAus(antwort), Is.EqualTo(fehler));
        Assert.That(antwort.GesetzteCookies, Is.Empty);
    }
}
