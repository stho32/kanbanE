using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Agenten;

// R00111 K1–K4, K10, K11 (I0032, F0063, F0065): den Kopf X-KanbanE-Wer auflösen, „wer bin ich“, Abweisungen in fester Reihenfolge.
[TestFixture]
[Category("Akzeptanz")]
public sealed class AlsAgentKopfTests
{
    [Test]
    public async Task Wenn_wer_bin_ich_mit_dem_Kopf_entw_gerufen_wird_dann_nennt_die_Antwort_den_Benutzer_und_die_Person_entw_ueber_den_Key()
    {
        await using var fall = await AlsAgent.GegebenAsync();

        var ohneKopf = await fall.WerJsonAsync();
        var alsAgent = await fall.WerJsonAsync("entw");

        Assert.That(alsAgent.GetProperty("anmeldename").GetString(), Is.EqualTo("mi"));
        Assert.That(alsAgent.GetProperty("kuerzel").GetString(), Is.EqualTo("mi"));
        var person = alsAgent.GetProperty("person");
        Assert.That((person.GetProperty("kuerzel").GetString(), person.GetProperty("name").GetString(), person.GetProperty("art").GetString()),
            Is.EqualTo(("entw", "Entwickler", "agent")));
        Assert.That(alsAgent.GetProperty("ueberKey").GetBoolean(), Is.True);
        Assert.That(AlsAgent.OhnePerson(alsAgent), Is.EqualTo(AlsAgent.OhnePerson(ohneKopf)), "die Rechte-Felder sind die des Benutzers");
    }

    [Test]
    public async Task Wenn_ohne_Kopf_mit_dem_eigenen_Kuerzel_oder_mit_der_Sitzung_gefragt_wird_dann_ist_die_Person_der_Eigentuemer_ohne_ueberKey()
    {
        await using var fall = await AlsAgent.GegebenAsync();

        var ohneKopf = await fall.WerJsonAsync();
        var eigenes = await fall.WerJsonAsync("mi");
        var sitzung = await fall.Keys.RufeAsync("GET", "/api/wer", cookie: await fall.SitzungVonMiAsync(), zusatzkoepfe: AlsAgent.Mit("entw"));

        Assert.That(sitzung.Status, Is.EqualTo(200), sitzung.Inhalt);
        foreach (var antwort in new[] { ohneKopf, eigenes, JsonDocument.Parse(sitzung.Inhalt).RootElement })
        {
            Assert.That(antwort.GetProperty("person").GetProperty("kuerzel").GetString(), Is.EqualTo("mi"));
            Assert.That(antwort.GetProperty("person").GetProperty("art").GetString(), Is.EqualTo("mensch"));
            Assert.That(antwort.GetProperty("ueberKey").GetBoolean(), Is.False);
        }
    }

    [Test]
    public async Task Wenn_der_Kopf_einen_anderen_Menschen_oder_ein_unbekanntes_Kuerzel_nennt_dann_ist_es_403_an_jedem_Weg_und_nichts_wird_angelegt()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var vorher = await fall.Keys.ZustandAsync();

        foreach (var (kuerzel, code) in new[]
                 {
                     ("jb", "wer.keine-vertretung"), ("sa", "wer.keine-vertretung"), ("lb", "wer.keine-vertretung"),
                     ("xyz", "wer.unbekannt"), ("abcdefgh", "wer.unbekannt")
                 })
        {
            var lesen = await fall.WerAsync(kuerzel);
            var schreiben = await fall.LegeAufgabeAnAsync("Nie angelegt", kuerzel);
            AlsAgent.PruefeAbgewiesen(lesen, 403, code, $"GET /api/wer als {kuerzel}");
            AlsAgent.PruefeAbgewiesen(schreiben, 403, code, $"POST /api/aufgaben als {kuerzel}");
            Assert.That(schreiben.Inhalt, Is.EqualTo(lesen.Inhalt), "byte-gleich je Code");
        }

        Assert.That(await fall.Keys.ZustandAsync(), Is.EqualTo(vorher), "Entwicklung hat keine neue Aufgabe");
    }

    // Matrix A1–A9: jede Form, die die Kürzelregel verletzt, ist 400 und nie „kein Kopf“.
    [Test]
    public async Task Wenn_der_Kopf_die_Form_verletzt_dann_ist_es_400_wer_ungueltig_und_der_Aufruf_schreibt_nichts()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var vorher = await fall.Keys.ZustandAsync();
        string[][] faelle =
        [
            [""], ["ENTW"], ["Entw"], ["eNTW"], ["en tw"], ["en\ttw"], ["entw,entw"], ["entw, alt"], ["entwickle"], ["%65ntw"], ["entw%00"],
            ["entw'--"], ["entw;"], ["entw/"], ["entw."], ["entw_"], ["entw-"], ["\"entw\""], ["<b>x</b>"],
            ["entw", "entw"], ["entw", "alt"], ["entw", "mi"], ["mi", "entw"], [new string('e', 4096)]
        ];

        foreach (var kopfwerte in faelle)
        {
            var beschreibung = string.Join(" + ", kopfwerte.Select(wert => wert.Length > 20 ? $"<{wert.Length} Zeichen>" : $"„{wert}“"));
            AlsAgent.PruefeAbgewiesen(await fall.WerAsync(kopfwerte), 400, "wer.ungueltig", "GET /api/wer " + beschreibung);
            AlsAgent.PruefeAbgewiesen(await fall.LegeAufgabeAnAsync("Nie angelegt", kopfwerte), 400, "wer.ungueltig", "POST /api/aufgaben " + beschreibung);
        }

        Assert.That(await fall.Keys.ZustandAsync(), Is.EqualTo(vorher));
    }

    // Matrix A6, A7: Zeichen, die HttpClient nicht senden kann (Unicode, Steuerzeichen), gehen roh über TLS; die Anwendung prüft die Form selbst.
    [Test]
    public async Task Wenn_der_Kopf_Unicode_oder_Steuerzeichen_traegt_dann_ist_es_400_wer_ungueltig()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var vorher = await fall.Keys.ZustandAsync();

        foreach (var wert in new[] { "ént", "\u0435ntw", "\uff45\uff4e\uff54\uff57", "en\u0001tw", "en\u007ftw", "entw\u001b[31m" })
        {
            var antwort = await fall.Keys.Instanz.SendeRohMitMethodeAsync("GET", "/api/wer",
                [$"Authorization: {fall.Factory}", $"{AlsAgent.Kopf}: {wert}"], null, kopfAlsUtf8: true);

            Assert.That(antwort.Status, Is.EqualTo(400), $"{wert.Length} Zeichen");
            Assert.That(System.Text.Encoding.UTF8.GetString(antwort.Koerper), Is.EqualTo(AlsAgent.Ungueltig));
        }

        var nul = await fall.Keys.Instanz.SendeRohMitMethodeAsync("GET", "/api/wer", [$"Authorization: {fall.Factory}", $"{AlsAgent.Kopf}: en\0tw"], null);
        Assert.That(nul.Status, Is.EqualTo(400), "Kestrel weist NUL vor der Anwendung ab");
        Assert.That(await fall.Keys.ZustandAsync(), Is.EqualTo(vorher));
    }

    // K3 mit PO 6, über HTTP/2: dort bleibt der Leerraum am Rand erhalten, und die Anwendung weist ihn ab.
    [Test]
    public async Task Wenn_der_Kopf_Leerraum_am_Rand_hat_dann_ist_es_ueber_HTTP_2_400_wer_ungueltig()
    {
        await using var fall = await AlsAgent.GegebenAsync();

        foreach (var wert in new[] { "entw ", " entw", "entw\t", "\tentw" })
        {
            var antwort = await fall.Keys.Instanz.SendeHttp2Async("/api/wer", fall.Factory, new KeyValuePair<string, string>(AlsAgent.Kopf, wert));

            Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((400, AlsAgent.Ungueltig)), $"„{wert}“ über HTTP/2");
        }

        var ohneRand = await fall.Keys.Instanz.SendeHttp2Async("/api/wer", fall.Factory, new KeyValuePair<string, string>(AlsAgent.Kopf, "entw"));
        Assert.That(ohneRand.Status, Is.EqualTo(200), "Kontrolle: ohne Leerraum gilt der Kopf über HTTP/2");
    }

    // K3 mit PO 6: über HTTP/1.1 schneidet Kestrel den Rand ab, der Wert gilt als entw; die Prüfung auf 400 gehört in die Einheit (KopfpruefungTests).
    [Test]
    public async Task Wenn_der_Kopf_Leerraum_am_Rand_hat_dann_gilt_er_ueber_HTTP_1_1_als_entw()
    {
        await using var fall = await AlsAgent.GegebenAsync();

        foreach (var wert in new[] { "entw ", " entw", "entw\t" })
        {
            var antwort = await fall.WerJsonAsync(wert);

            Assert.That(antwort.GetProperty("person").GetProperty("kuerzel").GetString(), Is.EqualTo("entw"), $"„{wert}“");
            Assert.That(antwort.GetProperty("ueberKey").GetBoolean(), Is.True);
        }
    }

    // Matrix A8: ein Kopf unter anderem Namen ist kein zweiter Weg zur Identität.
    [Test]
    public async Task Wenn_ein_anderer_Kopf_oder_Parameter_eine_Person_nennt_dann_handelt_weiter_der_Eigentuemer()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var andere = new KeyValuePair<string, string>[]
        {
            new("X_KanbanE_Wer", "jb"), new("X-KanbanE-Person", "jb"), new("X-Wer", "jb"), new("Cookie", "wer=jb")
        };

        var antwort = await fall.Keys.RufeAsync("GET", "/api/wer?wer=jb&X-KanbanE-Wer=jb", fall.Factory, zusatzkoepfe: andere);

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(dokument.RootElement.GetProperty("person").GetProperty("kuerzel").GetString(), Is.EqualTo("mi"));
        Assert.That(dokument.RootElement.GetProperty("ueberKey").GetBoolean(), Is.False);
    }

    // K4, Matrix C1–C5: der Kopf wird erst nach 401, Key-Freigabe und Passwortpflicht gelesen und verrät ohne Ausweis nichts.
    [Test]
    public async Task Wenn_der_Ausweis_fehlt_oder_die_Freigabe_oder_die_Passwortpflicht_abweist_dann_nennt_die_Antwort_nie_einen_wer_Code()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var erfunden = "Bearer kbe_" + new string('A', 43);
        var referenz = await fall.Keys.RufeAsync("GET", "/api/wer", erfunden);
        Assert.That(referenz.Status, Is.EqualTo(401));

        foreach (var kopf in new[] { "jb", "xyz", "ENTW", "zz", "pk", "" })
        {
            var mitKopf = await fall.Keys.RufeAsync("GET", "/api/wer", erfunden, zusatzkoepfe: AlsAgent.Mit(kopf));
            Assert.That((mitKopf.Status, mitKopf.Inhalt), Is.EqualTo((401, referenz.Inhalt)), $"erfundener Key mit Kopf „{kopf}“");
            var ohneAusweis = await fall.Keys.RufeAsync("GET", "/api/wer", zusatzkoepfe: AlsAgent.Mit(kopf));
            Assert.That(ohneAusweis.Status, Is.EqualTo(401), $"ohne Ausweis mit Kopf „{kopf}“");
            Assert.That(ohneAusweis.Inhalt, Does.Not.Contain("wer."));
        }

        foreach (var kopf in new[] { "mi", "xyz", "entw", "" })
        {
            var sitzungsweg = await fall.Keys.RufeAsync("POST", "/api/wer/keys", fall.Factory, inhalt: "{\"name\":\"x\"}", zusatzkoepfe: AlsAgent.Mit(kopf));
            AlsAgent.PruefeAbgewiesen(sitzungsweg, 403, "anmeldung.sitzung-erforderlich", $"Sitzungsweg mit Kopf „{kopf}“");
            var pflichtDaten = await fall.Keys.RufeAsync("GET", "/api/boards", fall.Keys.Pflicht, zusatzkoepfe: AlsAgent.Mit(kopf));
            AlsAgent.PruefeAbgewiesen(pflichtDaten, 403, "passwort.wechsel-erforderlich", $"Datenweg unter Passwortpflicht mit Kopf „{kopf}“");
        }

        var pflichtWer = await fall.Keys.RufeAsync("GET", "/api/wer", fall.Keys.Pflicht, zusatzkoepfe: AlsAgent.Mit("mi"));
        AlsAgent.PruefeAbgewiesen(pflichtWer, 403, "wer.keine-vertretung", "GET /api/wer unter Passwortpflicht prüft den Kopf (PO 8)");
        var pflichtEntw = await fall.Keys.RufeAsync("GET", "/api/wer", fall.Keys.Pflicht, zusatzkoepfe: AlsAgent.Mit("entw"));
        Assert.That(pflichtEntw.Status, Is.EqualTo(200), pflichtEntw.Inhalt);

        var anonymOhne = await fall.Keys.RufeAsync("GET", "/api/instanz");
        var anonymMit = await fall.Keys.RufeAsync("GET", "/api/instanz", zusatzkoepfe: AlsAgent.Mit("xyz"));
        Assert.That((anonymMit.Status, anonymMit.Inhalt), Is.EqualTo((anonymOhne.Status, anonymOhne.Inhalt)), "anonyme Wege lesen den Kopf nie");
    }

    [Test]
    public async Task Wenn_der_Kopf_bei_der_Sitzung_steht_dann_wird_er_nicht_gelesen()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var mi = await fall.SitzungVonMiAsync();

        foreach (var kopf in new[] { "jb", "xyz", "ENTW", "" })
        {
            var antwort = await fall.Keys.RufeAsync("GET", "/api/wer", cookie: mi, zusatzkoepfe: AlsAgent.Mit(kopf));
            Assert.That(antwort.Status, Is.EqualTo(200), $"Sitzung mit Kopf „{kopf}“: {antwort.Inhalt}");
        }

        var doppelt = await fall.Keys.RufeAsync("GET", "/api/wer", cookie: mi, zusatzkoepfe: AlsAgent.Mit("entw", "entw"));
        Assert.That(doppelt.Status, Is.EqualTo(200));
    }

    // K10 (#202 wörtlich): umbenannt wird abgewiesen, nie umgeleitet; das neue Kürzel gelingt.
    [Test]
    public async Task Wenn_ein_Agent_umbenannt_wurde_dann_wird_das_alte_Kuerzel_abgewiesen_und_das_neue_gelingt()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var umbenannt = await fall.Keys.Instanz.SendeAsync(Treiber.KuerzelApi.Wechsel("pk", Treiber.KuerzelApi.Bestaetigt("pko"), fall.Keys.Superadmin));
        Assert.That(umbenannt.Status, Is.EqualTo(200), umbenannt.Inhalt);
        var vorher = await fall.Keys.ZustandAsync();

        var altesKuerzel = await fall.LegeAufgabeAnAsync("Nie angelegt", "pk");

        AlsAgent.PruefeAbgewiesen(altesKuerzel, 403, "wer.umbenannt", "mit dem alten Kürzel");
        Assert.That(altesKuerzel.Inhalt, Does.Not.Contain("pko"), "die Antwort nennt das neue Kürzel nie");
        Assert.That(await fall.Keys.ZustandAsync(), Is.EqualTo(vorher), "nichts angelegt, keine Umleitung");
        var neuesKuerzel = await fall.LegeAufgabeAnAsync("Von pko", "pko");
        Assert.That(neuesKuerzel.Status, Is.EqualTo(201), neuesKuerzel.Inhalt);
        Assert.That(await fall.LiesTextAsync("SELECT COUNT(*) FROM dbo.Aufgabe WHERE Titel LIKE 'Von pko'"), Is.EqualTo("1"));
        var zweiteUmbenennung = await fall.Keys.Instanz.SendeAsync(Treiber.KuerzelApi.Wechsel("pko", Treiber.KuerzelApi.Bestaetigt("pkn"), fall.Keys.Superadmin));
        Assert.That(zweiteUmbenennung.Status, Is.EqualTo(200), zweiteUmbenennung.Inhalt);
        foreach (var abgeloest in new[] { "pk", "pko" })
        {
            AlsAgent.PruefeAbgewiesen(await fall.WerAsync(abgeloest), 403, "wer.umbenannt", $"{abgeloest} nach zweiter Umbenennung: nie eine Kette");
        }

        Assert.That((await fall.WerAsync("pkn")).Status, Is.EqualTo(200));
    }

    // K11: stillgelegt, dann zurückgeholt — ohne Neustart und ohne Wartezeit.
    [Test]
    public async Task Wenn_ein_Agent_stillgelegt_und_zurueckgeholt_wird_dann_wirkt_es_am_naechsten_Aufruf()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var sa = fall.Keys.Superadmin;
        AlsAgent.PruefeAbgewiesen(await fall.WerAsync("zz"), 403, "wer.stillgelegt", "zz ist von Anfang an stillgelegt");
        Assert.That((await fall.WerAsync("alt")).Status, Is.EqualTo(200));

        var still = await fall.Keys.Instanz.SendeAsync(Treiber.ZustandApi.Setze("alt", Treiber.ZustandApi.Stillgelegt, sa));
        Assert.That(still.Status, Is.EqualTo(200), still.Inhalt);
        AlsAgent.PruefeAbgewiesen(await fall.WerAsync("alt"), 403, "wer.stillgelegt", "gleich nach dem Stilllegen");
        AlsAgent.PruefeAbgewiesen(await fall.LegeAufgabeAnAsync("Nie", "alt"), 403, "wer.stillgelegt", "Schreibweg");

        var zurueck = await fall.Keys.Instanz.SendeAsync(Treiber.ZustandApi.Setze("alt", Treiber.ZustandApi.Aktiv, sa));
        Assert.That(zurueck.Status, Is.EqualTo(200), zurueck.Inhalt);
        var danach = await fall.WerJsonAsync("alt");
        Assert.That(danach.GetProperty("person").GetProperty("kuerzel").GetString(), Is.EqualTo("alt"));
    }
}
