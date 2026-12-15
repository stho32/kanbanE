using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class AufgabeApi(Testinstanz instanz)
{
    private const string Pfad = "/api/aufgaben";

    // `felder` sind die Felder der Schnelleingabe (klasse, labels, faellig, herkunft, schnelleingabe) als anonymes Objekt; sie kommen zu den übrigen in den Rumpf.
    public Task<Apiantwort> LegeAnAsync(string? cookie, string titel, string board, string[]? zustaendige = null, int? spalte = null, object? felder = null)
    {
        var zusatz = new Dictionary<string, object> { ["titel"] = titel, ["board"] = board };
        if (zustaendige is not null)
        {
            zusatz["zustaendige"] = zustaendige;
        }

        if (spalte is int spalteId)
        {
            zusatz["spalte"] = spalteId;
        }

        if (felder is not null)
        {
            foreach (var eigenschaft in JsonSerializer.SerializeToElement(felder).EnumerateObject())
            {
                zusatz[eigenschaft.Name] = eigenschaft.Value.Clone();
            }
        }

        return SendeAsync(JsonSerializer.Serialize(zusatz), cookie);
    }

    public Task<Apiantwort> SendeAsync(string inhalt, string? cookie, string inhaltstyp = "application/json", bool gestueckelt = false,
        string? herkunft = null, int? abbruchNachMillisekunden = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Pfad, inhalt, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt,
            AbbruchNachMillisekunden: abbruchNachMillisekunden));

    public Task<Apiantwort> SendeBytesAsync(byte[] inhalt, string? cookie) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Pfad, Inhaltstyp: "application/json", Cookie: cookie, Inhaltsbytes: inhalt));

    public Task<Apiantwort> LiesAsync(string? cookie, string kennung, string? autorisierung = null, string? herkunft = null,
        string? accept = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"{Pfad}/{kennung}", Cookie: cookie, Herkunft: herkunft, Autorisierung: autorisierung,
            Accept: accept, KoerperbytesLesen: true, Zusatzkoepfe: zusatzkoepfe));

    // Die Liste: `abfrage` ist der Rest nach dem Pfad (leer oder mit „?“), unverändert wie gesendet.
    public Task<Apiantwort> LiesListeAsync(string? cookie, string abfrage, string? autorisierung = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Pfad + abfrage, Cookie: cookie, Autorisierung: autorisierung, KoerperbytesLesen: true));

    public Task<Apiantwort> RufeKennungMitMethodeAsync(HttpMethod methode, string? cookie, string kennung, string? inhalt = null) =>
        instanz.SendeAsync(new Apianfrage(methode, $"{Pfad}/{kennung}", inhalt, "application/json", cookie,
            KoerperbytesLesen: true));

    public Task<Rohantwort> LiesRohAsync(string pfad, params string[] kopfzeilen) => instanz.SendeRohAsync(pfad, kopfzeilen);

    public async Task<bool> WeistOffenenRumpfAbAsync(string cookie)
    {
        var anfang = new string(' ', 16 * 1024 + 1);
        var status = await instanz.SendeOffenenChunkAsync(Pfad, cookie, anfang);
        return status?.StartsWith("HTTP/1.1 413 ", StringComparison.Ordinal) == true;
    }
}
