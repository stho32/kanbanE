using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

// Testsprache „Spalten einrichten“ (R00117): Gegeben „Entwicklung“ mit „Zu erledigen“, „In Arbeit“, „Erledigt“; mi Administratorin, tk bearbeitet, jb eingeladen, ab ohne Recht,
// der Superadmin ohne eigenes Recht, mi mit API-Key. Alles über die Wege der Anwendung; Bestände über die Testumgebung.
internal sealed class Spalteneinrichten(Rechtevergabe vergabe) : IAsyncDisposable
{
    private const string Slug = Rechtevergabe.Board;
    private readonly SpaltenApi _api = new(vergabe.Instanz);

    public static async Task<Spalteneinrichten> GegebenEntwicklungAsync()
    {
        var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        try
        {
            await vergabe.GegebenHatAsync("tk", "bearbeiten");
            await vergabe.GegebenHatAsync("jb", "eingeladen");
            return new Spalteneinrichten(vergabe);
        }
        catch
        {
            await vergabe.DisposeAsync();
            throw;
        }
    }

    public Rechtevergabe Vergabe => vergabe;

    public SpaltenApi Api => _api;

    public string Mi => vergabe.Cookie("mi");

    // Der Mensch öffnet die Adresse des Boards und meldet sich an: erst dann zeigt die Oberfläche das Board (ohne „zuletzt benutzt“ stünde dort „Noch kein Board“).
    public async Task<Anmeldeseite> ImBrowserAufEntwicklungAsync(string kuerzel, bool dunkel = false, int breite = 1120)
    {
        var seite = await vergabe.MeldeImBrowserAnAsync(kuerzel, dunkel, breite, false, "/#/board/" + Slug);
        try
        {
            await seite.Boardsicht.IstImZustandAsync("board");
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public async Task<int> IdAsync(string name) => (await _api.LiesAsync(Slug, Mi)).Single(spalte => spalte.Name == name).Id;

    public async Task<string> FolgeAsync() => string.Join('|', (await _api.LiesAsync(Slug, Mi)).Select(spalte => spalte.Name));

    // R00117 F0078/F0079/F0080 im Ablauf: umbenennen, anlegen, ordnen, entfernen mit den Körpern der Antworten.
    public async Task DannGeltenDieVierHandlungenMitIhrenAntwortenAsync()
    {
        var inArbeit = await IdAsync("In Arbeit");

        var umbenannt = await _api.BenenneUmAsync(Slug, inArbeit.ToString(), Mi, """{"name":"Review"}""");
        Assert.That((umbenannt.Status, umbenannt.Inhalt), Is.EqualTo((200, $$"""{"id":{{inArbeit}},"name":"Review"}""")));
        Assert.That(await FolgeAsync(), Is.EqualTo("Zu erledigen|Review|Erledigt"));

        var angelegt = await _api.LegeAnAsync(Slug, Mi, """{"name":"Blockiert"}""");
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var neu = JsonDocument.Parse(angelegt.Inhalt);
        var blockiert = neu.RootElement.GetProperty("id").GetInt32();
        Assert.That(angelegt.Inhalt, Is.EqualTo($$"""{"id":{{blockiert}},"name":"Blockiert","index":3}"""));
        var nachAnlegen = await _api.LiesAsync(Slug, Mi);
        Assert.That(nachAnlegen.Select(spalte => spalte.Name), Is.EqualTo(new[] { "Zu erledigen", "Review", "Erledigt", "Blockiert" }));
        Assert.That(nachAnlegen.Single(spalte => spalte.Abschluss).Name, Is.EqualTo("Blockiert"));

        var nachVorn = await _api.OrdneAsync(Slug, blockiert.ToString(), Mi, """{"index":0}""");
        Assert.That((nachVorn.Status, nachVorn.Inhalt), Is.EqualTo((200, $$"""{"id":{{blockiert}},"index":0}""")));
        var nachHinten = await _api.OrdneAsync(Slug, (await IdAsync("Zu erledigen")).ToString(), Mi, """{"index":9}""");
        Assert.That(nachHinten.Status, Is.EqualTo(200), nachHinten.Inhalt);
        Assert.That(await FolgeAsync(), Is.EqualTo("Blockiert|Review|Erledigt|Zu erledigen"));
        var nochEinmal = await _api.OrdneAsync(Slug, (await IdAsync("Zu erledigen")).ToString(), Mi, """{"index":9}""");
        Assert.That((nochEinmal.Status, nochEinmal.Inhalt), Is.EqualTo((200, nachHinten.Inhalt)));

        var entfernt = await _api.EntferneAsync(Slug, blockiert.ToString(), Mi);
        Assert.That((entfernt.Status, entfernt.Inhalt), Is.EqualTo((204, "")));
        Assert.That(await FolgeAsync(), Is.EqualTo("Review|Erledigt|Zu erledigen"));
        SpaltenApi.PruefeFehler(await _api.EntferneAsync(Slug, blockiert.ToString(), Mi), 404, "spalte.nicht-gefunden");
    }

    public async Task DannGeltenNamensregelnUndEindeutigkeitAsync()
    {
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var spaltenvorher = await Zeilenbestand.DerSpaltenAsync(vergabe.Verbindung);
        foreach (var (rumpf, fehler) in new[]
        {
            ("""{}""", "anfrage.ungueltig"), ("""{"name":5}""", "anfrage.ungueltig"), ("""{"name":null}""", "anfrage.ungueltig"),
            ("""{"name":["a"]}""", "anfrage.ungueltig"), ("""[]""", "anfrage.ungueltig"), ("""{"name":"   "}""", "spalte.name-leer"),
            ("""{"name":""}""", "spalte.name-leer"), (JsonSerializer.Serialize(new { name = new string('a', 101) }), "spalte.name-zu-lang"),
            ("""{"name":"a\nb"}""", "spalte.name-ungueltig"), ("""{"name":"a\u2028b"}""", "spalte.name-ungueltig"),
            ("""{"name":"a\u202eb"}""", "spalte.name-ungueltig"), ("""{"name":"a\u0000b"}""", "spalte.name-ungueltig"),
            ("""{"name":"\ud800"}""", "anfrage.ungueltig"), ("""{"name":"review"}""", "none")
        })
        {
            if (fehler == "none")
            {
                continue;
            }

            var antwort = await _api.LegeAnAsync(Slug, Mi, rumpf);
            SpaltenApi.PruefeFehler(antwort, 400, fehler);
        }

        var inArbeit = (await IdAsync("In Arbeit")).ToString();
        SpaltenApi.PruefeFehler(await _api.BenenneUmAsync(Slug, inArbeit, Mi, """{"name":" "}"""), 400, "spalte.name-leer");
        SpaltenApi.PruefeFehler(await _api.LegeAnAsync(Slug, Mi, """{"name":"ERLEDIGT"}"""), 409, "spalte.name-vergeben");
        SpaltenApi.PruefeFehler(await _api.BenenneUmAsync(Slug, inArbeit, Mi, """{"name":"erledigt"}"""), 409, "spalte.name-vergeben");
        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile");
        Assert.That(await Zeilenbestand.DerSpaltenAsync(vergabe.Verbindung), Is.EqualTo(spaltenvorher));

        var hundertEmoji = string.Concat(Enumerable.Repeat("\\ud83d\\ude00", 100));
        var gross = await _api.LegeAnAsync(Slug, Mi, $$"""{"name":"{{hundertEmoji}}"}""");
        Assert.That(gross.Status, Is.EqualTo(201), gross.Inhalt);
        var getrimmt = await _api.LegeAnAsync(Slug, Mi, """{"name":"  Getrimmt  "}""");
        Assert.That(getrimmt.Inhalt, Does.Contain("\"name\":\"Getrimmt\""));
        var unveraendert = await _api.BenenneUmAsync(Slug, inArbeit, Mi, """{"name":"In Arbeit"}""");
        Assert.That(unveraendert.Status, Is.EqualTo(200), unveraendert.Inhalt);
    }

    public async Task DannGiltDieObergrenzeVon50AktivenSpaltenAsync()
    {
        for (var nummer = 4; nummer <= 50; nummer++)
        {
            var antwort = await _api.LegeAnAsync(Slug, Mi, $$"""{"name":"Spalte {{nummer}}"}""");
            Assert.That(antwort.Status, Is.EqualTo(201), $"{nummer}: {antwort.Inhalt}");
        }

        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        SpaltenApi.PruefeFehler(await _api.LegeAnAsync(Slug, Mi, """{"name":"Einundfünfzigste"}"""), 409, "spalte.zu-viele");
        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher));
        var entfernt = await _api.EntferneAsync(Slug, (await IdAsync("Spalte 50")).ToString(), Mi);
        Assert.That(entfernt.Status, Is.EqualTo(204), entfernt.Inhalt);
        Assert.That((await _api.LegeAnAsync(Slug, Mi, """{"name":"Neu"}""")).Status, Is.EqualTo(201), "entfernte Spalten zählen nicht");
    }

    // Matrix I0075 A1–A9, B1–B5: je Weg dieselben Abweisungen in derselben Reihenfolge; nach jeder keine geschriebene Zeile.
    public async Task DannWerdenAlleVierWegeNachRechtUndAusweisAbgewiesenAsync()
    {
        var inArbeit = (await IdAsync("In Arbeit")).ToString();
        var keyTk = await vergabe.KeyVonAsync("tk");
        var keyXa = await vergabe.KeyVonAsync("xa");
        var wege = new (string Name, Func<string, string?, string?, string?, Task<Apiantwort>> Sende)[]
        {
            ("POST spalten", (slug, cookie, auth, herkunft) => _api.LegeAnAsync(slug, cookie, """{"name":"Neu"}""", autorisierung: auth, herkunft: herkunft)),
            ("PUT name", (slug, cookie, auth, herkunft) => _api.BenenneUmAsync(slug, inArbeit, cookie, """{"name":"Neu"}""", autorisierung: auth, herkunft: herkunft)),
            ("PUT stelle", (slug, cookie, auth, herkunft) => _api.OrdneAsync(slug, inArbeit, cookie, """{"index":0}""", autorisierung: auth, herkunft: herkunft)),
            ("DELETE", (slug, cookie, auth, herkunft) => _api.EntferneAsync(slug, inArbeit, cookie, auth, herkunft))
        };
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var spaltenvorher = await Zeilenbestand.DerSpaltenAsync(vergabe.Verbindung);
        foreach (var (name, sende) in wege)
        {
            SpaltenApi.PruefeFehler(await sende(Slug, null, null, null), 401, "anmeldung.erforderlich");
            SpaltenApi.PruefeFehler(await sende(Slug, "kanbanE.sitzung=erfunden", null, null), 401, "anmeldung.erforderlich");
            // I0046 (ADR-0101): ein Key handelt als sein Benutzer selbst — Sicht (404) vor Recht (403), genau wie mit der Sitzung; der Agent mit Kopf ist in AgentensperreTests.
            var mitKey = await sende(Slug, null, keyTk, null);
            SpaltenApi.PruefeFehler(mitKey, 403, "recht.fehlt");
            var keyUnbekannt = await sende("gibt-es-nicht", null, keyTk, null);
            SpaltenApi.PruefeFehler(keyUnbekannt, 404, "board.nicht-gefunden");
            var keyUnsichtbar = await sende(Slug, null, keyXa, null);
            Assert.That((keyUnsichtbar.Status, keyUnsichtbar.Inhalt), Is.EqualTo((keyUnbekannt.Status, keyUnbekannt.Inhalt)), $"{name}: ein Key ohne Sicht erfährt nichts über die Existenz");
            var keyUndCookie = await sende(Slug, Mi, keyTk, null);
            Assert.That((keyUndCookie.Status, keyUndCookie.Inhalt), Is.EqualTo((mitKey.Status, mitKey.Inhalt)), $"{name}: Key und Cookie — es gilt der Key");
            var unbekannt = await sende("gibt-es-nicht", Mi, null, null);
            SpaltenApi.PruefeFehler(unbekannt, 404, "board.nicht-gefunden");
            foreach (var wer in new[] { "ab", "xa" })
            {
                var verborgen = await sende(Slug, vergabe.Cookie(wer), null, null);
                Assert.That((verborgen.Status, verborgen.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), $"{name}: {wer} sieht das Board nicht");
            }

            foreach (var wer in new[] { "tk", "jb" })
            {
                SpaltenApi.PruefeFehler(await sende(Slug, vergabe.Cookie(wer), null, null), 403, "recht.fehlt");
            }

            SpaltenApi.PruefeFehler(await sende(Slug, Mi, null, "https://boese.example"), 403, "herkunft.unzulaessig");
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile");
        Assert.That(await Zeilenbestand.DerSpaltenAsync(vergabe.Verbindung), Is.EqualTo(spaltenvorher));

        var superadmin = await _api.BenenneUmAsync(Slug, inArbeit, vergabe.Cookie("sa"), """{"name":"Bau"}""");
        Assert.That(superadmin.Status, Is.EqualTo(200), "der Superadmin ohne eigenes Recht richtet ein: " + superadmin.Inhalt);
    }

    // Matrix I0075 B1–B5: eine Spalte eines anderen Boards, eine unbekannte, eine entfernte und eine ungültig geschriebene Id.
    public async Task DannSindFremdeUnbekannteUndEntfernteSpaltenGleichUndUngueltigeIdsAbgewiesenAsync()
    {
        var bau = await vergabe.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/boards", """{"titel":"Bau"}""", "application/json", Cookie: Mi));
        Assert.That(bau.Status, Is.EqualTo(201), bau.Inhalt);
        var fremdeSpalte = (await _api.LiesAsync("bau", Mi))[0].Id.ToString();
        var alt = await _api.LegeAnAsync(Slug, Mi, """{"name":"Alt"}""");
        using var dokument = JsonDocument.Parse(alt.Inhalt);
        var entfernteSpalte = dokument.RootElement.GetProperty("id").GetInt32().ToString();
        Assert.That((await _api.EntferneAsync(Slug, entfernteSpalte, Mi)).Status, Is.EqualTo(204));
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var spaltenvorher = await Zeilenbestand.DerSpaltenAsync(vergabe.Verbindung);

        foreach (var wer in new[] { Mi, vergabe.Cookie("sa") })
        {
            var bezug = new[]
            {
                await _api.BenenneUmAsync(Slug, int.MaxValue.ToString(), wer, """{"name":"Neu"}"""),
                await _api.OrdneAsync(Slug, int.MaxValue.ToString(), wer, """{"index":0}"""),
                await _api.EntferneAsync(Slug, int.MaxValue.ToString(), wer)
            };
            foreach (var id in new[] { fremdeSpalte, entfernteSpalte })
            {
                var antworten = new[]
                {
                    await _api.BenenneUmAsync(Slug, id, wer, """{"name":"Neu"}"""),
                    await _api.OrdneAsync(Slug, id, wer, """{"index":0}"""),
                    await _api.EntferneAsync(Slug, id, wer)
                };
                for (var weg = 0; weg < antworten.Length; weg++)
                {
                    SpaltenApi.PruefeFehler(antworten[weg], 404, "spalte.nicht-gefunden");
                    Assert.That((antworten[weg].Status, antworten[weg].Inhalt), Is.EqualTo((bezug[weg].Status, bezug[weg].Inhalt)),
                        $"Weg {weg}, Id {id}: byte-gleich zu einer nie vergebenen Id");
                }
            }
        }

        var abweichungen = new List<string>();
        foreach (var id in new[] { "abc", "0", "-1", "+1", "01", "1.0", "1e3", "%EF%BC%92", "2147483648", "%20" })
        {
            foreach (var wer in new[] { Mi, vergabe.Cookie("ab") })
            {
                var antworten = new[]
                {
                    await _api.BenenneUmAsync(Slug, id, wer, """{"name":"Neu"}"""),
                    await _api.OrdneAsync(Slug, id, wer, """{"index":0}"""),
                    await _api.EntferneAsync(Slug, id, wer)
                };
                abweichungen.AddRange(antworten.Where(antwort => antwort.Status != 400 || antwort.Inhalt != """{"fehler":"spalte.ungueltig"}""")
                    .Select(antwort => $"Id „{id}“: {antwort.Status} {antwort.Inhalt}"));
            }
        }

        Assert.That(abweichungen, Is.Empty, "eine ungültig geschriebene Id ist 400 spalte.ungueltig vor jeder Abfrage, nie eine andere Spalte, nie 500");

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher));
        Assert.That(await Zeilenbestand.DerSpaltenAsync(vergabe.Verbindung), Is.EqualTo(spaltenvorher), "weder die fremde noch die entfernte Spalte änderte sich");
    }

    // Matrix I0075 C1, C4, C5, C9, C10.
    public async Task DannGeltenKoerpergrenzeInhaltstypFormUndIndexAsync()
    {
        var inArbeit = (await IdAsync("In Arbeit")).ToString();
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        const string rumpf = """{"name":"Grenze"}""";
        foreach (var gestueckelt in new[] { false, true })
        {
            SpaltenApi.PruefeFehler(await _api.LegeAnAsync(Slug, Mi, rumpf.PadRight(2049), gestueckelt: gestueckelt), 413, "anfrage.zu-gross");
            SpaltenApi.PruefeFehler(await _api.BenenneUmAsync(Slug, inArbeit, Mi, rumpf.PadRight(2049), gestueckelt: gestueckelt), 413, "anfrage.zu-gross");
            SpaltenApi.PruefeFehler(await _api.OrdneAsync(Slug, inArbeit, Mi, """{"index":0}""".PadRight(2049), gestueckelt: gestueckelt), 413, "anfrage.zu-gross");
        }

        foreach (var typ in new[] { "text/plain", "application/x-www-form-urlencoded", "multipart/form-data" })
        {
            SpaltenApi.PruefeFehler(await _api.LegeAnAsync(Slug, Mi, rumpf, typ), 415, "anfrage.kein-json");
            SpaltenApi.PruefeFehler(await _api.BenenneUmAsync(Slug, inArbeit, Mi, rumpf, typ), 415, "anfrage.kein-json");
            SpaltenApi.PruefeFehler(await _api.OrdneAsync(Slug, inArbeit, Mi, """{"index":0}""", typ), 415, "anfrage.kein-json");
        }

        foreach (var index in new[]
        {
            "{}", """{"index":-1}""", """{"index":1.5}""", """{"index":1.0}""", """{"index":"1"}""", """{"index":null}""", """{"index":true}""",
            """{"index":1e2}""", """{"index":2147483648}""", """{"index":9e999}""", """{"index":[0]}"""
        })
        {
            SpaltenApi.PruefeFehler(await _api.OrdneAsync(Slug, inArbeit, Mi, index), 400, index == "{}" ? "spalte.index-ungueltig" : "spalte.index-ungueltig");
        }

        foreach (var index in new[] { """{"name":"X","index":-1}""", """{"name":"X","index":1.0}""", """{"name":"X","index":null}""", """{"name":"X","index":"2"}""" })
        {
            SpaltenApi.PruefeFehler(await _api.LegeAnAsync(Slug, Mi, index), 400, "spalte.index-ungueltig");
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "nichts geschrieben");
        var genau = await _api.LegeAnAsync(Slug, Mi, rumpf.PadRight(2048));
        Assert.That(genau.Status, Is.EqualTo(201), "2048 Byte passen: " + genau.Inhalt);
        var riesig = await _api.LegeAnAsync(Slug, Mi, """{"name":"QA","index":2147483647}""");
        Assert.That(riesig.Status, Is.EqualTo(201), riesig.Inhalt);
        var ordnen = await _api.OrdneAsync(Slug, inArbeit, Mi, """{"index":2147483647}""");
        Assert.That(ordnen.Status, Is.EqualTo(200), ordnen.Inhalt);
        Assert.That((await _api.LiesAsync(Slug, Mi)).Select(spalte => spalte.Name).Last(), Is.EqualTo("In Arbeit"));
    }

    // Matrix I0075 E6: die Zahl der Karten nennt nur, wer einrichten darf.
    public async Task DannNenntDasEntfernenEinerSpalteMitKartenDieZahlNurDemAdministratorAsync()
    {
        var angelegt = await new AufgabeApi(vergabe.Instanz).LegeAnAsync(Mi, "Karte eins", Slug);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        var zuErledigen = (await IdAsync("Zu erledigen")).ToString();
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);

        var nichtLeer = await _api.EntferneAsync(Slug, zuErledigen, Mi);

        Assert.That((nichtLeer.Status, nichtLeer.Inhalt), Is.EqualTo((409, """{"fehler":"spalte.nicht-leer","karten":1}""")));
        SpaltenApi.PruefeFehler(await _api.EntferneAsync(Slug, zuErledigen, vergabe.Cookie("tk")), 403, "recht.fehlt");
        var ohneRecht = await _api.EntferneAsync(Slug, zuErledigen, vergabe.Cookie("ab"));
        SpaltenApi.PruefeFehler(ohneRecht, 404, "board.nicht-gefunden");
        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher));
        Assert.That((await _api.LiesAsync(Slug, Mi)).Single(spalte => spalte.Name == "Zu erledigen").Karten, Is.EqualTo(1));

        await _api.EntferneAsync(Slug, (await IdAsync("In Arbeit")).ToString(), Mi);
        await _api.EntferneAsync(Slug, (await IdAsync("Erledigt")).ToString(), Mi);
        var letzte = await _api.EntferneAsync(Slug, zuErledigen, Mi);
        Assert.That((letzte.Status, letzte.Inhalt), Is.EqualTo((409, """{"fehler":"spalte.nicht-leer","karten":1}""")), "Karten gehen vor der letzten Spalte");
    }

    // Matrix I0075 E1, E4: der Weckruf trägt die Id der Spalte, nie ihren Namen; das Protokoll nennt den Namen nie.
    public async Task DannTraegtDerWeckrufNurDieIdUndDasProtokollKeinenNamenAsync()
    {
        const string marke = "Markenwort-7Q";
        var inArbeit = await IdAsync("In Arbeit");
        var rahmen = new List<Stromrahmen>();
        await vergabe.LiesStromAsync("mi", async lies =>
        {
            Assert.That((await _api.BenenneUmAsync(Slug, inArbeit.ToString(), Mi, $$"""{"name":"{{marke}}"}""")).Status, Is.EqualTo(200));
            var angelegt = await _api.LegeAnAsync(Slug, Mi, """{"name":"Markenwort-8R"}""");
            Assert.That(angelegt.Status, Is.EqualTo(201));
            using var neu = JsonDocument.Parse(angelegt.Inhalt);
            var id = neu.RootElement.GetProperty("id").GetInt32();
            Assert.That((await _api.OrdneAsync(Slug, id.ToString(), Mi, """{"index":0}""")).Status, Is.EqualTo(200));
            Assert.That((await _api.EntferneAsync(Slug, id.ToString(), Mi)).Status, Is.EqualTo(204));
            while (rahmen.Count(eintrag => eintrag.Art?.StartsWith("spalte.", StringComparison.Ordinal) == true) < 4)
            {
                var naechster = await lies() ?? throw new InvalidOperationException("Der Strom endete, bevor die vier Weckrufe kamen.");
                rahmen.Add(naechster);
            }
        });

        var weckrufe = rahmen.Where(eintrag => eintrag.Art?.StartsWith("spalte.", StringComparison.Ordinal) == true).ToArray();
        Assert.That(weckrufe.Select(eintrag => eintrag.Art), Is.EqualTo(new[] { "spalte.umbenannt", "spalte.angelegt", "spalte.geordnet", "spalte.entfernt" }));
        foreach (var weckruf in weckrufe)
        {
            using var daten = JsonDocument.Parse(weckruf.Daten);
            Assert.That(daten.RootElement.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "id", "art", "board", "zeit", "spalte" }));
            Assert.That(daten.RootElement.GetProperty("spalte").ValueKind, Is.EqualTo(JsonValueKind.Number));
            Assert.That(weckruf.Daten, Does.Not.Contain("Markenwort"));
        }

        using var ersterRahmen = JsonDocument.Parse(weckrufe[0].Daten);
        Assert.That(ersterRahmen.RootElement.GetProperty("spalte").GetInt32(), Is.EqualTo(inArbeit), "Positivkontrolle: die Id der Spalte steht im Rahmen");
        Assert.That(vergabe.Instanz.Konsolenprotokoll().Select(zeile => zeile.Roh), Has.None.Contain("Markenwort"), "der Name steht nie im Protokoll");
        Assert.That((await _api.BenenneUmAsync(Slug, inArbeit.ToString(), Mi, $$"""{"name":"{{marke}}"}""")).Status, Is.EqualTo(200));
        SpaltenApi.PruefeFehler(await _api.BenenneUmAsync(Slug, inArbeit.ToString(), vergabe.Cookie("tk"), $$"""{"name":"{{marke}}"}"""), 403, "recht.fehlt");
        Assert.That(vergabe.Instanz.Konsolenprotokoll().Select(zeile => zeile.Roh), Has.None.Contain("Markenwort"), "auch nicht nach Abweisungen");
    }

    public void DannFuehrtDieAbtastungDieVierWegeAlsAuchKey()
    {
        var wege = vergabe.Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.endpunkt").ToArray();
        foreach (var (methode, pfad) in new[]
        {
            ("POST", BeschreibungApi.Spaltenweg), ("PUT", BeschreibungApi.Spaltennameweg), ("PUT", BeschreibungApi.Spaltenstelleweg),
            ("PATCH", BeschreibungApi.Spalteneinstellungenweg), ("DELETE", BeschreibungApi.Spaltenentfernenweg)
        })
        {
            var weg = wege.Single(zeile => zeile.Text("methode") == methode && zeile.Text("pfad") == pfad);
            Assert.That(weg.Text("zugangsgrenze"), Is.EqualTo("auch-key"), $"{methode} {pfad}: seit I0046 bedient der Key als eigene Person die Spalten");
        }
    }

    public ValueTask DisposeAsync() => vergabe.DisposeAsync();
}
