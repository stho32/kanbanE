using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

// Umgehungsversuche an der Sperre (Angriffsmatrix I0017 B1–B5, D1, D3, D5, D6, A8).
internal sealed partial class VergebenesPasswort
{
    public async Task DannLiestEinGesperrterWegKeinenKoerperAsync(string cookieVonJb)
    {
        var vorher = await LiesSchutzbestandAsync();
        var zuGross = JsonSerializer.Serialize(new { titel = new string('t', 16 * 1024) });
        var faelle = new (string Wofuer, string Inhalt, string Typ, bool Gestueckelt)[]
        {
            ("16 KiB + 1 mit Content-Length", zuGross, "application/json", false),
            ("16 KiB + 1 gestückelt", zuGross, "application/json", true),
            ("20 KiB text/plain", new string('x', 20 * 1024), "text/plain", false),
            ("ungültiges JSON", "{", "application/json", false),
            ("leerer Körper", "", "application/json", false)
        };
        foreach (var fall in faelle)
        {
            var antwort = await _api.SendeKoerperAsync("POST", "/api/boards", fall.Inhalt, cookieVonJb, typ: fall.Typ, gestueckelt: fall.Gestueckelt);
            PasswortpflichtApi.PruefeGesperrt(antwort, fall.Wofuer);
        }

        var superadminweg = JsonSerializer.Serialize(new { anmeldename = "xx", kuerzel = "xx", name = "X", passwort = "gueltiges-passwort-1" });
        var gueltig = await _api.SendeKoerperAsync("POST", "/api/benutzer", superadminweg, cookieVonJb);
        var ungueltig = await _api.SendeKoerperAsync("POST", "/api/benutzer", "{}", cookieVonJb);
        var vorhanden = await _api.RufeAsync("GET", "/api/boards/entwicklung", cookieVonJb);
        var fehlt = await _api.RufeAsync("GET", "/api/boards/gibt-es-nicht", cookieVonJb);
        foreach (var antwort in new[] { gueltig, ungueltig, vorhanden, fehlt })
        {
            PasswortpflichtApi.PruefeGesperrt(antwort, "Pflicht vor Recht und Existenz");
        }

        Assert.That(new[] { ungueltig.Inhalt, vorhanden.Inhalt, fehlt.Inhalt }, Has.All.EqualTo(gueltig.Inhalt), "kein Existenz- oder Rechteorakel");
        Assert.That(await LiesSchutzbestandAsync(), Is.EqualTo(vorher));
    }

    public async Task DannGiltDieHerkunftVorDerPflichtAsync(string cookieVonJb)
    {
        var fremd = await instanz.SendeAsync(new Apianfrage(HttpMethod.Put, PasswortpflichtApi.Passwortweg,
            JsonSerializer.Serialize(new { bisheriges = Vergebenes, neues = EigenesVonJb }), "application/json", cookieVonJb,
            Herkunft: "https://boese.example"));
        Assert.That(PasswortpflichtApi.Fehler(fremd), Is.EqualTo("herkunft.unzulaessig"));
        var crossSite = await instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/boards", """{"titel":"x"}""", "application/json",
            cookieVonJb, AbrufStelle: "cross-site"));
        Assert.That(PasswortpflichtApi.Fehler(crossSite), Is.EqualTo("herkunft.unzulaessig"));
        Assert.That(await PflichtVonAsync(Jb), Is.EqualTo(1));
    }

    public async Task DannFuehrtKeinePfadvarianteAnDerSperreVorbeiAsync(string cookieVonJb)
    {
        var varianten = new[]
        {
            "/API/BOARDS", "/api/boards/", "//api/boards", "/api//boards", "/api/./boards", "/api/wer/../boards", "/api/wer/%2e%2e/boards",
            "/%61pi/boards", "/api/boards;x=1", "/api/boards%00", "/api/boards%2f", "/api/Boards", "/api/boards.json", "/api/boards?x=1",
            "/api%2fboards", "/apix/boards"
        };
        foreach (var pfad in varianten)
        {
            var antwort = await _api.RufeAsync("GET", pfad, cookieVonJb);
            var hatPunktsegment = System.Text.RegularExpressions.Regex.IsMatch(pfad.Split('?')[0], @"/(\.|%2[eE]){1,2}(/|$)");
            if (hatPunktsegment)
            {
                Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((400, "{\"fehler\":\"pfad.ungueltig\"}")), $"{pfad}: ein Punktsegment kommt nie bis zur Pflicht");
            }

            Assert.That(antwort.Inhalt, Does.Not.Contain("\"slug\""), $"{pfad} liefert keine Boardliste");
            var istStartseiteOderAbweisung = antwort.Status != 200 || antwort.Inhalt.Contains("<!doctype html", StringComparison.OrdinalIgnoreCase);
            Assert.That(istStartseiteOderAbweisung, Is.True, $"{pfad}: {antwort.Status}");
        }

        foreach (var pfad in new[] { "/api/wer/", "/API/WER" })
        {
            var antwort = await _api.WerAsyncUeber(pfad, cookieVonJb);
            Assert.That(antwort.Status, Is.EqualTo(200), $"{pfad} trifft denselben freien Weg: {antwort.Inhalt}");
        }

        foreach (var pfad in new[] { "/api/wer/passwort/x", "/api/wer/passwort.json", "/api/werx" })
        {
            PasswortpflichtApi.PruefeGesperrt(await _api.RufeAsync("PUT", pfad, cookieVonJb), pfad);
        }
    }

    public async Task DannAendertKeineFremdeMethodeDenZustandAsync(string cookieVonJb)
    {
        var vorher = await LiesSchutzbestandAsync();
        var aufrufe = new (string Methode, string Pfad)[]
        {
            ("POST", "/api/wer"), ("DELETE", "/api/wer"), ("PATCH", "/api/wer"), ("HEAD", "/api/wer"), ("OPTIONS", "/api/wer"),
            ("GET", "/api/wer/passwort"), ("POST", "/api/wer/passwort"), ("DELETE", "/api/wer/passwort"), ("PATCH", "/api/wer/passwort"),
            ("HEAD", "/api/wer/passwort"), ("OPTIONS", "/api/wer/passwort")
        };
        foreach (var (methode, pfad) in aufrufe)
        {
            var antwort = await _api.RufeAsync(methode, pfad, cookieVonJb);
            Assert.That(antwort.Status is < 200 or >= 300, Is.True, $"{methode} {pfad}: {antwort.Status}");
            Assert.That(antwort.Kopfzeilen, Has.None.StartWith("access-control-allow-"), $"{methode} {pfad}");
        }

        foreach (var kopf in new[] { "X-HTTP-Method-Override", "X-Method-Override" })
        {
            var antwort = await instanz.SendeAsync(new Apianfrage(HttpMethod.Post, PasswortpflichtApi.Passwortweg,
                JsonSerializer.Serialize(new { bisheriges = Vergebenes, neues = EigenesVonJb }), "application/json", cookieVonJb,
                Zusatzkoepfe: [new(kopf, "PUT")]));
            Assert.That(antwort.Status, Is.Not.EqualTo(204), kopf);
            PasswortpflichtApi.PruefeGesperrt(await _api.RufeAsync("POST", "/api/boards?_method=GET", cookieVonJb,
                zusatzkoepfe: [new(kopf, "GET")]), kopf);
        }

        Assert.That(await LiesSchutzbestandAsync(), Is.EqualTo(vorher));
    }

    public async Task DannHelfenGefaelschteKoepfeNichtAsync(string cookieVonJb)
    {
        var koepfe = new KeyValuePair<string, string>[]
        {
            new("X-Original-URL", "/api/wer"), new("X-Rewrite-URL", "/api/wer"), new("X-Forwarded-Path", "/api/wer"),
            new("X-Forwarded-For", "127.0.0.1"), new("X-Forwarded-Proto", "https"), new("X-Passwort-Gewechselt", "1"), new("X-Passwortpflicht", "0")
        };
        foreach (var kopf in koepfe)
        {
            PasswortpflichtApi.PruefeGesperrt(await _api.RufeAsync("GET", "/api/boards", cookieVonJb, zusatzkoepfe: [kopf]), kopf.Key);
        }
    }

    public async Task DannGiltDiePflichtAuchFuerDenSuperadminAsync()
    {
        await DieTestumgebungSetztDiePflichtAsync("superadmin");
        var sa = await _api.MeldeAnAsync("superadmin", SuperadminFestlegen.Beispielpasswort);
        var signal = await _api.SendeKoerperAsync("POST", "/api/signale", """{"schluessel":"probe","bezeichnung":"Probe","farbe":"amber"}""", sa);
        var liste = await _api.RufeAsync("GET", "/api/benutzer", sa);
        var anlegen = await _api.SendeKoerperAsync("POST", "/api/benutzer",
            JsonSerializer.Serialize(new { anmeldename = "yy", kuerzel = "yy", name = "Y", passwort = "gueltiges-passwort-1" }), sa);
        var ablage = await _api.SendeKoerperAsync("POST", "/api/einrichtung/ablage", JsonSerializer.Serialize(new { pfad = instanz.NeuerAblageordner() }), sa);
        foreach (var antwort in new[] { signal, liste, anlegen, ablage })
        {
            PasswortpflichtApi.PruefeGesperrt(antwort, "Superadmin unter der Pflicht");
        }

        var gewechselt = await _api.WechselAsync(sa, SuperadminFestlegen.Beispielpasswort, "superadmin-eigenes-0042");
        Assert.That(gewechselt.Status, Is.EqualTo(204), gewechselt.Inhalt);
        Assert.That((await _api.RufeAsync("GET", "/api/benutzer", sa)).Status, Is.EqualTo(200));
        var ohneRecht = await _api.RufeAsync("GET", "/api/benutzer", _cookieVonMi);
        Assert.That(PasswortpflichtApi.Fehler(ohneRecht), Is.EqualTo("recht.fehlt"));
    }
}
