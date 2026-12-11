using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

// R00101 F0042: Widerruf eines eigenen Keys über die API (Angriffsmatrix I0029).
internal sealed partial class EigeneKeys
{
    private const string Widerrufspfad = "/api/wer/keys/{id}";
    private const int EineMebibyte = 1024 * 1024;

    public async Task DannWiderrufenMiFactoryUndNurFactoryGiltNichtMehrAsync()
    {
        const string marke = "Marke-Widerruf";
        const string suchkontrolle = "Widerruf-Protokoll-Suchkontrolle";
        var factory = await LegeKeyAnAsync(mi, "factory");
        var sensor = await LegeKeyAnAsync(mi, "sensor");
        var markiert = await LegeKeyAnAsync(mi, marke);
        PruefeMiMitKey(await _api.FrageWerAsync(factory.Bearer));
        PruefeMiMitKey(await _api.FrageWerAsync(sensor.Bearer));
        var ohneAusweis = await _api.FrageWerAsync();
        var vorher = await LiesKeyzustandAsync();

        var widerruf = await _api.WiderrufeAsync(factory.Id, cookie: mi);

        Assert.That(widerruf.Status, Is.EqualTo(204));
        Assert.That(widerruf.Kopfzeilen, Has.Some.StartWith("cache-control: no-store"));
        Assert.That(widerruf.Inhalt, Is.Empty);
        Assert.That(widerruf.GesetzteCookies, Is.Empty);
        for (var aufruf = 0; aufruf < 50; aufruf++)
        {
            PruefeGleicheAbweisung(await _api.FrageWerAsync(factory.Bearer), ohneAusweis);
        }
        PruefeMiMitKey(await _api.FrageWerAsync(sensor.Bearer));
        var nachher = await LiesKeyzustandAsync();
        Assert.That(GeaenderteKeys(vorher, nachher), Is.EqualTo(new[] { factory.Id }), "genau eine Zeile von dbo.ApiKey ist geändert");
        await PruefeListeAsync((marke, false), ("sensor", false), ("factory", true));

        var ersterZeitpunkt = (await LiesListeAsync()).Single(eintrag => eintrag.Id == factory.Id).WiderrufenAm;
        Assert.That((await _api.WiderrufeAsync(factory.Id, cookie: mi)).Status, Is.EqualTo(204));
        Assert.That((await _api.WiderrufeAsync(markiert.Id, cookie: mi)).Status, Is.EqualTo(204));
        Assert.That((await LiesListeAsync()).Single(eintrag => eintrag.Id == factory.Id).WiderrufenAm, Is.EqualTo(ersterZeitpunkt));

        ApiKeyApi.PruefeAbgewiesen(await _api.FrageWerAsync(zusatz: "/" + suchkontrolle), 401, "anmeldung.erforderlich");
        await instanz.BeendeGeordnetAsync();
        var hashVonFactory = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(factory.Schluessel)));
        foreach (var zeilen in new[] { instanz.Konsolenausgabe().ToArray(), instanz.RoheDateizeilen().ToArray() })
        {
            Assert.That(zeilen.Count(zeile => zeile.Contains(marke, StringComparison.Ordinal)), Is.Zero);
            Assert.That(zeilen.Count(zeile => EnthaeltTeil(factory.Schluessel, zeile) || EnthaeltTeil(sensor.Schluessel, zeile)), Is.Zero);
            Assert.That(zeilen.Count(zeile => zeile.Contains(hashVonFactory, StringComparison.Ordinal)), Is.Zero);
            Assert.That(zeilen.Count(zeile => zeile.Contains(suchkontrolle, StringComparison.Ordinal)), Is.GreaterThan(0));
            var eintraege = zeilen.Select(Protokollzeile.Lies).OfType<Protokollzeile>().ToArray();
            var widerrufene = eintraege.Where(zeile => zeile.Ereignis == "key.widerrufen").Select(zeile => zeile.Text("keyid"));
            Assert.That(widerrufene, Is.EquivalentTo(new[] { factory.Id, markiert.Id }), "je Key genau eine Zeile, auch beim zweiten Widerruf");
            Assert.That(eintraege.Count(zeile => zeile.Ereignis == "key.abgewiesen" && zeile.Text("grund") == "key.widerrufen"), Is.EqualTo(50));
        }
    }

    public async Task DannWiderruftKeinKeyAuchNichtSichSelbstAsync()
    {
        var factory = await LegeKeyAnAsync(mi, "factory");
        var sensor = await LegeKeyAnAsync(mi, "sensor");
        var admin = await LegeKeyAnAsync(superadmin, "admin");
        var vorher = await LiesKeyzustandAsync();
        var schutz = await LiesSchutzbestandAsync();
        var gross = new string('x', EineMebibyte);

        var aufrufe = new[]
        {
            await _api.WiderrufeAsync(sensor.Id, autorisierung: factory.Bearer),
            await _api.WiderrufeAsync(factory.Id, autorisierung: factory.Bearer),
            await _api.WiderrufeAsync(sensor.Id, autorisierung: admin.Bearer),
            await _api.WiderrufeAsync(admin.Id, autorisierung: admin.Bearer),
            await _api.WiderrufeAsync(sensor.Id, autorisierung: factory.Bearer, inhalt: gross, typ: "application/json"),
            await _api.WiderrufeAsync(sensor.Id, autorisierung: factory.Bearer, inhalt: gross, typ: "text/plain", gestueckelt: true),
            await _api.WiderrufeAsync(factory.Id, autorisierung: factory.Bearer, inhalt: "kein json", typ: "text/plain"),
            await _api.WiderrufeAsync(sensor.Id, cookie: mi, autorisierung: factory.Bearer),
            await _api.WiderrufeAsync(factory.Id, cookie: mi, autorisierung: sensor.Bearer)
        };

        foreach (var antwort in aufrufe)
        {
            ApiKeyApi.PruefeAbgewiesen(antwort, 403, "anmeldung.sitzung-erforderlich");
        }
        foreach (var kopf in new[] { Erfunden(factory.Schluessel), $"Basic {factory.Schluessel}", "" })
        {
            ApiKeyApi.PruefeAbgewiesen(await _api.WiderrufeAsync(sensor.Id, cookie: mi, autorisierung: kopf), 401, "anmeldung.erforderlich");
        }
        Assert.That(await LiesKeyzustandAsync(), Is.EqualTo(vorher));
        Assert.That(await LiesSchutzbestandAsync(), Is.EqualTo(schutz));
        PruefeMiMitKey(await _api.FrageWerAsync(factory.Bearer));
        PruefeMiMitKey(await _api.FrageWerAsync(sensor.Bearer));
        Assert.That((await _api.WiderrufeAsync(sensor.Id, cookie: mi)).Status, Is.EqualTo(204), "Positivkontrolle: dieselbe Anfrage mit der Sitzung gelingt");
    }

    public async Task DannSindFremdUnbekanntUndKeineGuidByteGleichAsync()
    {
        var factory = await LegeKeyAnAsync(mi, "factory");
        var agent = await LegeKeyAnAsync(jb, "agent");
        var kennung = Guid.Parse(factory.Id);
        var vorher = await LiesKeyzustandAsync();
        var referenz = await _api.WiderrufeAsync(Guid.NewGuid().ToString(), cookie: jb);
        ApiKeyApi.PruefeAbgewiesen(referenz, 404, "key.unbekannt");

        var kennungen = new[]
        {
            factory.Id, "nicht-eine-guid", "abc", Guid.Empty.ToString(), factory.Id.ToUpperInvariant(), kennung.ToString("N"),
            Uri.EscapeDataString(kennung.ToString("B")), Uri.EscapeDataString(kennung.ToString("P")), "%20" + factory.Id,
            factory.Id + "%20", new string('a', 4096), "kbe_" + new string('A', 43)
        };

        foreach (var variante in kennungen)
        {
            PruefeGleich404(await _api.WiderrufeAsync(variante, cookie: jb), referenz);
        }
        PruefeGleich404(await _api.WiderrufeAsync(factory.Id, cookie: superadmin), referenz);
        PruefeGleich404(await _api.WiderrufeAsync(factory.Id, cookie: jb, inhalt: "{}", typ: "application/json"), referenz);
        Assert.That(await LiesKeyzustandAsync(), Is.EqualTo(vorher));
        PruefeMiMitKey(await _api.FrageWerAsync(factory.Bearer));
        Assert.That((await _api.WiderrufeAsync(agent.Id, cookie: jb)).Status, Is.EqualTo(204), "Kontrolle: der eigene Key gelingt");
    }

    public async Task DannWeisenAnonymHerkunftUndPasswortpflichtDenWiderrufAbAsync()
    {
        var factory = await LegeKeyAnAsync(mi, "factory");
        var vorher = await LiesKeyzustandAsync();
        var ohneAusweis = await _api.FrageWerAsync();

        var anonym = await _api.WiderrufeAsync(factory.Id);
        foreach (var antwort in new[] { anonym, await _api.WiderrufeAsync(factory.Id, cookie: "__Host-kanbanE-sitzung=erfunden") })
        {
            PruefeGleicheAbweisung(antwort, ohneAusweis);
        }
        foreach (var herkunft in new[] { "https://boese.example", "null" })
        {
            ApiKeyApi.PruefeAbgewiesen(await _api.WiderrufeAsync(factory.Id, cookie: mi, herkunft: herkunft), 403, "herkunft.unzulaessig");
        }
        ApiKeyApi.PruefeAbgewiesen(await _api.WiderrufeAsync(factory.Id, cookie: mi, abrufStelle: "cross-site"), 403, "herkunft.unzulaessig");
        Assert.That(await LiesKeyzustandAsync(), Is.EqualTo(vorher));

        await Passwortpflichtsetzer.SetzeBeiBestehenderSitzungAsync(datenbank.Verbindungszeichenfolge, "mi");
        ApiKeyApi.PruefeAbgewiesen(await _api.WiderrufeAsync(factory.Id, cookie: mi), 403, "passwort.wechsel-erforderlich");
        Assert.That(await LiesKeyzustandAsync(), Is.EqualTo(vorher));
        PruefeMiMitKey(await _api.FrageWerAsync(factory.Bearer));

        var wechsel = PasswortaenderungApi.Aenderung(mi, PersonenApi.EigenesPasswort, "Geaendert-fuer-den-Widerruf-2026", null, null);
        Assert.That((await instanz.SendeAsync(wechsel)).Status, Is.EqualTo(204));
        Assert.That((await _api.WiderrufeAsync(factory.Id, cookie: mi)).Status, Is.EqualTo(204), "nach dem Passwortwechsel gelingt der Widerruf");
    }

    public async Task DannLiestDerWiderrufDenKoerperNieUndNimmtDieKennungNurAusDemPfadAsync()
    {
        var factory = await LegeKeyAnAsync(mi, "factory");
        var sensor = await LegeKeyAnAsync(mi, "sensor");
        var bericht = await LegeKeyAnAsync(mi, "bericht");
        var gross = new string('x', EineMebibyte);

        Assert.That((await _api.WiderrufeAsync(factory.Id, cookie: mi, inhalt: gross, typ: "application/json")).Status, Is.EqualTo(204));
        Assert.That((await _api.WiderrufeAsync(sensor.Id, cookie: mi, inhalt: gross, typ: "text/plain", gestueckelt: true)).Status, Is.EqualTo(204));
        var imKoerper = JsonSerializer.Serialize(new { id = factory.Id });
        Assert.That((await _api.WiderrufeAsync(bericht.Id, cookie: mi, inhalt: imKoerper, typ: "application/json")).Status, Is.EqualTo(204));

        var widerrufene = (await LiesListeAsync()).Where(eintrag => eintrag.WiderrufenAm is not null).Select(eintrag => eintrag.Id);
        Assert.That(widerrufene, Is.EquivalentTo(new[] { factory.Id, sensor.Id, bericht.Id }));
        await instanz.BeendeGeordnetAsync();
        var geleseneBytes = instanz.Konsolenprotokoll()
            .Where(zeile => zeile.Ereignis == "anfrage.beantwortet" && zeile.Text("methode") == "DELETE" && zeile.Text("pfad") == Widerrufspfad)
            .Select(zeile => zeile.Zahl("koerper_gelesen")).ToArray();
        Assert.That(geleseneBytes, Is.EqualTo(new int?[] { 0, 0, 0 }), "der Körper wird nie gelesen");
    }

    public async Task DannBleibtDerKeyBeiAusfallDerDatenbankUnwiderrufenOhne204Async()
    {
        var factory = await LegeKeyAnAsync(mi, "factory");
        PruefeMiMitKey(await _api.FrageWerAsync(factory.Bearer));
        await Datenbankzustand.SchalteAusAsync(datenbank.Name);
        Apiantwort ausgefallen;
        try
        {
            ausgefallen = await _api.WiderrufeAsync(factory.Id, cookie: mi);
        }
        finally
        {
            await Datenbankzustand.SchalteEinAsync(datenbank.Name);
        }

        ApiKeyApi.PruefeAbgewiesen(ausgefallen, 500, "server.fehler");
        await WarteBisDieDatenbankWiederAntwortetAsync();
        PruefeMiMitKey(await _api.FrageWerAsync(factory.Bearer));
        Assert.That((await _api.WiderrufeAsync(factory.Id, cookie: mi)).Status, Is.EqualTo(204), "nach der Rückkehr der Datenbank widerruft ein Wiederholen");
    }

    // Verbindungen, die beim Ausfall im Pool lagen, scheitern einmal; gewartet wird auf die Antwort, nicht auf die Uhr.
    private async Task WarteBisDieDatenbankWiederAntwortetAsync()
    {
        var ende = DateTime.UtcNow.AddSeconds(30);
        var antwort = await _api.FrageWerAsync(cookie: mi);
        while (antwort.Status != 200 && DateTime.UtcNow < ende)
        {
            await Task.Delay(100);
            antwort = await _api.FrageWerAsync(cookie: mi);
        }

        Assert.That(antwort.Status, Is.EqualTo(200), "Die Instanz antwortet nach der Rückkehr der Datenbank binnen 30 s wieder mit 200.");
    }

    public async Task DannGiltNachDemWiderrufDerNameWiederUndDieObergrenzeZaehltNurAktiveAsync()
    {
        var factory = await LegeKeyAnAsync(mi, "factory");
        for (var nummer = 1; nummer < 20; nummer++)
        {
            await LegeKeyAnAsync(mi, $"Key {nummer}");
        }
        ApiKeyApi.PruefeAbgewiesen(await _api.LegeAnAsync("zu viel", mi), 409, "key.zu-viele");

        Assert.That((await _api.WiderrufeAsync(factory.Id, cookie: mi)).Status, Is.EqualTo(204));
        var neu = await _api.LegeAnAsync("factory", mi);
        Assert.That(neu.Status, Is.EqualTo(201));
        ApiKeyApi.PruefeAbgewiesen(await _api.LegeAnAsync("extra", mi), 409, "key.zu-viele");

        var liste = await LiesListeAsync();
        Assert.That(liste, Has.Count.EqualTo(21));
        var gleichnamige = liste.Where(eintrag => eintrag.Name == "factory").ToArray();
        Assert.That(gleichnamige.Select(eintrag => eintrag.Id).Distinct().Count(), Is.EqualTo(2));
        Assert.That(gleichnamige.Count(eintrag => eintrag.WiderrufenAm is not null), Is.EqualTo(1));
        ApiKeyApi.PruefeAbgewiesen(await _api.FrageWerAsync(factory.Bearer), 401, "anmeldung.erforderlich");
        PruefeMiMitKey(await _api.FrageWerAsync($"Bearer {Textfeld(neu, "schluessel")}"));
        Assert.That((await _api.WiderrufeAsync(liste.Single(eintrag => eintrag.Name == "Key 2").Id, cookie: mi)).Status, Is.EqualTo(204));
        ApiKeyApi.PruefeAbgewiesen(await _api.LegeAnAsync("Key 1", mi), 409, "key.name-vergeben");
        Assert.That((await _api.LegeAnAsync("Key 2", mi)).Status, Is.EqualTo(201), "der Name eines widerrufenen Keys ist frei");
    }

    public async Task DannWirdAusMethodenUndPfadvariantenKeinWiderrufAsync()
    {
        var factory = await LegeKeyAnAsync(mi, "factory");
        var admin = await LegeKeyAnAsync(superadmin, "admin");
        var vorher = await LiesKeyzustandAsync();
        var pfad = $"{ApiKeyApi.Keys}/{factory.Id}";

        foreach (var methode in new[] { "PUT", "POST", "PATCH", "GET", "HEAD" })
        {
            var antwort = await _api.RufeKeyPfadAsync(methode, pfad, mi);
            Assert.That(antwort.Status, Is.AnyOf(404, 405), methode);
        }
        var ueberschrieben = await _api.RufeKeyPfadAsync("POST", pfad, mi, zusatzkoepfe: [new("X-HTTP-Method-Override", "DELETE")]);
        Assert.That(ueberschrieben.Status, Is.AnyOf(404, 405));
        foreach (var variante in new[] { ApiKeyApi.Keys, ApiKeyApi.Keys + "/", "/" + pfad, pfad + "%2F" })
        {
            var mitSitzung = await _api.RufeKeyPfadAsync("DELETE", variante, mi);
            Assert.That(mitSitzung.Status, Is.AnyOf(404, 405), variante);
        }
        var mitPunktsegment = await _api.RufeKeyPfadAsync("DELETE", pfad.Replace("/keys/", "/keys/./"), null, admin.Bearer);
        Assert.That((mitPunktsegment.Status, mitPunktsegment.Inhalt), Is.EqualTo((400, "{\"fehler\":\"pfad.ungueltig\"}")), "ein Punktsegment erreicht nie den Widerruf");
        foreach (var variante in new[] { pfad.ToUpperInvariant(), pfad + "/", "/" + pfad, pfad + "%2F", ApiKeyApi.Keys })
        {
            var mitKey = await _api.RufeKeyPfadAsync("DELETE", variante, null, admin.Bearer);
            Assert.That(mitKey.Status, Is.AnyOf(403, 404, 405), variante);
            var mitFremdemKey = await _api.RufeKeyPfadAsync("DELETE", variante, null, factory.Bearer);
            Assert.That(mitFremdemKey.Status, Is.AnyOf(403, 404, 405), variante);
        }
        Assert.That(await LiesKeyzustandAsync(), Is.EqualTo(vorher));
        PruefeMiMitKey(await _api.FrageWerAsync(factory.Bearer));
    }

    public async Task DannIstDerWiderrufBeschriebenUndNurMitSitzungFreigegebenAsync()
    {
        var wege = instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.endpunkt").ToArray();
        var weg = wege.Single(zeile => zeile.Text("methode") == "DELETE" && zeile.Text("pfad") == Widerrufspfad);
        Assert.That(weg.Text("zugangsgrenze"), Is.EqualTo("sitzung"));

        var endpunkte = await _api.EndpunktlisteAsync();
        using var liste = JsonDocument.Parse(endpunkte.Inhalt);
        var gelistet = liste.RootElement.GetProperty("endpunkte").EnumerateArray()
            .Any(eintrag => eintrag.GetProperty("methode").GetString() == "DELETE" && eintrag.GetProperty("pfad").GetString() == Widerrufspfad);
        Assert.That(gelistet, Is.True);

        var beschreibung = await instanz.RufeAsync("/api/openapi.json");
        using var dokument = JsonDocument.Parse(beschreibung.Inhalt);
        var antworten = dokument.RootElement.GetProperty("paths").GetProperty(Widerrufspfad).GetProperty("delete").GetProperty("responses");
        Assert.That(antworten.EnumerateObject().Select(antwort => antwort.Name), Is.SupersetOf(new[] { "204", "403", "404" }));
    }

    public async Task DannBleibenSchluesselNameUndPfadAusDemProtokollAsync()
    {
        const string markeName = "Marke-Name-29";
        const string markeFremd = "Marke-Fremd-29";
        const string suchkontrolle = "Widerruf-Pfad-Suchkontrolle";
        var factory = await LegeKeyAnAsync(mi, markeName);
        var sensor = await LegeKeyAnAsync(mi, "sensor");
        var fremd = await LegeKeyAnAsync(jb, markeFremd);
        var unbekannt = Guid.NewGuid().ToString();

        Assert.That((await _api.WiderrufeAsync(factory.Id, cookie: mi)).Status, Is.EqualTo(204));
        ApiKeyApi.PruefeAbgewiesen(await _api.FrageWerAsync(factory.Bearer), 401, "anmeldung.erforderlich");
        Assert.That((await _api.WiderrufeAsync(factory.Id, cookie: mi)).Status, Is.EqualTo(204));
        ApiKeyApi.PruefeAbgewiesen(await _api.WiderrufeAsync(sensor.Id, cookie: jb), 404, "key.unbekannt");
        ApiKeyApi.PruefeAbgewiesen(await _api.WiderrufeAsync(unbekannt, cookie: jb), 404, "key.unbekannt");
        ApiKeyApi.PruefeAbgewiesen(await _api.WiderrufeAsync(sensor.Id, autorisierung: sensor.Bearer), 403, "anmeldung.sitzung-erforderlich");
        ApiKeyApi.PruefeAbgewiesen(await _api.WiderrufeAsync(sensor.Schluessel, cookie: mi), 404, "key.unbekannt");
        ApiKeyApi.PruefeAbgewiesen(await _api.WiderrufeAsync(sensor.Id, cookie: mi, herkunft: "https://boese.example"), 403, "herkunft.unzulaessig");
        ApiKeyApi.PruefeAbgewiesen(await _api.FrageWerAsync(zusatz: "/" + suchkontrolle), 401, "anmeldung.erforderlich");
        await instanz.BeendeGeordnetAsync();

        foreach (var zeilen in new[] { instanz.Konsolenausgabe().ToArray(), instanz.RoheDateizeilen().ToArray() })
        {
            Assert.That(zeilen.Count(zeile => EnthaeltTeil(factory.Schluessel, zeile) || EnthaeltTeil(sensor.Schluessel, zeile) || EnthaeltTeil(fremd.Schluessel, zeile)), Is.Zero);
            Assert.That(zeilen.Count(zeile => zeile.Contains(markeName, StringComparison.Ordinal) || zeile.Contains(markeFremd, StringComparison.Ordinal)), Is.Zero);
            Assert.That(zeilen.Count(zeile => zeile.Contains("Bearer ", StringComparison.OrdinalIgnoreCase) || zeile.Contains("kbe_", StringComparison.Ordinal)), Is.Zero);
            Assert.That(zeilen.Count(zeile => zeile.Contains(suchkontrolle, StringComparison.Ordinal)), Is.GreaterThan(0), "Positivkontrolle");
            Assert.That(zeilen.Count(zeile => zeile.Contains(unbekannt, StringComparison.Ordinal)), Is.Zero, "Kennungen im Pfad stehen nie im Protokoll");
            var eintraege = zeilen.Select(Protokollzeile.Lies).OfType<Protokollzeile>().ToArray();
            Assert.That(eintraege.Count(zeile => zeile.Ereignis == "key.widerrufen" && zeile.Text("keyid") == factory.Id), Is.EqualTo(1));
            Assert.That(eintraege.Count(zeile => zeile.Ereignis == "key.abgewiesen" && zeile.Text("grund") == "key.widerrufen"), Is.EqualTo(1));
            var pfade = eintraege.Select(zeile => zeile.Text("pfad")).Where(pfad => pfad is not null && pfad.StartsWith("/api/wer/keys", StringComparison.Ordinal));
            Assert.That(pfade.Distinct(), Is.EquivalentTo(new[] { "/api/wer/keys", Widerrufspfad }));
            var zeilenDerNotFound = eintraege.Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") == 404)
                .Select(zeile => (zeile.Text("grund"), zeile.Text("methode"), zeile.Text("pfad"))).ToArray();
            Assert.That(zeilenDerNotFound, Is.All.EqualTo(("key.unbekannt", "DELETE", Widerrufspfad)));
            Assert.That(zeilenDerNotFound, Has.Length.EqualTo(3), "fremd, nie vergeben und Schlüssel im Pfad sehen gleich aus");
        }
    }

    private sealed record Widerrufskey(string Id, string Bearer, string Schluessel);

    private sealed record Listeneintrag(string Id, string Name, DateTimeOffset? WiderrufenAm);

    private async Task<Widerrufskey> LegeKeyAnAsync(string cookie, string name)
    {
        var angelegt = await _api.LegeAnAsync(name, cookie);
        Assert.That(angelegt.Status, Is.EqualTo(201));
        var schluessel = Textfeld(angelegt, "schluessel");
        return new Widerrufskey(Textfeld(angelegt, "id"), $"Bearer {schluessel}", schluessel);
    }

    private async Task<List<Listeneintrag>> LiesListeAsync()
    {
        var antwort = await _api.ListeAsync(mi);
        Assert.That(antwort.Status, Is.EqualTo(200));
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var eintraege = new List<Listeneintrag>();
        foreach (var key in dokument.RootElement.GetProperty("keys").EnumerateArray())
        {
            DateTimeOffset? widerrufenAm = null;
            if (key.TryGetProperty("widerrufenAm", out var zeitpunkt))
            {
                widerrufenAm = zeitpunkt.GetDateTimeOffset();
            }
            eintraege.Add(new Listeneintrag(key.GetProperty("id").GetString()!, key.GetProperty("name").GetString()!, widerrufenAm));
        }
        return eintraege;
    }

    private async Task PruefeListeAsync(params (string Name, bool Widerrufen)[] erwartet)
    {
        var liste = await LiesListeAsync();
        Assert.That(liste.Select(eintrag => (eintrag.Name, Widerrufen: eintrag.WiderrufenAm is not null)), Is.EqualTo(erwartet),
            "aktive zuerst, widerrufene mit Zeitpunkt dahinter");
    }

    private async Task<Dictionary<string, string>> LiesKeyzustandAsync()
    {
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT KeyId, CONCAT(BenutzerId, '|', Name, '|', CONVERT(VARCHAR(40), WiderrufenAm, 126)) FROM dbo.ApiKey;";
        await using var leser = await befehl.ExecuteReaderAsync();
        var zustand = new Dictionary<string, string>();
        while (await leser.ReadAsync())
        {
            zustand[leser.GetGuid(0).ToString()] = leser.GetString(1);
        }
        return zustand;
    }

    private static string[] GeaenderteKeys(Dictionary<string, string> vorher, Dictionary<string, string> nachher) =>
        [.. nachher.Where(zeile => vorher[zeile.Key] != zeile.Value).Select(zeile => zeile.Key)];

    private static bool EnthaeltTeil(string schluessel, string text) => Enumerable.Range(0, schluessel.Length - 7)
        .Any(i => text.Contains(schluessel.AsSpan(i, 8).ToString(), StringComparison.Ordinal));

    private static string Erfunden(string schluessel)
    {
        var anderesZeichen = schluessel[4] == 'A' ? 'B' : 'A';
        return $"Bearer {schluessel[..4]}{anderesZeichen}{schluessel[5..]}";
    }

    private static void PruefeGleich404(Apiantwort antwort, Apiantwort referenz)
    {
        ApiKeyApi.PruefeAbgewiesen(antwort, 404, "key.unbekannt");
        Assert.That(antwort.Koerperbytes.ToArray(), Is.EqualTo(referenz.Koerperbytes.ToArray()));
        Assert.That(antwort.Kopfzeilen.Where(IstVergleichbar), Is.EqualTo(referenz.Kopfzeilen.Where(IstVergleichbar)));
    }

    private static bool IstVergleichbar(string kopf) => !kopf.StartsWith("date:", StringComparison.OrdinalIgnoreCase);
}
