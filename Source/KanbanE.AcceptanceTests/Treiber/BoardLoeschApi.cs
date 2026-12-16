using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class BoardLoeschApi(Testinstanz instanz, string slug, string titel)
{
    private const string Unbekannt = "gibt-es-nicht";

    public async Task PruefeFolgenAsync(string cookie)
    {
        using var folgen = LiesJson(await SendeAsync(HttpMethod.Get, slug, "/loeschfolgen", cookie), 200);
        PruefeZahlen(folgen.RootElement);
        Assert.That(folgen.RootElement.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "karten", "nurHier" }));
    }

    public async Task LoescheAsync(string cookie)
    {
        using var geloescht = LiesJson(await SendeAsync(HttpMethod.Delete, slug, "", cookie), 200);
        var antwort = geloescht.RootElement;
        Assert.That(antwort.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "slug", "titel", "karten", "nurHier" }));
        Assert.That(antwort.GetProperty("slug").GetString(), Is.EqualTo(slug));
        Assert.That(antwort.GetProperty("titel").GetString(), Is.EqualTo(titel));
        PruefeZahlen(antwort);
    }

    public async Task PruefeLeeresBoardLoeschenAsync(string cookie)
    {
        using var vorschau = LiesJson(await SendeAsync(HttpMethod.Get, slug, "/loeschfolgen", cookie), 200);
        Assert.That(vorschau.RootElement.GetProperty("karten").GetInt32(), Is.Zero);
        Assert.That(vorschau.RootElement.GetProperty("nurHier").GetInt32(), Is.Zero);
        using var antwort = LiesJson(await SendeAsync(HttpMethod.Delete, slug, "", cookie), 200);
        Assert.That(antwort.RootElement.GetProperty("slug").GetString(), Is.EqualTo(slug));
        Assert.That(antwort.RootElement.GetProperty("karten").GetInt32(), Is.Zero);
        Assert.That(antwort.RootElement.GetProperty("nurHier").GetInt32(), Is.Zero);
    }

    public async Task PruefeVerborgenAsync(string? cookie, string? key)
    {
        await PruefeWieUnbekanntAsync(HttpMethod.Get, "", cookie, key, 404);
        var folgenstatus = 404;
        if (key is not null)
        {
            folgenstatus = 403;
        }

        await PruefeWieUnbekanntAsync(HttpMethod.Get, "/loeschfolgen", cookie, key, folgenstatus);
        foreach (var pfad in new[] { "/api/boards", "/api/boards?q=alt", "/api/archivierte-boards" })
        {
            var antwort = await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, pfad, Cookie: cookie, Autorisierung: key));
            if (key is not null && pfad == "/api/archivierte-boards")
            {
                BoardApi.PruefeTitelabweisung(antwort, 403, "anmeldung.sitzung-erforderlich");
                continue;
            }

            Assert.That(antwort.Status, Is.EqualTo(200), $"{pfad}: {antwort.Inhalt}");
            Assert.That(antwort.Inhalt, Does.Not.Contain(slug).IgnoreCase, pfad);
        }
    }

    public Task PruefeZweitesLoeschenAsync(string cookie) =>
        PruefeWieUnbekanntAsync(HttpMethod.Delete, "", cookie, null, 404);

    public async Task PruefeBeschriebeneBoardwegeAsync(string? cookie, string? key, bool superadmin)
    {
        var dokument = await new BeschreibungApi(instanz).WeglisteAsync();
        var wege = dokument.EnumerateArray().Where(weg =>
            weg.GetProperty("pfad").GetString()!.StartsWith(BeschreibungApi.Boardloeschweg, StringComparison.Ordinal)).ToArray();
        Assert.That(wege, Has.Length.GreaterThanOrEqualTo(17));
        foreach (var weg in wege)
        {
            var methode = new HttpMethod(weg.GetProperty("methode").GetString()!);
            var pfad = weg.GetProperty("pfad").GetString()!;
            var rumpf = Boardbeispiel(methode, pfad);
            var bezug = await RufeBoardwegAsync(methode, pfad, Unbekannt, rumpf, cookie, key);
            var antwort = await RufeBoardwegAsync(methode, pfad, slug, rumpf, cookie, key);
            var istSitzungswegMitKey = key is not null && weg.GetProperty("zugangsgrenze").GetString() == "sitzung";
            var kreiszuordnungOhneSuperadmin = !superadmin && pfad.EndsWith("/nummernkreis", StringComparison.Ordinal);
            var status = 404;
            if (istSitzungswegMitKey || kreiszuordnungOhneSuperadmin)
            {
                status = 403;
            }

            PruefeGleicheAntwort(antwort, bezug, status, $"{methode} {pfad}");
        }
    }

    // R00158, ADR-0112: die Aufgabe auf dem zweiten Board bleibt lesbar, aber der Kreis des gelöschten Boards gehört dem, der dieses Board sah: wer es nie sah (hier tk, nur auf
    // „bau“), liest die Aufgabe über die Guid ohne Nummer, und die Rautenform des Kreises antwortet wie für einen Kreis, den es nicht gibt. Der Superadmin sieht jeden Kreis.
    public async Task PruefeAufgabeOhneKreisAsync(string cookie, string superadmin, Guid aufgabe, string nummer, string[] boardadressen)
    {
        var api = new AufgabeApi(instanz);
        using var dokument = LiesJson(await api.LiesAsync(cookie, aufgabe.ToString("D")), 200);
        var antwort = dokument.RootElement;
        Assert.That(antwort.GetProperty("nummer").ValueKind, Is.EqualTo(JsonValueKind.Null), "tk sieht den Kreis des gelöschten Boards nicht");
        var boards = antwort.GetProperty("boards").EnumerateArray();
        Assert.That(boards.Select(board => board.GetProperty("slug").GetString()), Is.EqualTo(boardadressen));
        PruefeGleicheAntwort(await LiesAufgabeAsync(nummer, cookie, null), await LiesAufgabeAsync($"{slug}#99", cookie, null), 404, "Kreis des gelöschten Boards wie unbekannter Kreis");

        using var ueberSuperadmin = LiesJson(await api.LiesAsync(superadmin, aufgabe.ToString("D")), 200);
        Assert.That(ueberSuperadmin.RootElement.GetProperty("nummer").GetProperty("anzeige").GetString(), Is.EqualTo(nummer), "der Superadmin sieht jeden Kreis");
        using var ueberNummer = LiesJson(await LiesAufgabeAsync(nummer, superadmin, null), 200);
        Assert.That(ueberNummer.RootElement.GetRawText(), Is.EqualTo(ueberSuperadmin.RootElement.GetRawText()));
    }

    public async Task PruefeNurHierAufgabeVerborgenAsync(Guid aufgabe, string nummer, string? cookie, string? key)
    {
        var bezug = await LiesAufgabeAsync($"{slug}#99", cookie, key);
        foreach (var adresse in new[] { nummer, aufgabe.ToString("D") })
        {
            var antwort = await LiesAufgabeAsync(adresse, cookie, key);
            PruefeGleicheAntwort(antwort, bezug, 404, "Aufgabe ohne sichtbaren Platz");
        }
    }

    // ADR-0123 Nachtrag (PO #128): eine Aufgabe nur auf gelöschtem Board ist „ohne Board“. Ihr Anleger (seine Rechtezeile bleibt) und der Superadmin lesen sie über die GUID, `boards`
    // ist leer. Die Adresse über Kreis und Nummer folgt der Kreissichtbarkeit (ADR-0112): der Kreis eines gelöschten Boards ist nur dem Superadmin sichtbar, dem Anleger bleibt sie 404.
    public async Task PruefeAufgabeOhneBoardLesbarAsync(Guid aufgabe, string nummer, bool nummernwegOffen, string? cookie, string? key)
    {
        var bezug = await LiesAufgabeAsync($"{slug}#99", cookie, key);
        var ueberGuid = await LiesAufgabeAsync(aufgabe.ToString("D"), cookie, key);
        Assert.That(ueberGuid.Status, Is.EqualTo(200), ueberGuid.Inhalt);
        using (var bild = JsonDocument.Parse(ueberGuid.Inhalt))
        {
            Assert.That(bild.RootElement.GetProperty("boards").GetArrayLength(), Is.Zero, "die Antwort nennt das gelöschte Board nicht");
        }

        var ueberNummer = await LiesAufgabeAsync(nummer, cookie, key);
        if (nummernwegOffen)
        {
            Assert.That(ueberNummer.Status, Is.EqualTo(200), ueberNummer.Inhalt);
        }
        else
        {
            PruefeGleicheAntwort(ueberNummer, bezug, 404, "Aufgabe ohne Board über Kreis und Nummer des gelöschten Boards");
        }
    }

    // Der Anleger ändert seine Aufgabe ohne Board (Titel, Fortschritt); jeder Weg gelingt.
    public async Task PruefeAnlegerSchreibtAufgabeOhneBoardAsync(Guid aufgabe, string? cookie, string? key)
    {
        var titel = await SendeAufgabenwegAsync(HttpMethod.Patch, aufgabe, "", """{"titel":"Vom Anleger geändert"}""", cookie, key);
        Assert.That(titel.Status, Is.EqualTo(200), titel.Inhalt);
        var fortschritt = await SendeAufgabenwegAsync(HttpMethod.Put, aufgabe, "/fortschritt", """{"prozent":42}""", cookie, key);
        Assert.That(fortschritt.Status, Is.InRange(200, 299), fortschritt.Inhalt);
    }

    public async Task PruefeStromUndAnlegenWieUnbekanntAsync(string? cookie, string? key)
    {
        var erwartet = await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/ereignisse?board={Unbekannt}",
            Cookie: cookie, Autorisierung: key, KoerperbytesLesen: true));
        var antwort = await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/ereignisse?board={slug}",
            Cookie: cookie, Autorisierung: key, KoerperbytesLesen: true));
        PruefeGleicheAntwort(antwort, erwartet, 404, "Strom");

        var anlegen = await SendeAufgabenanlageAsync(slug, cookie, key);
        var unbekannt = await SendeAufgabenanlageAsync(Unbekannt, cookie, key);
        PruefeGleicheAntwort(anlegen, unbekannt, 404, "Aufgabe anlegen");
    }

    private Task<Apiantwort> LiesAufgabeAsync(string adresse, string? cookie, string? key) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/aufgaben/{Uri.EscapeDataString(adresse)}",
            Cookie: cookie, Autorisierung: key, KoerperbytesLesen: true));

    private Task<Apiantwort> SendeAufgabenanlageAsync(string board, string? cookie, string? key)
    {
        var anlage = JsonSerializer.Serialize(new { titel = "Neue Karte", board });
        return instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/aufgaben", anlage, "application/json",
            Cookie: cookie, Autorisierung: key, KoerperbytesLesen: true));
    }

    public async Task PruefeAbweisungAsync(string? cookie, string? key, int status, string grund)
    {
        foreach (var (methode, zusatz) in new[] { (HttpMethod.Delete, ""), (HttpMethod.Get, "/loeschfolgen") })
        {
            var antwort = await SendeAsync(methode, slug, zusatz, cookie, key);
            BoardApi.PruefeTitelabweisung(antwort, status, grund);
            if (status != 403 || key is not null)
            {
                await PruefeWieUnbekanntAsync(methode, zusatz, cookie, key, status);
            }
        }
    }

    public async Task PruefeSitzungFehltAsync(string cookie)
    {
        foreach (var (methode, zusatz) in new[] { (HttpMethod.Delete, ""), (HttpMethod.Get, "/loeschfolgen") })
        {
            var ohneSitzung = await SendeAsync(methode, Unbekannt, zusatz, null);
            var ungueltig = await SendeAsync(methode, slug, zusatz, cookie);
            PruefeGleicheAntwort(ungueltig, ohneSitzung, 401, $"{methode} ohne gültige Sitzung");
        }
    }

    public async Task PruefeStroemeAsync(string mira, string tom, string superadmin, string key)
    {
        using var mi = await instanz.OeffneStromAsync($"/api/ereignisse?board={slug}", mira, null, 20);
        using var tk = await instanz.OeffneStromAsync($"/api/ereignisse?board={slug}", tom, null, 20);
        using var sa = await instanz.OeffneStromAsync($"/api/ereignisse?board={slug}", superadmin, null, 20);
        using var agent = await instanz.OeffneStromAsync($"/api/ereignisse?board={slug}", null, key, 20);
        using var bau = await instanz.OeffneStromAsync("/api/ereignisse?board=bau", tom, null, 20);
        using var leer = await instanz.OeffneStromAsync("/api/ereignisse?board=leer", mira, null, 20);
        var schluesse = new[] { mi, tk, sa, agent }.Select(LiesSchlussUndEndeAsync).ToArray();
        var weckruf = bau.LiesNaechstenAsync();
        var keinWeckruf = leer.LiesNaechstenAsync();
        Assert.That(schluesse.All(schluss => !schluss.IsCompleted), Is.True);

        await LoescheAsync(mira);

        await Task.WhenAll(schluesse).WaitAsync(TimeSpan.FromSeconds(1));
        var rahmen = await weckruf.WaitAsync(TimeSpan.FromSeconds(1));
        Assert.That(rahmen?.Art, Is.EqualTo("board.platz-entfernt"));
        using var daten = JsonDocument.Parse(rahmen!.Daten);
        Assert.That(daten.RootElement.EnumerateObject().Select(feld => feld.Name),
            Is.EquivalentTo(new[] { "id", "art", "board", "zeit" }));
        Assert.That(daten.RootElement.GetProperty("board").GetString(), Is.EqualTo("bau"));

        var boards = new BoardApi(instanz);
        BoardApi.PruefeTitelantwort(await boards.SetzeTitelAsync("bau", mira, """{"titel":"Bau neu"}"""), "bau", "Bau neu");
        Assert.That((await bau.LiesNaechstenAsync().WaitAsync(TimeSpan.FromSeconds(3)))?.Art, Is.EqualTo("board.umbenannt"));
        BoardApi.PruefeTitelantwort(await boards.SetzeTitelAsync("leer", mira, """{"titel":"Leer neu"}"""), "leer", "Leer neu");
        Assert.That((await keinWeckruf.WaitAsync(TimeSpan.FromSeconds(3)))?.Art, Is.EqualTo("board.umbenannt"));
    }

    public async Task PruefeLoeschenMitRumpfAsync(string cookie, string typ, bool gestueckelt, int status)
    {
        var rumpf = "{".PadRight(64 * 1024);
        var antwort = await instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, $"/api/boards/{slug}", rumpf, typ,
            Cookie: cookie, Gestueckelt: gestueckelt));
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
    }

    public async Task PruefeAdresseBleibtBelegtAsync(string cookie)
    {
        var rumpf = JsonSerializer.Serialize(new { titel });
        var anlegen = new Apianfrage(HttpMethod.Post, "/api/boards", rumpf, "application/json", Cookie: cookie, KoerperbytesLesen: true);
        var kopieren = anlegen with { Pfad = "/api/boards/bau/kopien" };
        var aktiv = await instanz.SendeAsync(anlegen);
        using var konflikt = LiesJson(aktiv, 409);
        Assert.That(konflikt.RootElement.GetProperty("fehler").GetString(), Is.EqualTo("board.adresse-vergeben"));
        Assert.That(konflikt.RootElement.GetProperty("slug").GetString(), Is.EqualTo(slug));
        var kopieAktiv = await instanz.SendeAsync(kopieren);
        Assert.That(kopieAktiv.Status, Is.EqualTo(409), kopieAktiv.Inhalt);
        var archiv = new BoardarchivApi(instanz, cookie);
        await archiv.ArchiviereAsync(slug, titel);
        PruefeGleicheAntwort(await instanz.SendeAsync(anlegen), aktiv, 409, "archiviert");
        PruefeGleicheAntwort(await instanz.SendeAsync(kopieren), kopieAktiv, 409, "archiviertes Kopierziel");
        await LoescheAsync(cookie);
        PruefeGleicheAntwort(await instanz.SendeAsync(anlegen), aktiv, 409, "gelöscht");
        PruefeGleicheAntwort(await instanz.SendeAsync(kopieren), kopieAktiv, 409, "gelöschtes Kopierziel");
    }

    public async Task PruefeFremdeHerkunftAsync(string cookie)
    {
        (string? Herkunft, string? Abrufstelle)[] varianten =
        [
            ("https://andere-instanz.example", null), ("null", null), ("keine-adresse", null),
            (null, "cross-site"), (null, "same-site")
        ];
        foreach (var (herkunft, abrufstelle) in varianten)
        {
            var anfrage = new Apianfrage(HttpMethod.Delete, $"/api/boards/{slug}",
                Cookie: cookie, Herkunft: herkunft, AbrufStelle: abrufstelle);
            var antwort = await instanz.SendeAsync(anfrage);
            BoardApi.PruefeTitelabweisung(antwort, 403, "herkunft.unzulaessig");
        }
    }

    public async Task PruefeSchreibenOhneBoardAsync(Guid aufgabe, string? cookie, string? key)
    {
        var unbekannt = Guid.NewGuid();
        (HttpMethod Methode, string Zusatz, string? Rumpf)[] wege =
        [
            (HttpMethod.Patch, "", """{"titel":"Geänderter Titel"}"""),
            (HttpMethod.Post, "/kommentare", """{"text":"Kommentar"}"""),
            (HttpMethod.Post, "/teilaufgaben", JsonSerializer.Serialize(new { id = Guid.NewGuid(), text = "Teilaufgabe" })),
            (HttpMethod.Put, "/zustaendige/jb", null),
            (HttpMethod.Put, "/signale/probe", null),
            (HttpMethod.Put, "/fortschritt", """{"prozent":42}""")
        ];
        foreach (var weg in wege)
        {
            var antwort = await SendeAufgabenwegAsync(weg.Methode, aufgabe, weg.Zusatz, weg.Rumpf, cookie, key);
            var bezug = await SendeAufgabenwegAsync(weg.Methode, unbekannt, weg.Zusatz, weg.Rumpf, cookie, key);
            PruefeGleicheAntwort(antwort, bezug, 404, $"{weg.Methode} Aufgabe{weg.Zusatz}");
        }
    }

    public async Task PruefeBewegenAufGeloeschtesBoardAsync(Guid aufgabe, string? cookie, string? key)
    {
        var rumpf = JsonSerializer.Serialize(new { aufgabe, spalte = 1, index = 0 });
        var antwort = await RufeBoardwegAsync(HttpMethod.Post, "/api/boards/{slug}/bewegen", slug, rumpf, cookie, key);
        var bezug = await RufeBoardwegAsync(HttpMethod.Post, "/api/boards/{slug}/bewegen", Unbekannt, rumpf, cookie, key);
        PruefeGleicheAntwort(antwort, bezug, 404, "Karte bewegen");
    }

    public async Task<int> LegeTeilaufgabeAsync(Guid aufgabe, Guid teilaufgabe, string cookie)
    {
        var rumpf = JsonSerializer.Serialize(new { id = teilaufgabe, text = "Teilaufgabe für die Ausgliederungsprobe" });
        var antwort = await SendeAufgabenwegAsync(HttpMethod.Post, aufgabe, "/teilaufgaben", rumpf, cookie, null);
        using var angelegt = LiesJson(antwort, 201);
        return angelegt.RootElement.GetProperty("version").GetInt32();
    }

    public async Task PruefeAusgliedernAufGeloeschtesBoardAsync(Guid aufgabe, Guid teilaufgabe, int version, string? cookie, string? key)
    {
        var zusatz = $"/teilaufgaben/{teilaufgabe:D}/ausgliedern";
        var ziel = JsonSerializer.Serialize(new { board = slug, version });
        var anderesZiel = JsonSerializer.Serialize(new { board = Unbekannt, version });
        var antwort = await SendeAufgabenwegAsync(HttpMethod.Post, aufgabe, zusatz, ziel, cookie, key);
        var bezug = await SendeAufgabenwegAsync(HttpMethod.Post, aufgabe, zusatz, anderesZiel, cookie, key);
        PruefeGleicheAntwort(antwort, bezug, 404, "Teilaufgabe ausgliedern");
    }

    private Task<Apiantwort> SendeAufgabenwegAsync(HttpMethod methode, Guid aufgabe, string zusatz, string? rumpf,
        string? cookie, string? key) =>
        instanz.SendeAsync(new Apianfrage(methode, $"/api/aufgaben/{aufgabe:D}{zusatz}", rumpf, "application/json",
            Cookie: cookie, Autorisierung: key, KoerperbytesLesen: true));

    private static async Task LiesSchlussUndEndeAsync(Stromoeffnung strom)
    {
        var rahmen = await strom.LiesNaechstenAsync();
        Assert.That(rahmen?.Art, Is.EqualTo("zugriff.beendet"));
        Assert.That(rahmen?.Daten, Is.EqualTo("{}"));
        Assert.That(await strom.LiesNaechstenAsync(), Is.Null);
    }

    private async Task PruefeWieUnbekanntAsync(HttpMethod methode, string zusatz, string? cookie, string? key, int status)
    {
        var erwartet = await SendeAsync(methode, Unbekannt, zusatz, cookie, key);
        var antwort = await SendeAsync(methode, slug, zusatz, cookie, key);
        PruefeGleicheAntwort(antwort, erwartet, status, $"{methode} {zusatz}");
    }

    private static void PruefeGleicheAntwort(Apiantwort antwort, Apiantwort erwartet, int status, string weg)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), $"{weg}: {antwort.Inhalt}");
        Assert.That(antwort.Status, Is.EqualTo(erwartet.Status));
        Assert.That(antwort.Koerperbytes.ToArray(), Is.EqualTo(erwartet.Koerperbytes.ToArray()));
        Assert.That(antwort.Kopfzeilen.Where(OhneDatum), Is.EquivalentTo(erwartet.Kopfzeilen.Where(OhneDatum)));
    }

    private Task<Apiantwort> RufeBoardwegAsync(HttpMethod methode, string pfad, string adresse, string? rumpf, string? cookie, string? key)
    {
        var beispiel = pfad.Replace("{slug}", adresse, StringComparison.Ordinal).Replace("{id:int}", "1", StringComparison.Ordinal)
            .Replace("{id}", "1", StringComparison.Ordinal).Replace("{kuerzel}", "jb", StringComparison.Ordinal)
            .Replace("{schluessel}", "bug", StringComparison.Ordinal);
        Assert.That(beispiel, Does.Not.Contain("{"), $"{methode} {pfad}: ein Platzhalter ohne formgültigen Beispielwert");
        return instanz.SendeAsync(new Apianfrage(methode, beispiel, rumpf, "application/json",
            Cookie: cookie, Autorisierung: key, KoerperbytesLesen: true));
    }

    private static string? Boardbeispiel(HttpMethod methode, string pfad) => (methode.Method, pfad) switch
    {
        ("POST", "/api/boards/{slug}/bewegen") => """{"aufgabe":"0d9a3f10-7b6c-4c53-9a1d-2c2f4d0a1b11","spalte":1,"index":0}""",
        ("POST", "/api/boards/{slug}/ziehen") => """{"von":"Zu erledigen"}""",
        ("POST", "/api/boards/{slug}/kopien") => """{"titel":"Probekopie"}""",
        ("PUT", "/api/boards/{slug}/info") => """{"text":"Probe","version":1}""",
        ("PUT", "/api/boards/{slug}/titel") => """{"titel":"Probetitel"}""",
        ("PUT", "/api/boards/{slug}/rechte/{kuerzel}") => """{"stufe":"eingeladen"}""",
        ("PUT", "/api/boards/{slug}/nummernkreis") => """{"kreis":"eigen"}""",
        _ => null
    };

    private Task<Apiantwort> SendeAsync(HttpMethod methode, string adresse, string zusatz, string? cookie, string? key = null) =>
        instanz.SendeAsync(new Apianfrage(methode, $"/api/boards/{adresse}{zusatz}", Cookie: cookie,
            Autorisierung: key, KoerperbytesLesen: true));

    private static bool OhneDatum(string kopf) => !kopf.StartsWith("date:", StringComparison.OrdinalIgnoreCase);

    private static JsonDocument LiesJson(Apiantwort antwort, int status)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        return JsonDocument.Parse(antwort.Inhalt);
    }

    private static void PruefeZahlen(JsonElement antwort)
    {
        Assert.That(antwort.GetProperty("karten").GetInt32(), Is.EqualTo(3));
        Assert.That(antwort.GetProperty("nurHier").GetInt32(), Is.EqualTo(2));
    }
}
