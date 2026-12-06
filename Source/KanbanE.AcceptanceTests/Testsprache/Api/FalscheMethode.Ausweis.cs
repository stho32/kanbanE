using System.Collections.Immutable;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class FalscheMethode
{
    private const string NeuesPasswort = "mi-neu-gesetzt-2026";
    private static readonly ImmutableArray<string> FremdeKoepfe = ["Origin: " + FremdeHerkunft, "Sec-Fetch-Site: cross-site"];

    public async Task DannErfaehrtOhneAusweisNiemandEtwasUeberWegeUndMethodenAsync()
    {
        var grundlinie = await RufeRohAsync("DELETE", "/api/gibt-es-nicht");
        Assert.That(grundlinie.Status, Is.EqualTo(401));
        Assert.That(System.Text.Encoding.UTF8.GetString(grundlinie.Koerper), Is.EqualTo(Ausweis));
        foreach (var (methode, pfad) in new[] { ("DELETE", "/api/benutzer-suche"), ("PUT", "/api/boards"), ("DELETE", "/api/boards/entwicklung"),
            ("DELETE", "/api/boards/gibt-es-nicht"), ("FOO", "/api/boards"), ("POST", "/api/instanz"), ("PUT", "/api/sitzung"),
            ("POST", "/api"), ("PUT", "/api/openapi.json"), ("GET", "/api/boards.js"), ("TRACE", "/api/boards") })
        {
            PruefeGleichWieDieGrundlinie(await RufeRohAsync(methode, pfad), grundlinie, $"{methode} {pfad}");
        }
        foreach (var (methode, pfad) in new[] { ("HEAD", "/api/boards"), ("OPTIONS", "/api/boards"), ("HEAD", "/api/instanz"), ("HEAD", "/api/gibt-es-nicht") })
        {
            var antwort = await RufeRohAsync(methode, pfad);
            Assert.That(antwort.Status, Is.EqualTo(401), $"{methode} {pfad}");
            Assert.That(AllowVon(antwort), Is.Empty, $"{methode} {pfad}");
        }
    }

    public async Task DannSiehtEineSitzungDieMethodenAuchAnAnonymenWegenAsync()
    {
        var mi = await MiAsync();
        Pruefe405(await RufeRohAsync("POST", "/api/instanz", mi), "GET", "POST /api/instanz");
        Pruefe405(await RufeRohAsync("PUT", "/api/sitzung", mi), Allow("POST", "DELETE"), "PUT /api/sitzung");
        Pruefe405(await RufeRohAsync("POST", "/api", mi), "GET", "POST /api");
        Pruefe404(await RufeRohAsync("GET", "/api/boards.js", mi), "GET /api/boards.js");
        var head = await RufeRohAsync("HEAD", "/api/instanz", mi);
        Assert.That(head.Status, Is.EqualTo(405));
        Assert.That(head.Koerper, Is.Empty);
    }

    public async Task DannGewinntEinKaputterAusweisUeberDasCookieAsync()
    {
        var mi = await MiAsync();
        var grundlinie = await RufeRohAsync("DELETE", "/api/gibt-es-nicht");
        var ausweise = new (string? Cookie, string? Autorisierung, string[] Koepfe)[]
        {
            (null, "Bearer kbe_kaputt", []), (mi, "Bearer kbe_kaputt", []), (null, "Basic bWk6bWk=", []), (mi, "Basic bWk6bWk=", []),
            (null, "Bearer", []), (mi, null, ["Authorization: Bearer x", "Authorization: " + Bearer]),
            (null, null, ["Authorization: " + Bearer, "Authorization: " + Bearer]), (mi, "Bearer " + _schluessel[..^1], [])
        };
        foreach (var (cookie, autorisierung, koepfe) in ausweise)
        {
            foreach (var (methode, pfad) in new[] { ("DELETE", "/api/benutzer-suche"), ("DELETE", "/api/gibt-es-nicht") })
            {
                PruefeGleichWieDieGrundlinie(await RufeRohAsync(methode, pfad, cookie, autorisierung, null, koepfe), grundlinie, $"{methode} {pfad}");
            }
        }
    }

    public async Task DannKommtDieFremdeHerkunftVorDerMethodeAsync()
    {
        var mi = await MiAsync();
        foreach (var (cookie, autorisierung) in new (string?, string?)[] { (null, null), (mi, null), (null, Bearer) })
        {
            foreach (var (methode, pfad) in new[] { ("DELETE", "/api/benutzer-suche"), ("DELETE", "/api/gibt-es-nicht"), ("PUT", "/api/boards") })
            {
                var antwort = await RufeRohAsync(methode, pfad, cookie, autorisierung, null, FremdeKoepfe.ToArray());
                Assert.That(antwort.Status, Is.EqualTo(403), $"{methode} {pfad}");
                Assert.That(Fehler(antwort), Is.EqualTo("herkunft.unzulaessig"));
                Assert.That(AllowVon(antwort), Is.Empty);
            }
        }
    }

    public async Task DannBleibtEinLesendesMethodenMissverstaendnisVonFremderHerkunftOhneSchreibenAsync()
    {
        var mi = await MiAsync();
        var herkunft = $"{Aufgabe}/herkunft/kd:I0007";
        foreach (var methode in new[] { "GET", "HEAD", "OPTIONS" })
        {
            var antwort = await RufeRohAsync(methode, herkunft, mi, null, null, FremdeKoepfe.ToArray());
            Assert.That(antwort.Status, Is.EqualTo(405), methode);
            Assert.That(AllowVon(antwort), Is.EqualTo(Allow("PUT", "DELETE")), methode);
            Assert.That(antwort.Kopfzeilen, Has.None.StartWith("access-control-allow-"), methode);
        }
        foreach (var methode in new[] { "PUT", "DELETE", "POST" })
        {
            var antwort = await RufeRohAsync(methode, herkunft, mi, null, null, FremdeKoepfe.ToArray());
            Assert.That(antwort.Status, Is.EqualTo(403), methode);
        }
    }

    public async Task DannKommtDiePasswortpflichtVorDerMethodeAuchFuerEinenKeyAsync()
    {
        var gesetzt = await Instanz.SendeAsync(new Apianfrage(HttpMethod.Put, "/api/benutzer/mi/passwort", JsonSerializer.Serialize(new { neues = NeuesPasswort }), Json, Superadmin));
        Assert.That(gesetzt.Status, Is.EqualTo(204).Or.EqualTo(200), gesetzt.Inhalt);
        var sitzung = await EingerichteteInstanz.MeldeAnAsync(Instanz, "mi", NeuesPasswort);
        Assert.That((await RufeAsync("GET", "/api/wer", autorisierung: Bearer)).Status, Is.EqualTo(200), "Kontrolle: der Key überlebt das Zurücksetzen");
        foreach (var pfad in new[] { "/api/benutzer-suche", "/api/gibt-es-nicht", "/api/boards" })
        {
            foreach (var (cookie, autorisierung) in new (string?, string?)[] { (sitzung, null), (null, Bearer) })
            {
                var antwort = await RufeAsync("DELETE", pfad, cookie, autorisierung);
                PruefeAbgewiesen(antwort, 403, "passwort.wechsel-erforderlich", $"DELETE {pfad}");
            }
        }
    }

    private static void PruefeGleichWieDieGrundlinie(Rohantwort antwort, Rohantwort grundlinie, string wofuer)
    {
        Assert.That(antwort.Status, Is.EqualTo(401), wofuer);
        Assert.That(antwort.Koerper, Is.EqualTo(grundlinie.Koerper), wofuer);
        Assert.That(antwort.VergleichbareKopfzeilen, Is.EqualTo(grundlinie.VergleichbareKopfzeilen), wofuer);
        Assert.That(AllowVon(antwort), Is.Empty, wofuer);
        Assert.That(antwort.SetztCookie, Is.False, wofuer);
    }
}
