using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class AufgabeApi(Testinstanz instanz)
{
    private const string Pfad = "/api/aufgaben";

    public Task<Apiantwort> LegeAnAsync(string? cookie, string titel, string board, string[]? zustaendige = null, int? spalte = null)
    {
        var felder = new Dictionary<string, object> { ["titel"] = titel, ["board"] = board };
        if (zustaendige is not null)
        {
            felder["zustaendige"] = zustaendige;
        }

        if (spalte is int spalteId)
        {
            felder["spalte"] = spalteId;
        }

        return SendeAsync(JsonSerializer.Serialize(felder), cookie);
    }

    public Task<Apiantwort> SendeAsync(string inhalt, string? cookie, string inhaltstyp = "application/json", bool gestueckelt = false,
        string? herkunft = null, int? abbruchNachMillisekunden = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Pfad, inhalt, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt,
            AbbruchNachMillisekunden: abbruchNachMillisekunden));
}
