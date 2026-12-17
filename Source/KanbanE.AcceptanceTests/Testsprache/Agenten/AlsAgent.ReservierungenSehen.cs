using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Agenten;

// R00165 (I0074, F0151): die Liste der Reservierungen eines Boards und das Schloss an der Karte über das echte Programm; mit Sitzung (cookie) oder mit Key (bearer).
internal sealed partial class AlsAgent
{
    public Task<Apiantwort> LiesReservierungenAsync(string slug, string? bearer, string? cookie, string abfrage = "") =>
        _keys.RufeAsync("GET", $"/api/boards/{slug}/reservierungen{(abfrage.Length > 0 ? "?" + abfrage : string.Empty)}", bearer, cookie);

    public static JsonElement ErfolgsKoerper(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return JsonDocument.Parse(antwort.Inhalt).RootElement.Clone();
    }

    public async Task<JsonElement> LiesBoardAsync(string slug, string? bearer, string? cookie)
    {
        var antwort = await _keys.RufeAsync("GET", $"/api/boards/{slug}", bearer, cookie);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return JsonDocument.Parse(antwort.Inhalt).RootElement.Clone();
    }
}
