using System.Collections.Immutable;
namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class FalscheMethode
{
    private static readonly ImmutableArray<string> SitzungswegeInPfadvarianten =
    [
        "/API/BOARDS", "/api/boards/", "/api/boards/.", "/api/./boards", "/api/x/../boards", "/api/%2e%2e/api/boards", "/api/board%73",
        "/API/Benutzer", "/api/benutzer/"
    ];

    private static readonly ImmutableArray<string> SitzungswegeNebenDemRouting =
    [
        "/api//boards", "/api/boards//", "/api/boards;x", "/api/boards%2F", "/api/boards/entwicklung/spalten/abc/karten"
    ];

    public void DannSindGenauDieLesewegeUndDerFangwegFuerKeysGeoeffnet()
    {
        var keyWege = Wege().Where(weg => weg.Text("zugangsgrenze") == "auch-key").Select(weg => $"{weg.Text("methode")} {weg.Text("pfad")}");
        Assert.That(keyWege, Is.EquivalentTo(new[]
        {
            "GET /api/wer", "GET /api/benutzer-suche", "GET /api/personen", "GET /api/personen-suche", "GET /api/git-remotes", "GET /api/anwendungen", "GET /api/anwendungen/{kuerzel}",
            "GET /api/transkripte/vorgabe", "GET /api/boards/{slug}/transkripte",
            "* /api/{**rest}"
        }));
        var jeder = Wege().Where(weg => weg.Text("methode") == "*").Select(weg => weg.Text("pfad"));
        Assert.That(jeder, Is.EqualTo(new[] { "/api/{**rest}" }), "der Fangweg ist der einzige Eintrag mit Methode *");
    }

    // Jeder Weg mit zugangsgrenze=sitzung bleibt mit seiner eigenen Methode für Keys zu; ein falsch gewähltes Beispiel
    // würde jetzt 404 oder 405 zeigen und die Grenze verdecken, darum fordert der Test genau 403.
    public async Task DannBleibtJederSitzungswegFuerKeysMitSeinerEigenenMethodeZuAsync()
    {
        var sitzungswege = Wege().Where(weg => weg.Text("zugangsgrenze") == "sitzung" || weg.Text("anonym") == "einrichtung").ToList();
        Assert.That(sitzungswege, Has.Count.GreaterThanOrEqualTo(20), "Positivkontrolle: Sitzungswege gelesen");
        var befunde = new List<string>();
        foreach (var weg in sitzungswege)
        {
            var pfad = Beispielpfad(weg.Text("pfad")!);
            var antwort = await RufeAsync(weg.Text("methode")!, pfad, autorisierung: Bearer);
            var geschlossen = antwort.Status == 403 && Fehlercode(antwort) == Sitzungskopf;
            if (!geschlossen)
            {
                befunde.Add($"{weg.Text("methode")} {pfad}: {antwort.Status} {antwort.Inhalt}");
            }
        }

        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    public async Task DannBleibenSitzungswegeInPfadvariantenFuerKeysZuAsync()
    {
        foreach (var pfad in SitzungswegeInPfadvarianten)
        {
            var antwort = await RufeRohAsync("GET", pfad, null, Bearer);
            Assert.That(antwort.Status, Is.EqualTo(403), pfad);
            Assert.That(Fehler(antwort), Is.EqualTo(Sitzungskopf), pfad);
        }
        foreach (var pfad in SitzungswegeNebenDemRouting)
        {
            Pruefe404(await RufeRohAsync("GET", pfad, null, Bearer), $"GET {pfad}");
        }
        foreach (var methode in new[] { "get", "Get" })
        {
            var antwort = await RufeRohAsync(methode, "/api/boards", null, Bearer);
            Assert.That(antwort.Status, Is.EqualTo(403), methode);
            Assert.That(Fehler(antwort), Is.EqualTo(Sitzungskopf), methode);
        }
        Pruefe405(await RufeRohAsync("DELETE", "/api/boards", null, Bearer, null, "X-HTTP-Method-Override: GET"), Allow("GET", "POST"), "DELETE mit Override GET");
    }
}
