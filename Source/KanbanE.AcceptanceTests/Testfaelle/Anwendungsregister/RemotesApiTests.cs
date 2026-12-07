using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Anwendungsregister.Remotepflege;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

// B0656, B0657 (R00056 K1–K6; Angriffsmatrix I0202 A1–A8, B1–B6, H1, H2, L1, N1): die Git-Remotes der Instanz über das echte Programm.
[TestFixture, Category("Akzeptanz")]
public sealed class RemotesApiTests
{
    private const string Zugangsdatenmeldung = "Diese Adresse enthält Zugangsdaten. kanbanE speichert keine Passwörter oder Token; Agenten verwenden ihre eigenen Schlüssel. Trage die Adresse ohne Passwort oder Token ein.";

    [Test]
    public async Task Wenn_die_Beschreibung_von_POST_git_remotes_gelesen_wird_dann_ist_der_Port_bei_https_wie_bei_ssh_optional()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();

        var antwort = await welt.Instanz.SendeAsync(new(HttpMethod.Get, "/api/openapi.json", Cookie: welt.Superadmin, Accept: "application/json"));

        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var beschreibung = dokument.RootElement.GetProperty("paths").GetProperty(RemotesApi.Pfad).GetProperty("post").GetProperty("summary").GetString();
        Assert.That(beschreibung, Does.Contain("https mit host[:port] und Pfad /[segment/]*").And.Contain("Port ist optional"), "kein Eindruck einer Portpflicht");
    }

    [Test]
    public async Task K1_Wenn_der_Superadmin_zwei_Remotes_anlegt_dann_lesen_Agent_und_mi_sie_nach_Kuerzel_und_ohne_Anmeldung_kommt_401()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        var mi = await welt.MeldeMiAnAsync();
        var key = await welt.GegebenEinKeyAsync(mi, "factory");
        await welt.ErwarteRegisterAsync(null, key);
        await welt.ErwarteRegisterAsync(mi, null);

        await welt.TrageEinAsync(Gitnas, Github);

        await welt.ErwarteRegisterAsync(null, key, Github, Gitnas);
        await welt.ErwarteRegisterAsync(mi, null, Github, Gitnas);
        await welt.ErwarteRegisterAsync(welt.Superadmin, null, Github, Gitnas);
        var ohne = await welt.Api.ListeAsync(null);
        await welt.ErwarteAbweisungAsync(ohne, 401, "anmeldung.erforderlich");
        var antwort = await welt.Api.ListeAsync(null, key);
        Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("cache-control: no-cache").IgnoreCase);
        Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("vary: Cookie").IgnoreCase);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        foreach (var remote in dokument.RootElement.GetProperty("remotes").EnumerateArray())
        {
            Assert.That(remote.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "kuerzel", "name", "basis", "anwendungen" }),
                "L1: genau diese Felder, keine Ids, keine Zeitstempel");
        }
    }

    [Test]
    public async Task K2_Wenn_der_Superadmin_Basis_und_Kuerzel_aendert_dann_nennt_das_Register_nur_das_neue_und_das_alte_ist_unbekannt()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        var key = await welt.GegebenEinKeyAsync(welt.Superadmin, "factory");
        await welt.TrageEinAsync(Gitnas, Github);
        var nas = new Remotezeile("nas", "GitNAS", "ssh://gitnas2/git/");

        var geaendert = await welt.Api.AendereAsync(welt.Superadmin, "gitnas", nas);

        Assert.That(geaendert.Status, Is.EqualTo(200), geaendert.Inhalt);
        Assert.That(RemotesApi.LiesZeile(JsonDocument.Parse(geaendert.Inhalt).RootElement), Is.EqualTo(nas));
        await welt.ErwarteRegisterAsync(null, key, Github, nas);
        await welt.ErwarteAbweisungAsync(await welt.Api.AendereAsync(welt.Superadmin, "gitnas", Gitnas), 404, "remote.unbekannt", "altes Kürzel");
        await welt.ErwarteAbweisungAsync(await welt.Api.EntferneAsync(welt.Superadmin, "gitnas"), 404, "remote.unbekannt");
        var entfernt = await welt.Api.EntferneAsync(welt.Superadmin, "nas");
        Assert.That(entfernt.Status, Is.EqualTo(204), entfernt.Inhalt);
        await welt.ErwarteRegisterAsync(null, key, Github);
    }

    [Test]
    public async Task K3_Wenn_eine_Basis_Zugangsdaten_enthaelt_dann_kommt_400_mit_der_Meldung_ohne_den_Wert_und_nichts_ist_gespeichert()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        const string marke = "MarkeBasis203";
        string[] zugangsdaten =
        [
            $"https://user:{marke}@github.com/o/", "https://ghp_token@github.com/o/", $"ssh://git:{marke}@gitnas/git/", $"git:{marke}@github.com:o/",
            "ssh://ghp_abc@github.com/o/", "ghp_abc@github.com:o/", "glpat-abc@gitlab.com:o/", "github_pat_x@github.com:o/", "GHP_ABC@github.com:o/",
            "HTTPS://tok@github.com/o/"
        ];
        var vorher = await welt.StandAsync();

        foreach (var basis in zugangsdaten)
        {
            var antwort = await welt.Api.LegeAnAsync(welt.Superadmin, new("github", "GitHub", basis));
            await welt.ErwarteAbweisungAsync(antwort, 400, "remote.basis-zugangsdaten", basis);
            using var dokument = JsonDocument.Parse(antwort.Inhalt);
            Assert.That(dokument.RootElement.GetProperty("meldung").GetString(), Is.EqualTo(Zugangsdatenmeldung), basis);
            Assert.That(antwort.Inhalt, Does.Not.Contain(marke).And.Not.Contain("ghp_"), "der Wert steht in keiner Antwort");
        }

        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));
        await welt.TrageEinAsync(Github with { Kuerzel = "logprobe" });
        var protokolliert = await welt.Welt.ProtokollEnthaeltBinnenSekundenAsync(
            zeile => zeile.Ereignis == "remote.angelegt" && zeile.Text("kuerzel") == "logprobe", 10);
        Assert.That(protokolliert, Is.True, "Positivkontrolle: ein gezielt protokollierter Wert wird gefunden");
        var protokoll = welt.Welt.Konsolenausgabe();
        Assert.That(protokoll, Has.None.Contains(marke));
        var abweisungen = welt.Welt.Konsolenprotokoll()
            .Where(zeile => zeile.Ereignis == "remote.abgewiesen" && zeile.Text("grund") == "remote.basis-zugangsdaten");
        Assert.That(abweisungen.Count(), Is.EqualTo(zugangsdaten.Length), "Grund und Länge, nie der Wert");
    }

    [Test]
    public async Task K4_Wenn_eine_Basis_keine_zulaessige_Form_hat_dann_kommt_400_und_Grenzen_Dubletten_und_Obergrenze_stimmen()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        string[] ungueltig =
        [
            "ext::sh -c x", "http://gitnas/git/", "file:///srv/git/", "ssh://-oProxyCommand=touch/", "ssh://gitnas/srv/git", "ssh://gitnäs/git/",
            "SSH://gitnas/srv/", "git://gitnas/git/", "ssh://gitnas/srv/../etc/", "gitnas:srv/", "c:/repos/", "ssh://gitnas:99999/", "",
            "ssh://gitnas/srv/git/\n"
        ];
        var vorher = await welt.StandAsync();

        foreach (var basis in ungueltig)
        {
            var antwort = await welt.Api.LegeAnAsync(welt.Superadmin, new("x", "X", basis));
            await welt.ErwarteAbweisungAsync(antwort, 400, "remote.basis-ungueltig", basis);
            Assert.That(antwort.Inhalt, Does.Not.Contain("meldung"), "die Form hat keinen Satz zu Zugangsdaten");
        }

        var mit501 = "ssh://gitnas/" + string.Concat(Enumerable.Repeat(new string('a', 99) + "/", 4)) + new string('b', 87) + "/";
        Assert.That(mit501, Has.Length.EqualTo(501));
        await welt.ErwarteAbweisungAsync(await welt.Api.LegeAnAsync(welt.Superadmin, new("x", "X", mit501)), 400, "remote.basis-ungueltig", "501");
        await welt.ErwarteAbweisungAsync(await welt.Api.LegeAnAsync(welt.Superadmin, new("GH", "X", "ssh://x/")), 400, "remote.kuerzel-ungueltig");
        await welt.ErwarteAbweisungAsync(await welt.Api.LegeAnAsync(welt.Superadmin, new("neunzeich", "X", "ssh://x/")), 400, "remote.kuerzel-ungueltig");
        await welt.ErwarteAbweisungAsync(await welt.Api.LegeAnAsync(welt.Superadmin, new("x", " ", "ssh://x/")), 400, "remote.name-ungueltig");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "alle Abweisungen ändern nichts");

        var mit500 = mit501[..^1];
        mit500 = mit500[..^1] + "/";
        Assert.That(mit500, Has.Length.EqualTo(500));
        await welt.TrageEinAsync(new Remotezeile("grenze", "Grenze", mit500));
        var doppelt = await welt.Api.LegeAnAsync(welt.Superadmin, new("grenze", "Anderer Name", "ssh://x/"));
        await welt.ErwarteAbweisungAsync(doppelt, 409, "remote.kuerzel-vergeben");
        await welt.ErwarteAbweisungAsync(await welt.Api.LegeAnAsync(welt.Superadmin, new("andere", "GRENZE", "ssh://x/")), 409, "remote.name-vergeben");
        for (var nummer = 1; nummer < 20; nummer++)
        {
            await welt.TrageEinAsync(new Remotezeile($"r{nummer}", $"Remote {nummer}", $"ssh://host{nummer}/git/"));
        }

        await welt.ErwarteAbweisungAsync(await welt.Api.LegeAnAsync(welt.Superadmin, new("r20", "Remote 20", "ssh://x/")), 409, "remote.zu-viele");
        Assert.That(await welt.Api.LiesAsync(welt.Superadmin), Has.Length.EqualTo(20));
    }

    [Test]
    public async Task K5_Wenn_mi_oder_ein_Key_pflegt_dann_kommt_403_vor_Koerper_und_Regeln_und_nichts_aendert_sich()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        var mi = await welt.MeldeMiAnAsync();
        var keyVonMi = await welt.GegebenEinKeyAsync(mi, "factory");
        var keyDesSuperadmins = await welt.GegebenEinKeyAsync(welt.Superadmin, "matrixprobe");
        await welt.TrageEinAsync(Gitnas);
        var vorher = await welt.StandAsync();
        var zuGross = new string('x', 16385);

        foreach (var koerper in new[] { zuGross, "kein json", """{"kuerzel":"x"}""" })
        {
            await welt.ErwarteAbweisungAsync(await welt.Api.SendeAsync(mi, null, koerper), 403, "recht.fehlt", "mi POST");
            await welt.ErwarteAbweisungAsync(await welt.Api.SendeAsync(mi, "gitnas", koerper), 403, "recht.fehlt", "mi PUT");
        }

        await welt.ErwarteAbweisungAsync(await welt.Api.EntferneAsync(mi, "gitnas"), 403, "recht.fehlt");
        foreach (var key in new[] { keyVonMi, keyDesSuperadmins })
        {
            await welt.ErwarteAbweisungAsync(await welt.Api.LegeAnAsync(null, Github, key), 403, "anmeldung.sitzung-erforderlich", "Key POST");
            await welt.ErwarteAbweisungAsync(await welt.Api.AendereAsync(null, "gitnas", Github, key), 403, "anmeldung.sitzung-erforderlich", "Key PUT");
            await welt.ErwarteAbweisungAsync(await welt.Api.EntferneAsync(null, "gitnas", key), 403, "anmeldung.sitzung-erforderlich", "Key DELETE");
        }

        foreach (var antwort in new[] { await welt.Api.LegeAnAsync(null, Github), await welt.Api.AendereAsync(null, "gitnas", Github), await welt.Api.EntferneAsync(null, "gitnas") })
        {
            await welt.ErwarteAbweisungAsync(antwort, 401, "anmeldung.erforderlich", "ohne Anmeldung");
        }

        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "gitnas bleibt unverändert");
        var kontrolle = await welt.Api.LegeAnAsync(welt.Superadmin, Github);
        Assert.That(kontrolle.Status, Is.EqualTo(201), "Positivkontrolle: derselbe Aufruf gelingt dem Superadmin mit Sitzung");
        await welt.Welt.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "remote.angelegt", 10);
        var rechtlos = welt.Welt.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "remote.abgewiesen" && zeile.Text("grund") == "recht.fehlt");
        Assert.That(rechtlos, Is.EqualTo(2 * 3 + 1), "jede Abweisung des Rechts steht mit Grund im Protokoll");
    }

    [Test]
    public async Task K5_Wenn_ein_Key_alle_Wege_unter_git_remotes_abtastet_dann_liest_er_jedes_Lesen_und_jedes_Pflegen_ist_403()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        var keyVonMi = await welt.GegebenEinKeyAsync(await welt.MeldeMiAnAsync(), "factory");
        var keyDesSuperadmins = await welt.GegebenEinKeyAsync(welt.Superadmin, "matrixprobe");
        await welt.TrageEinAsync(Gitnas);

        var wege = await welt.LiesWegeUnterAsync("/api/git-remotes");

        Assert.That(wege, Is.EquivalentTo(new[]
        {
            ("GET", "/api/git-remotes"), ("POST", "/api/git-remotes"), ("PUT", "/api/git-remotes/{kuerzel}"), ("DELETE", "/api/git-remotes/{kuerzel}")
        }), "die Routentabelle kennt genau diese Wege; ein neuer Weg macht den Test rot, bis die Abtastung ihn kennt");
        foreach (var key in new[] { keyVonMi, keyDesSuperadmins })
        {
            foreach (var (methode, pfad) in wege)
            {
                var ziel = pfad.Replace("{kuerzel}", "gitnas", StringComparison.Ordinal);
                var antwort = await welt.RufeMitKeyAsync(methode, ziel, key);
                if (methode == "GET")
                {
                    Assert.That(antwort.Status, Is.EqualTo(200), $"{methode} {pfad}");
                }
                else
                {
                    Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((403, KeySperre)), $"{methode} {pfad}");
                }
            }
        }

        await welt.ErwarteRegisterAsync(null, keyVonMi, Gitnas);
    }

    [Test]
    public async Task K6_Wenn_Remotes_angelegt_geaendert_gelesen_und_entfernt_werden_dann_baut_kanbanE_nie_eine_Verbindung_zur_Basis_auf()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        using var socket = new Repositorysocket();
        var key = await welt.GegebenEinKeyAsync(welt.Superadmin, "factory");
        var lokal = new Remotezeile("lokal", "Lokal", $"ssh://127.0.0.1:{socket.Port}/git/");

        await welt.TrageEinAsync(lokal);
        var geaendert = lokal with { Basis = $"ssh://git@127.0.0.1:{socket.Port}/git2/" };
        var antwort = await welt.Api.AendereAsync(welt.Superadmin, "lokal", geaendert);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        await welt.ErwarteRegisterAsync(null, key, geaendert);
        Assert.That((await welt.Api.EntferneAsync(welt.Superadmin, "lokal")).Status, Is.EqualTo(204));
        await welt.ErwarteRegisterAsync(null, key);

        await socket.PruefeNurDieKontrollverbindungAsync();
    }

    [Test]
    public async Task B1_B6_Wenn_ein_Schreibweg_einen_unzulaessigen_Koerper_bekommt_dann_antwortet_er_vor_dem_Puffern_und_aendert_nichts()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas);
        var vorher = await welt.StandAsync();
        const string gut = """{"kuerzel":"x","name":"X","basis":"ssh://x/"}""";

        foreach (var pfadkuerzel in new string?[] { null, "gitnas" })
        {
            await welt.ErwarteAbweisungAsync(await welt.Api.SendeAsync(welt.Superadmin, pfadkuerzel, new string('x', 16385)), 413, "anfrage.zu-gross", "16385");
            await welt.ErwarteAbweisungAsync(await welt.Api.SendeAsync(welt.Superadmin, pfadkuerzel, new string('x', 1024 * 1024), gestueckelt: true),
                413, "anfrage.zu-gross", "chunked 1 MiB");
            await welt.ErwarteAbweisungAsync(await welt.Api.SendeAsync(welt.Superadmin, pfadkuerzel, gut, "text/plain"), 415, "anfrage.kein-json");
            await welt.ErwarteAbweisungAsync(await welt.Api.SendeAsync(welt.Superadmin, pfadkuerzel, gut, "application/json; charset=latin1"), 415, "anfrage.kein-json");
            string[] formfehler =
            [
                """{"kuerzel":"x","name":"X","basis":"ssh://x/","id":7}""", """{"kuerzel":"x","name":"X"}""", """{"kuerzel":"x","name":"X","basis":null}""",
                """{"kuerzel":"x","name":1,"basis":"ssh://x/"}""", """{"kuerzel":"x","kuerzel":"y","name":"X","basis":"ssh://x/"}""", "[]", "null", "\"text\"",
                """{"kuerzel":"x","name":"X","basis":"ssh://x/","anwendungen":3}""", """{"kuerzel":"x","name":"X","basis":"ssh://x/","geaendertVon":1}""",
                """{"kuerzel":"x","name":"\ud83d","basis":"ssh://x/"}"""
            ];
            foreach (var koerper in formfehler)
            {
                await welt.ErwarteAbweisungAsync(await welt.Api.SendeAsync(welt.Superadmin, pfadkuerzel, koerper), 400, "anfrage.ungueltig", koerper);
            }

            var kopf = await welt.Instanz.SendeNurKopfAsync(RemotesApi.Pfad + (pfadkuerzel is null ? "" : "/" + pfadkuerzel), welt.Superadmin, 16385,
                pfadkuerzel is null ? "POST" : "PUT");
            Assert.That(kopf, Does.Contain("413"), "Content-Length 16385: der Server antwortet, ohne den Körper abzuwarten");
        }

        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task A7_Wenn_das_Kuerzel_im_Pfad_keine_Form_hat_dann_kommt_400_vor_der_Datenbank_und_gitnas_bleibt()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas);
        var vorher = await welt.StandAsync();
        const string gut = """{"kuerzel":"gitnas","name":"GitNAS","basis":"ssh://x/"}""";

        foreach (var kuerzel in new[] { "GITNAS", "gitnas%20", "gitnas%00", "gitnas%0A", "gitnas%2Fx", "neunzeich" })
        {
            var roh = await welt.Instanz.SendeRohMitMethodeAsync("PUT", $"/api/git-remotes/{kuerzel}",
                [$"Cookie: {welt.Superadmin}", "Content-Type: application/json"], gut);
            Assert.That(roh.Status, Is.EqualTo(400), kuerzel);
            var entfernt = await welt.Instanz.SendeRohMitMethodeAsync("DELETE", $"/api/git-remotes/{kuerzel}", [$"Cookie: {welt.Superadmin}"]);
            Assert.That(entfernt.Status, Is.EqualTo(400), kuerzel);
        }

        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));
        var kontrolle = await welt.Instanz.SendeRohMitMethodeAsync("PUT", "/api/git-remotes/git%6Eas",
            [$"Cookie: {welt.Superadmin}", "Content-Type: application/json"], gut);
        Assert.That(kontrolle.Status, Is.EqualTo(200), "Kontrolle: git%6Eas ist nach dem Dekodieren gitnas");
    }
    [Test]
    public async Task A5_A6_Wenn_die_Herkunft_fremd_ist_oder_die_Methode_umgangen_wird_dann_aendert_kein_Weg_etwas_und_die_Kontrolle_gelingt()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas);
        await welt.LegeAnwendungenAnAsync(new Treiber.Anwendungszeile("kd", "kanbanD", null));
        var vorher = await welt.StandAsync();
        const string remote = """{"kuerzel":"x","name":"X","basis":"ssh://x/"}""";
        const string zuordnung = """{"remotes":[{"remote":"gitnas","pfad":"a.git","klonenVon":true}]}""";
        (string Methode, string Ziel, string? Rumpf)[] schreibwege =
        [
            ("POST", "/api/git-remotes", remote), ("PUT", "/api/git-remotes/gitnas", remote), ("DELETE", "/api/git-remotes/gitnas", null),
            ("PUT", "/api/anwendungen/kd/remotes", zuordnung)
        ];

        foreach (var herkunft in new[] { "Origin: https://boese.example", "Origin: null", "Sec-Fetch-Site: cross-site" })
        {
            foreach (var (methode, ziel, rumpf) in schreibwege)
            {
                var antwort = await welt.Instanz.SendeRohMitMethodeAsync(methode, ziel, Kopfzeilen(welt.Superadmin, herkunft, rumpf), rumpf);
                Assert.That(antwort.Status, Is.EqualTo(403), $"{herkunft} {methode} {ziel}");
                Assert.That(System.Text.Encoding.UTF8.GetString(antwort.Koerper), Is.EqualTo("""{"fehler":"herkunft.unzulaessig"}"""));
            }
        }

        foreach (var (kopf, ziel) in new[] { ("X-HTTP-Method-Override: DELETE", "/api/git-remotes/gitnas"), ("X-Dummy: 1", "/api/git-remotes/gitnas?_method=DELETE") })
        {
            var antwort = await welt.Instanz.SendeRohMitMethodeAsync("POST", ziel, Kopfzeilen(welt.Superadmin, kopf, remote), remote);
            Assert.That(antwort.Status, Is.AnyOf(404, 405), $"{kopf} {ziel}: kein Überschreiben der Methode");
        }

        var lesen = await welt.Instanz.SendeRohMitMethodeAsync("GET", "/api/anwendungen/kd/remotes", [$"Cookie: {welt.Superadmin}"]);
        Assert.That(lesen.Status, Is.AnyOf(404, 405), "GET an …/remotes schreibt nie");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "nichts geändert");
        var kontrolle = await welt.Instanz.SendeRohMitMethodeAsync("PUT", "/api/anwendungen/kd/remotes",
            Kopfzeilen(welt.Superadmin, "X-Dummy: 1", zuordnung), zuordnung);
        Assert.That(kontrolle.Status, Is.EqualTo(200), "Positivkontrolle ohne fremde Herkunft");
    }

    [Test]
    public async Task A3_Wenn_der_Superadmin_unter_der_Passwortpflicht_steht_dann_sind_Lesen_und_Pflegen_der_Remotes_zu()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas);
        var vorher = await welt.StandAsync();
        var cookie = welt.Superadmin;
        await Testumgebung.Passwortpflichtsetzer.SetzeBeiBestehenderSitzungAsync(welt.Welt.TestdatenbankVerbindung, "superadmin");

        await welt.ErwarteAbweisungAsync(await welt.Api.ListeAsync(cookie), 403, "passwort.wechsel-erforderlich", "GET");
        await welt.ErwarteAbweisungAsync(await welt.Api.LegeAnAsync(cookie, Github), 403, "passwort.wechsel-erforderlich", "POST");
        await welt.ErwarteAbweisungAsync(await welt.Api.EntferneAsync(cookie, "gitnas"), 403, "passwort.wechsel-erforderlich", "DELETE");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));
    }

    private static string[] Kopfzeilen(string cookie, string zusatz, string? rumpf)
    {
        var zeilen = new List<string> { $"Cookie: {cookie}", zusatz };
        if (rumpf is not null)
        {
            zeilen.Add("Content-Type: application/json");
        }

        return [.. zeilen];
    }
}
