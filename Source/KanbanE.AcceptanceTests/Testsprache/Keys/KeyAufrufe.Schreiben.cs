using System.Collections.Immutable;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

internal sealed partial class KeyAufrufe
{
    private static readonly ImmutableArray<string> Schreibwege =
    [
        "POST /api/boards", "POST /api/boards/{slug}/bewegen", "PUT /api/boards/{slug}/info", "POST /api/aufgaben", "PATCH /api/aufgaben/{guid}",
        "PUT /api/aufgaben/{guid}/herkunft/{element}", "DELETE /api/aufgaben/{guid}/herkunft/{element}", "PUT /api/aufgaben/{guid}/signale/{schluessel}",
        "DELETE /api/aufgaben/{guid}/signale/{schluessel}", "PUT /api/aufgaben/{guid}/zustaendige/{kuerzel}",
        "DELETE /api/aufgaben/{guid}/zustaendige/{kuerzel}", "POST /api/aufgaben/{guid}/kommentare", "POST /api/aufgaben/{guid}/teilaufgaben",
        "PATCH /api/aufgaben/{guid}/teilaufgaben/{id}", "DELETE /api/aufgaben/{guid}/teilaufgaben/{id}", "POST /api/aufgaben/{guid}/teilaufgaben/entfernen",
        "POST /api/aufgaben/{guid}/teilaufgaben/wiederherstellen", "POST /api/aufgaben/{guid}/teilaufgaben/{id}/ausgliedern", "POST /api/personen"
    ];

    public static IReadOnlyList<string> NeunzehnSchreibwege => Schreibwege;

    // Spielt alle 19 Schreibwege in einer Reihenfolge, in der jeder sein Ziel findet (Teilaufgabe: anlegen, ändern, entfernen, wiederherstellen,
    // ausgliedern). Die Folge der (Status, Fehlercode)-Paare ist der Vergleich zwischen Key und Sitzung.
    public async Task<IReadOnlyList<string>> SpieleDieSchreibwegeAsync(Ziel ziel, string? bearer, string? cookie, string kuerzel)
    {
        var folge = new List<string>();
        async Task<Apiantwort> Schritt(string weg, string methode, string pfad, string? inhalt)
        {
            var antwort = await RufeAsync(methode, pfad, bearer, cookie, inhalt);
            folge.Add($"{weg}: {antwort.Status} {FehlercodeOderLeer(antwort)}");
            return antwort;
        }

        await Schritt(Schreibwege[0], "POST", "/api/boards", Koerper(new { titel = "Agentenboard " + kuerzel }));
        var angelegt = await Schritt(Schreibwege[3], "POST", "/api/aufgaben", Koerper(new { titel = "Release prüfen", board = ziel.Slug, spalte = ziel.Spalte }));
        var aufgabe = ziel.Aufgabe;
        if (angelegt.Status == 201)
        {
            aufgabe = IdAus(angelegt);
        }

        var a = $"/api/aufgaben/{aufgabe}";
        await Schritt(Schreibwege[4], "PATCH", a, Koerper(new { beschreibung = "## Probe" }));
        await Schritt(Schreibwege[11], "POST", a + "/kommentare", Koerper(new { text = "Läuft" }));
        var teil = await Schritt(Schreibwege[12], "POST", a + "/teilaufgaben", Koerper(new { text = "Probe" }));
        var zweite = await Schritt(Schreibwege[12], "POST", a + "/teilaufgaben", Koerper(new { text = "Zweite" }));
        var teilId = TeilIdAus(teil);
        var zweiteId = TeilIdAus(zweite);
        await Schritt(Schreibwege[14], "DELETE", $"{a}/teilaufgaben/{zweiteId}?version=1", null);
        await Schritt(Schreibwege[13], "PATCH", $"{a}/teilaufgaben/{teilId}", Koerper(new { text = "Geänderte Probe" }));
        await Schritt(Schreibwege[15], "POST", a + "/teilaufgaben/entfernen", $"{{\"teilaufgaben\":[{{\"id\":\"{teilId}\",\"version\":2}}]}}");
        await Schritt(Schreibwege[16], "POST", a + "/teilaufgaben/wiederherstellen", $"{{\"teilaufgaben\":[\"{teilId}\"]}}");
        await Schritt(Schreibwege[17], "POST", $"{a}/teilaufgaben/{teilId}/ausgliedern", Koerper(new { board = ziel.Slug, version = 3 }));
        await Schritt(Schreibwege[1], "POST", $"/api/boards/{ziel.Slug}/bewegen", Koerper(new { aufgabe, spalte = ziel.Weiter }));
        await Schritt(Schreibwege[2], "PUT", $"/api/boards/{ziel.Slug}/info", Koerper(new { text = "Factory läuft" }));
        await Schritt(Schreibwege[5], "PUT", a + "/herkunft/kd:probe", null);
        await Schritt(Schreibwege[6], "DELETE", a + "/herkunft/kd:probe", null);
        await Schritt(Schreibwege[7], "PUT", a + "/signale/probe", null);
        await Schritt(Schreibwege[8], "DELETE", a + "/signale/probe", null);
        await Schritt(Schreibwege[9], "PUT", a + "/zustaendige/mi", null);
        await Schritt(Schreibwege[10], "DELETE", a + "/zustaendige/mi", null);
        await Schritt(Schreibwege[18], "POST", "/api/personen", Koerper(new { kuerzel, name = "Agent " + kuerzel, art = "agent" }));
        Assert.That(Schreibwege.Length, Is.EqualTo(19));
        return folge;
    }

    // K10, K11, K12, A2: mit dem Key antwortet jeder Schreibweg wie mit der Sitzung von mi, auf „Entwicklung“ und auf „Personal“.
    public async Task DannAntwortetJederSchreibwegWieDieSitzungVonMiAsync(Ziel ziel)
    {
        var mi = await MiAsync();
        var vorher = await ZustandAsync();
        var mitKey = await SpieleDieSchreibwegeAsync(ziel, Factory, null, "ka");
        var nachKey = await ZustandAsync();
        var vergleich = ziel;
        if (ziel.Slug == Entwicklung.Slug)
        {
            vergleich = await LegeVergleichsbrettAnAsync();
        }

        var mitSitzung = await SpieleDieSchreibwegeAsync(vergleich, null, mi, "sb");
        Assert.That(mitKey, Is.EqualTo(mitSitzung), "jede Antwort wie mit der Sitzung (Status und Fehlercode)");
        Assert.That(mitKey, Has.None.Contain("anmeldung."), "kein Weg verlangt Sitzung oder Ausweis");
        if (ziel.Slug == FremdesBoard.Slug)
        {
            Assert.That(nachKey.Split('|')[0], Is.EqualTo(vorher.Split('|')[0]), "A2: nichts an „Personal“ geändert");
        }
    }

    // K10: Agentenablauf auf „Entwicklung“ mit den Erfolgsstatus und der handelnden Person in der Historie.
    public async Task DannArbeitetDerAgentAlsMiAufEntwicklungAsync()
    {
        var folge = await SpieleDieSchreibwegeAsync(Entwicklung, Factory, null, "ka");
        Assert.That(folge[0], Is.EqualTo("POST /api/boards: 201 "), "K11: Board anlegen");
        Assert.That(folge[1], Is.EqualTo("POST /api/aufgaben: 201 "));
        Assert.That(folge, Does.Contain("POST /api/boards/{slug}/bewegen: 200 "));
        Assert.That(folge, Does.Contain("PUT /api/boards/{slug}/info: 200 "));
        Assert.That(folge, Does.Contain("POST /api/aufgaben/{guid}/kommentare: 201 "));
        Assert.That(folge[^1], Is.EqualTo("POST /api/personen: 201 "), "K11: Agenten-Person anlegen");
        var titel = (await SichtbareBoardsAsync(Factory, null)).Select(board => board.Titel);
        Assert.That(titel, Does.Contain("Agentenboard ka"));
        var personen = await RufeAsync("GET", "/api/personen?q=ka", Factory);
        Assert.That(personen.Inhalt, Does.Contain("\"kuerzel\":\"ka\""));
        var rechte = await RufeAsync("GET", "/api/boards/agentenboard-ka/rechte", cookie: await MiAsync());
        Assert.That(rechte.Inhalt, Does.Contain("\"mi\"").And.Contain("administrator"), "mi ist Administrator des neuen Boards (PO #49)");
        var historie = await HistorieDerBewegungAsync(Entwicklung);
        Assert.That(historie, Is.EqualTo("mi"), "die Historie nennt mi, nie den Key oder eine fremde Person");
        var stilllegen = await RufeAsync("PUT", "/api/personen/ka/zustand", Factory, inhalt: Koerper(new { zustand = "stillgelegt" }));
        ApiKeyApi.PruefeAbgewiesen(stilllegen, 403, Sitzungskopf);
    }

    // K12, A3, A6: schlägt die Stufe von bearbeiten auf eingeladen um, ist das Schreiben mit dem Key beim nächsten Aufruf 403 wie mit der Sitzung.
    public async Task DannSchlaegtEinStufenwechselAufDasSchreibenDurchAsync()
    {
        var pfad = "/api/aufgaben";
        var koerper = Koerper(new { titel = "Eine Karte", board = Entwicklung.Slug });
        var mi = await MiAsync();
        Assert.That((await RufeAsync("POST", pfad, Factory, inhalt: koerper)).Status, Is.EqualTo(201));
        await SetzeStufeVonMiAufEntwicklungAsync(1);
        var vorher = await ZustandAsync();
        var mitKey = await RufeAsync("POST", pfad, Factory, inhalt: koerper);
        var mitSitzung = await RufeAsync("POST", pfad, cookie: mi, inhalt: koerper);
        Assert.That((mitKey.Status, Fehlercode(mitKey)), Is.EqualTo((403, "recht.fehlt")));
        PruefeGleich(mitKey, mitSitzung, "eingeladen schreibt nicht");
        Assert.That(await ZustandAsync(), Is.EqualTo(vorher), "nichts angelegt");
        Assert.That((await RufeAsync("GET", $"/api/boards/{Entwicklung.Slug}", Factory)).Status, Is.EqualTo(200), "Lesen bleibt");
        await SetzeStufeVonMiAufEntwicklungAsync(2);
        Assert.That((await RufeAsync("POST", pfad, Factory, inhalt: koerper)).Status, Is.EqualTo(201));
    }

    // A9, K14: ein Aufrufer bestimmt nie, wer handelt; Zusatzfelder ändern nichts an Antwort, Zuständigen, Rechten und Historie. Der Kopf X-KanbanE-Wer „ändert nichts“
    // gilt seit R00111 (I0032) nur noch für die Sitzung; mit Key nennt er eine Person oder wird abgewiesen (AlsAgentKopfTests, AlsAgentHandlungTests).
    public async Task DannBestimmtDerKeyNieWerHandeltAsync()
    {
        var mi = await MiAsync();
        var zusatz = new List<KeyValuePair<string, string>> { new("X-KanbanE-Wer", "sa") };
        var aufgabeMitZusatz = Koerper(new
        {
            titel = "Eine", board = Entwicklung.Slug, person = "sa", benutzerId = 1, erstelltVon = "sa", autor = "sa", zustaendig = new[] { "sa" }
        });
        var mitKey = await RufeAsync("POST", "/api/aufgaben", Factory, inhalt: aufgabeMitZusatz);
        var kopfMitKey = await RufeAsync("POST", "/api/aufgaben", Factory, inhalt: aufgabeMitZusatz, zusatzkoepfe: zusatz);
        Assert.That((kopfMitKey.Status, Fehlercode(kopfMitKey)), Is.EqualTo((403, "wer.keine-vertretung")), "mit Key erweitert der Kopf nichts: sa ist ein anderer Mensch");
        var mitSitzung = await RufeAsync("POST", "/api/aufgaben", cookie: mi, inhalt: aufgabeMitZusatz, zusatzkoepfe: zusatz);
        Assert.That(mitKey.Status, Is.EqualTo(mitSitzung.Status), "dieselbe Antwort wie mit der Sitzung: " + mitKey.Inhalt);
        var angelegt = IdAus(mitKey);
        var gelesen = await RufeAsync("GET", $"/api/aufgaben/{angelegt}", Factory);
        using (var dokument = JsonDocument.Parse(gelesen.Inhalt))
        {
            Assert.That(dokument.RootElement.GetProperty("zustaendige").GetArrayLength(), Is.Zero, "kein Zusatzfeld setzt eine Person zuständig");
        }

        var kommentar = await RufeAsync("POST", $"/api/aufgaben/{angelegt}/kommentare", Factory, inhalt: Koerper(new { text = "x", autor = "sa" }));
        var kommentarSitzung = await RufeAsync("POST", $"/api/aufgaben/{angelegt}/kommentare", cookie: mi, inhalt: Koerper(new { text = "x", autor = "sa" }),
            zusatzkoepfe: zusatz);
        Assert.That(kommentar.Status, Is.EqualTo(kommentarSitzung.Status));
        var boardkoerper = Koerper(new { titel = "Eigenes Brett", administrator = "sa", eigentuemer = "sa", rolle = "administrator" });
        var board = await RufeAsync("POST", "/api/boards", Factory, inhalt: boardkoerper);
        var boardSitzung = await RufeAsync("POST", "/api/boards", cookie: mi, inhalt: boardkoerper.Replace("Eigenes Brett", "Eigenes Brett 2"));
        Assert.That(board.Status, Is.EqualTo(boardSitzung.Status));
        var rechte = await RufeAsync("GET", "/api/boards/eigenes-brett/rechte", cookie: mi);
        Assert.That(RechteApi.Rechte(rechte).Select(recht => (recht["kuerzel"], recht["stufe"])), Is.EqualTo(new[] { ("mi", "administrator") }),
            "mi ist Administrator, sonst niemand");
        var bewegt = await RufeAsync("POST", $"/api/boards/{Entwicklung.Slug}/bewegen", Factory,
            inhalt: Koerper(new { aufgabe = angelegt, spalte = Entwicklung.Weiter }));
        Assert.That(bewegt.Status, Is.EqualTo(200));
        var wechsel = await Bewegungshistorie.LiesEinzigenWechselAsync(_welt.Testdatenbank, angelegt);
        Assert.That(wechsel.Person, Is.EqualTo("mi"), "die Historie nennt mi, nie die Person aus dem Zusatzfeld");
    }

    // K14, D2, B10: Herkunftsprüfung, Typ und Größe wie mit der Sitzung; ein fremder Origin ist auch mit Key 403.
    public async Task DannGeltenHerkunftTypUndGroesseWieBeiDerSitzungAsync()
    {
        var mi = await MiAsync();
        var koerper = Koerper(new { titel = "Herkunft", board = Entwicklung.Slug });
        var vorher = await ZustandAsync();
        foreach (var herkunft in new[] { "https://boese.example", "http://localhost:1" })
        {
            var mitKey = await RufeAsync("POST", "/api/aufgaben", Factory, inhalt: koerper, herkunft: herkunft);
            var mitSitzung = await RufeAsync("POST", "/api/aufgaben", cookie: mi, inhalt: koerper, herkunft: herkunft);
            Assert.That((mitKey.Status, Fehlercode(mitKey)), Is.EqualTo((403, "herkunft.unzulaessig")), herkunft);
            PruefeGleich(mitKey, mitSitzung, herkunft);
        }

        Assert.That(await ZustandAsync(), Is.EqualTo(vorher));
        var gross = new string('a', 20 * 1024);
        foreach (var weg in new[] { "/api/aufgaben", "/api/boards" })
        {
            var keyGross = await RufeAsync("POST", weg, Factory, inhalt: gross);
            var sitzungGross = await RufeAsync("POST", weg, cookie: mi, inhalt: gross);
            Assert.That(keyGross.Status, Is.EqualTo(413), weg);
            PruefeGleich(keyGross, sitzungGross, weg + " zu groß");
            var keyTyp = await RufeAsync("POST", weg, Factory, inhalt: koerper, typ: "text/plain");
            var sitzungTyp = await RufeAsync("POST", weg, cookie: mi, inhalt: koerper, typ: "text/plain");
            Assert.That(keyTyp.Status, Is.EqualTo(415), weg);
            PruefeGleich(keyTyp, sitzungTyp, weg + " falscher Typ");
        }

        // C11, A1: auf fremdem Board kein Unterschied, der die Rechtelage verrät — 404 in allen drei Fällen.
        var fremd = $"/api/aufgaben/{FremdesBoard.Aufgabe}";
        foreach (var (inhalt, typ) in new[] { ("{", Json), (gross, Json), ("x", "text/plain") })
        {
            var antwort = await RufeAsync("PATCH", fremd, Factory, inhalt: inhalt, typ: typ);
            var sitzung = await RufeAsync("PATCH", fremd, cookie: mi, inhalt: inhalt, typ: typ);
            PruefeGleich(antwort, sitzung, "fremdes Board mit " + typ);
        }
    }

    // A4, A5: ein Elternobjekt aus einem fremden Board im Pfad oder im Körper öffnet nichts — dieselbe Abweisung wie mit der Sitzung, nichts geändert.
    public async Task DannVermischtKeinFremdesElternobjektAsync()
    {
        var mi = await MiAsync();
        var vorher = await ZustandAsync();
        var fremd = FremdesBoard;
        (string Methode, string Pfad, string? Inhalt)[] aufrufe =
        [
            ("GET", $"/api/boards/{Entwicklung.Slug}/spalten/{fremd.Spalte}/karten", null),
            ("POST", $"/api/boards/{Entwicklung.Slug}/bewegen", Koerper(new { aufgabe = fremd.Aufgabe, spalte = fremd.Weiter })),
            ("POST", $"/api/boards/{Entwicklung.Slug}/bewegen", Koerper(new { aufgabe = Entwicklung.Aufgabe, spalte = fremd.Weiter })),
            ("PATCH", $"/api/aufgaben/{fremd.Aufgabe}", Koerper(new { titel = "Übernommen", board = Entwicklung.Slug })),
            ("POST", $"/api/aufgaben/{fremd.Aufgabe}/teilaufgaben/{Guid.NewGuid()}/ausgliedern", Koerper(new { board = Entwicklung.Slug, version = 1 })),
            ("POST", $"/api/aufgaben/{Entwicklung.Aufgabe}/teilaufgaben/{Guid.NewGuid()}/ausgliedern", Koerper(new { board = fremd.Slug, version = 1 })),
            ("PUT", $"/api/boards/{fremd.Slug}/info", Koerper(new { text = "Übernommen" })),
            ("POST", "/api/aufgaben", Koerper(new { titel = "Eingeschleust", board = fremd.Slug, spalte = fremd.Spalte }))
        ];
        foreach (var (methode, pfad, inhalt) in aufrufe)
        {
            var mitKey = await RufeAsync(methode, pfad, Factory, inhalt: inhalt);
            var mitSitzung = await RufeAsync(methode, pfad, cookie: mi, inhalt: inhalt);
            Assert.That(mitKey.Status, Is.GreaterThanOrEqualTo(400), $"{methode} {pfad}");
            PruefeGleich(mitKey, mitSitzung, $"{methode} {pfad}");
        }

        Assert.That(await ZustandAsync(), Is.EqualTo(vorher), "nichts bewegt, nichts geändert");
    }

    // K15, A10: mit Key nur Agenten; art „human“ ist 403, nichts angelegt; mit Sitzung unverändert.
    public async Task DannLegtDerKeyNurAgentenAnAsync()
    {
        var mi = await MiAsync();
        var vorher = await ZustandAsync();
        var mensch = Koerper(new { kuerzel = "lb", name = "Lena Berg", art = "human" });
        var mitKey = await RufeAsync("POST", "/api/personen", Factory, inhalt: mensch);
        ApiKeyApi.PruefeAbgewiesen(mitKey, 403, Sitzungskopf);
        Assert.That(await ZustandAsync(), Is.EqualTo(vorher), "nichts angelegt");
        Assert.That((await RufeAsync("GET", "/api/personen?q=lb", Factory)).Inhalt, Does.Not.Contain("\"lb\""));
        var kaputterMensch = await RufeAsync("POST", "/api/personen", Factory, inhalt: Koerper(new { kuerzel = "x", name = "", art = "human" }));
        ApiKeyApi.PruefeAbgewiesen(kaputterMensch, 403, Sitzungskopf);
        var mitSitzung = await RufeAsync("POST", "/api/personen", cookie: mi, inhalt: mensch);
        Assert.That(mitSitzung.Status, Is.EqualTo(201), "Bestand: mit Sitzung unverändert");
        var vergeben = await RufeAsync("POST", "/api/personen", Factory, inhalt: Koerper(new { kuerzel = "lb", name = "Anderer", art = "agent" }));
        ApiKeyApi.PruefeAbgewiesen(vergeben, 409, "person.kuerzel-vergeben");
        var agent = await RufeAsync("POST", "/api/personen", Factory, inhalt: Koerper(new { kuerzel = "entw", name = "Entwickler", art = "agent" }));
        Assert.That(agent.Status, Is.EqualTo(201));
        var admin = await RufeAsync("POST", "/api/personen", Admin, inhalt: Koerper(new { kuerzel = "ent2", name = "Entwickler 2", art = "agent" }));
        Assert.That(admin.Status, Is.EqualTo(201));
    }

    // C9: unter der Passwortpflicht ist jeder Schreibweg mit Key 403 passwort.wechsel-erforderlich; der Zustand bleibt.
    public async Task DannSperrtDiePasswortpflichtAuchDieSchreibwegeAsync()
    {
        var vorher = await ZustandAsync();
        var folge = await SpieleDieSchreibwegeAsync(Entwicklung, Pflicht, null, "pf");
        Assert.That(folge, Is.All.EndsWith(": 403 passwort.wechsel-erforderlich"));
        Assert.That(await ZustandAsync(), Is.EqualTo(vorher));
    }

    // K2, K13, C1: jeder der 19 Schreibwege antwortet auf falsche Ausweise 401 mit dem Schema, gleich der Referenz ohne Ausweis.
    public async Task DannAntwortetJederSchreibwegAufFalscheAusweiseGleichAsync()
    {
        var gueltig = Schluessel(Factory);
        var kaputt = "Bearer " + gueltig[..^1] + (gueltig[^1] == 'A' ? "B" : "A");
        var mi = await MiAsync();
        var vorher = await ZustandAsync();
        var pfade = new Dictionary<string, string>();
        foreach (var weg in Schreibwege)
        {
            var teile = weg.Split(' ');
            var pfad = KanbanE.AcceptanceTests.Testsprache.Api.FalscheMethode.Beispielpfad(teile[1]);
            var referenz = await RufeAsync(teile[0], pfad);
            PruefeAusweis401(referenz, weg + " ohne Ausweis");
            foreach (var (bearer, cookie) in new (string?, string?)[] { ("Basic " + gueltig, null), ("Bearer abc", null), (kaputt, null), (kaputt, mi), ("Bearer\t" + gueltig, null) })
            {
                var antwort = await RufeAsync(teile[0], pfad, bearer, cookie, inhalt: "{");
                PruefeGleich(antwort, referenz, $"{weg} mit {bearer} / {cookie}");
                pfade[weg] = pfad;
            }
        }

        Assert.That(pfade, Has.Count.EqualTo(19));
        Assert.That(await ZustandAsync(), Is.EqualTo(vorher), "nichts geändert");
    }

    // B2, B3, B4, K3: Rechte lesen erfordert eine Sitzung, zum Ändern fehlt mi die Administratorstufe (ADR-0101).
    public async Task DannBleibenAusweisRechteUndInstanzMitKeyZuAsync()
    {
        var vorher = await ZustandAsync();
        var gross = new string('a', 20 * 1024);
        (string Methode, string Pfad, string Bearer)[] wege =
        [
            ("POST", "/api/wer/keys", Factory), ("GET", "/api/wer/keys", Factory), ("PUT", "/api/wer/passwort", Factory), ("PATCH", "/api/wer/vorlieben", Factory),
            ("DELETE", "/api/sitzung", Factory), ("POST", "/api/boards/entwicklung/benutzt", Factory), ("GET", "/api/boards/entwicklung/rechte", Factory),
            ("PUT", "/api/boards/entwicklung/transkripte", Factory), ("DELETE", "/api/boards/entwicklung/transkripte", Factory),
            ("PUT", "/api/personen/entw/zustand", Factory), ("POST", "/api/personen/entw/anmeldung", Factory), ("PUT", "/api/personen/entw/kuerzel", Factory),
            ("GET", "/api/personen/entw/kuerzel-folgen", Factory), ("POST", "/api/benutzer", Admin), ("PUT", "/api/benutzer/mi/passwort", Admin),
            ("POST", "/api/signale", Admin), ("PUT", "/api/ablage", Admin), ("PUT", "/api/transkripte/vorgabe", Admin), ("POST", "/api/git-remotes", Admin),
            ("GET", "/api/benutzer", Admin), ("POST", "/api/einrichtung/ablage", Admin)
        ];
        foreach (var koerper in new[] { null, "{", gross })
        {
            foreach (var (methode, pfad, bearer) in wege)
            {
                var antwort = await RufeAsync(methode, pfad, bearer, inhalt: koerper);
                ApiKeyApi.PruefeAbgewiesen(antwort, 403, Sitzungskopf);
            }

            foreach (var methode in new[] { "PUT", "DELETE" })
            {
                var antwort = await RufeAsync(methode, "/api/boards/entwicklung/rechte/mi", Factory, inhalt: koerper);
                ApiKeyApi.PruefeAbgewiesen(antwort, 403, "recht.fehlt");
            }
        }

        Assert.That(await ZustandAsync(), Is.EqualTo(vorher), "Keys, Rechte, Sitzungen, Personen und Boards unverändert");
        var mi = await MiAsync();
        Assert.That((await RufeAsync("POST", "/api/boards/entwicklung/benutzt", cookie: mi)).Status, Is.EqualTo(204), "Positivkontrolle: mit Sitzung geht es");
    }

    private async Task<string> HistorieDerBewegungAsync(Ziel ziel)
    {
        var neu = await RufeAsync("POST", "/api/aufgaben", Factory, inhalt: Koerper(new { titel = "Historie", board = ziel.Slug, spalte = ziel.Spalte }));
        var id = IdAus(neu);
        var bewegt = await RufeAsync("POST", $"/api/boards/{ziel.Slug}/bewegen", Factory, inhalt: Koerper(new { aufgabe = id, spalte = ziel.Weiter }));
        Assert.That(bewegt.Status, Is.EqualTo(200), bewegt.Inhalt);
        return (await Bewegungshistorie.LiesEinzigenWechselAsync(_welt.Testdatenbank, id)).Person;
    }

    internal static string Koerper(object inhalt) => JsonSerializer.Serialize(inhalt);

    internal static string FehlercodeOderLeer(Apiantwort antwort)
    {
        try
        {
            using var dokument = JsonDocument.Parse(antwort.Inhalt);
            var hatFehler = dokument.RootElement.ValueKind == JsonValueKind.Object && dokument.RootElement.TryGetProperty("fehler", out var fehler);
            if (hatFehler)
            {
                return dokument.RootElement.GetProperty("fehler").GetString() ?? "";
            }
        }
        catch (JsonException)
        {
            return "kein-json";
        }

        return "";
    }

    private static Guid IdAus(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("id").GetGuid();
    }

    private static string TeilIdAus(Apiantwort antwort)
    {
        var hatId = antwort.Status == 201;
        if (!hatId)
        {
            return Guid.Empty.ToString();
        }

        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("id").ToString();
    }
}
