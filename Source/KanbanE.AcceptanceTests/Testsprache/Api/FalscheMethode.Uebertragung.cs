using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class FalscheMethode
{
    public async Task DannHatHeadKeinenKoerperUndOptionsKeinenSonderwegAsync()
    {
        var mi = await MiAsync();
        var head = await RufeRohAsync("HEAD", "/api/boards", mi);
        Assert.That(head.Status, Is.EqualTo(405));
        Assert.That(AllowVon(head), Is.EqualTo(Allow("GET", "POST")));
        Assert.That(head.Koerper, Is.Empty, "keine Körperbytes auf der Leitung");
        var headUnbekannt = await RufeRohAsync("HEAD", "/api/gibt-es-nicht", mi);
        Assert.That(headUnbekannt.Status, Is.EqualTo(404));
        Assert.That(headUnbekannt.Koerper, Is.Empty);

        var vorabanfrage = await RufeRohAsync("OPTIONS", "/api/boards", mi, null, null, "Origin: " + FremdeHerkunft, "Access-Control-Request-Method: DELETE");
        Pruefe405(vorabanfrage, Allow("GET", "POST"), "OPTIONS /api/boards");
        Assert.That(vorabanfrage.Kopfzeilen, Has.None.StartWith("access-control-"), "kein CORS");
        Assert.That(AllowVon(vorabanfrage), Does.Not.Contain("OPTIONS").And.Not.Contain("HEAD"));
    }

    public async Task DannAendertKeinKopfUndKeineAbfrageDieMethodeAsync()
    {
        var mi = await MiAsync();
        foreach (var kopf in new[] { "X-HTTP-Method-Override: GET", "X-Method-Override: GET", "X-HTTP-Method: GET" })
        {
            Pruefe405(await RufeRohAsync("DELETE", "/api/boards", mi, null, null, kopf), Allow("GET", "POST"), $"DELETE mit {kopf}");
        }
        Pruefe405(await RufeRohAsync("PUT", "/api/boards?_method=GET", mi), Allow("GET", "POST"), "PUT mit ?_method=GET");
        var angelegt = await RufeAsync("POST", "/api/boards", mi, inhalt: "{\"titel\":\"Override-Probe\"}",
            zusatzkoepfe: [new("X-HTTP-Method-Override", "DELETE")]);
        Assert.That(angelegt.Status, Is.EqualTo(201), "Kontrolle: POST legt an, der Kopf ändert nichts");
    }

    public async Task DannSindEigeneUndSelteneMethodenEin405OhneEchoAsync()
    {
        var mi = await MiAsync();
        foreach (var methode in new[] { "FOO", "TRACE", "PROPFIND", "delete", "Delete" })
        {
            var antwort = await RufeRohAsync(methode, "/api/boards", mi, null, null, "X-Echo: Marke-Echo-195");
            Pruefe405(antwort, Allow("GET", "POST"), $"{methode} /api/boards");
            Assert.That(Encoding.UTF8.GetString(antwort.Koerper) + string.Join("", antwort.Kopfzeilen), Does.Not.Contain("marke-echo-195").IgnoreCase);
        }
        Pruefe405(await RufeRohAsync("delete", "/api/benutzer-suche", mi), "GET", "delete /api/benutzer-suche");
    }

    public async Task DannLiestDerFangwegWederKoerperNochSchreibtErAsync()
    {
        var mi = await MiAsync();
        var angekuendigt = 100_000_000;
        foreach (var (cookie, erwartet) in new[] { (mi, "HTTP/1.1 405 "), ("", "HTTP/1.1 401 ") })
        {
            var kopfzeile = await Instanz.SendeNurKopfAsync("/api/boards", cookie, angekuendigt, "PUT");
            Assert.That(kopfzeile, Does.StartWith(erwartet), "Antwort vor jedem Körperbyte");
        }
        var offen = await Instanz.SendeOffenenChunkAsync("/api/boards", mi, "{\"titel\":", "PUT");
        Assert.That(offen, Does.StartWith("HTTP/1.1 405 "), "gestückelt und offen");

        Pruefe405(await RufeAsync("PUT", "/api/boards", mi, inhalt: "{\"titel\":\"Probe\"}"), Allow("GET", "POST"), "PUT /api/boards");
        Pruefe405(await RufeAsync("PATCH", "/api/boards/entwicklung", mi, inhalt: "{\"titel\":\"X\"}"),
            Allow("GET", "DELETE"), "PATCH /api/boards/entwicklung");
        var gelesen = await RufeAsync("GET", "/api/boards/entwicklung", mi);
        Assert.That(gelesen.Inhalt, Does.Contain("\"titel\":\"Entwicklung\""), "der Titel blieb");
        Assert.That(BoardSlugs(await RufeAsync("GET", "/api/boards" + Alle, Superadmin)), Is.EquivalentTo(new[] { "entwicklung", "personal" }));
    }
}
