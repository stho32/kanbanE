using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class ApiKeyApi(Testinstanz instanz)
{
    private const string Keys = "/api/wer/keys";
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

    public Task<Apiantwort> FrageWerAsync(string? autorisierung = null, string? cookie = null, string zusatz = "") =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Wer + zusatz, Cookie: cookie,
            Autorisierung: autorisierung, KoerperbytesLesen: true));

    public IEnumerable<Task<Apiantwort>> RufeSitzungswegeAsync(string autorisierung, string adminAutorisierung)
    {
        yield return instanz.SendeAsync(new Apianfrage(HttpMethod.Put, "/api/wer/passwort", "{", Json, Autorisierung: autorisierung));
        yield return instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/boards/probe/benutzt", "{", Json, Autorisierung: autorisierung));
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
