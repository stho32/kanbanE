using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class FalscheMethode
{
    // Kontrollpaar: die echten Wege antworten wie bisher, sonst messen die Proben nichts.
    public async Task DannAntwortenDieEchtenWegeWieBisherAsync()
    {
        var mi = await MiAsync();
        var suche = await RufeAsync("GET", "/api/benutzer-suche?q=a", mi);
        Assert.That(suche.Status, Is.EqualTo(200), suche.Inhalt);
        var werKey = await RufeAsync("GET", "/api/wer", autorisierung: Bearer);
        Assert.That(werKey.Status, Is.EqualTo(200), werKey.Inhalt);
        Assert.That(BoardSlugs(await RufeAsync("GET", "/api/boards" + Alle, mi)), Is.EqualTo(new[] { "entwicklung" }));
        Assert.That((await RufeAsync("GET", "/api/boards/entwicklung", mi)).Status, Is.EqualTo(200));
        PruefeAbgewiesen(await RufeAsync("GET", "/api/boards/personal", mi), 404, "board.nicht-gefunden", "Board ohne Recht");
        PruefeAbgewiesen(await RufeAsync("GET", "/api/wer/keys", autorisierung: Bearer), 403, Sitzungskopf, "Sitzungsweg mit Key");
        Assert.That(BoardSlugs(await RufeAsync("GET", "/api/boards" + Alle, autorisierung: Bearer)), Is.EqualTo(new[] { "entwicklung" }), "Leseweg mit Key (I0031)");
    }

    public async Task DannIstFalscheMethodeAnBekanntemWegEin405MitAllowAsync()
    {
        var mi = await MiAsync();
        var vorher = BoardSlugs(await RufeAsync("GET", "/api/boards" + Alle, mi));

        Pruefe405(await RufeAsync("DELETE", "/api/benutzer-suche?q=a", mi), "GET", "DELETE /api/benutzer-suche");
        Pruefe405(await RufeAsync("PUT", "/api/boards", mi, inhalt: "{\"titel\":\"Probe\"}"), Allow("GET", "POST"), "PUT /api/boards");

        Assert.That(BoardSlugs(await RufeAsync("GET", "/api/boards" + Alle, mi)), Is.EqualTo(vorher), "kein Board Probe");
        Assert.That(BoardSlugs(await RufeAsync("GET", "/api/boards" + Alle, Superadmin)), Has.None.EqualTo("probe"));
    }

    public async Task DannIstFalscheMethodeMitKeyEin405StattDes403Async()
    {
        Pruefe405(await RufeAsync("PUT", "/api/boards", autorisierung: Bearer, inhalt: "{\"titel\":\"Probe\"}"), Allow("GET", "POST"), "PUT /api/boards mit Key");
        Pruefe405(await RufeAsync("DELETE", "/api/benutzer-suche", autorisierung: Bearer), "GET", "DELETE /api/benutzer-suche mit Key");
        Pruefe404(await RufeAsync("DELETE", "/api/gibt-es-nicht", autorisierung: Bearer), "unbekannter Weg mit Key");
        Assert.That(BoardSlugs(await RufeAsync("GET", "/api/boards" + Alle, Superadmin)), Has.None.EqualTo("probe"));
    }

    public async Task DannBleibtEinUnbekannterWegEin404MitKoerperAsync()
    {
        var mi = await MiAsync();
        foreach (var methode in new[] { "GET", "DELETE", "POST", "PUT" })
        {
            Pruefe404(await RufeAsync(methode, "/api/gibt-es-nicht", mi), $"{methode} /api/gibt-es-nicht");
        }
        Pruefe404(await RufeAsync("DELETE", "/api/boards/entwicklung/gibt-es-nicht", mi), "DELETE unter einem Board");
        Pruefe405(await RufeAsync("DELETE", "/api/boards/entwicklung/spalten/abc/karten", mi), "GET", "Spalte als Text: der Weg kennt nur GET");
        Pruefe405(await RufeAsync("POST", "/api", mi), "GET", "POST /api");
    }

    private static IReadOnlyList<string> BoardSlugs(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var boards = dokument.RootElement.GetProperty("boards").EnumerateArray();
        return boards.Select(board => board.GetProperty("slug").GetString()!).ToList();
    }
}
