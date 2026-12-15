using System.Text.Json;
using Microsoft.Data.SqlClient;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

// Testsprache „Klassen eines Boards“ (R00123, ADR-0082): Gegeben „Entwicklung“ von mi (Administratorin), tk bearbeitet, jb eingeladen, ab ohne Recht, der Superadmin ohne eigenes
// Recht legt die Vorgabe „bug“ und „feature“ an. Alles über die Wege der Anwendung; Bestände über die Testumgebung.
internal sealed class Boardklassen(Rechtevergabe vergabe) : IAsyncDisposable
{
    public static readonly Klassenzeile Bug = new("bug", "Fehler", "red");
    public static readonly Klassenzeile Feature = new("feature", "Funktion", "#b04a8c");
    private const string Slug = Rechtevergabe.Board;
    private readonly BoardklassenApi _api = new(vergabe.Instanz);

    public static async Task<Boardklassen> GegebenEntwicklungMitVorgabeAsync()
    {
        var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        try
        {
            await vergabe.GegebenHatAsync("tk", "bearbeiten");
            await vergabe.GegebenHatAsync("jb", "eingeladen");
            var klassen = new KlassenApi(vergabe.Instanz);
            foreach (var klasse in new[] { Bug, Feature })
            {
                Assert.That((await klassen.LegeAnAsync(vergabe.Cookie("sa"), klasse)).Status, Is.EqualTo(201));
            }

            return new Boardklassen(vergabe);
        }
        catch
        {
            await vergabe.DisposeAsync();
            throw;
        }
    }

    public Rechtevergabe Vergabe => vergabe;

    public BoardklassenApi Api => _api;

    public string Mi => vergabe.Cookie("mi");

    public Task<BoardklassenApi.Boardklassen> LiesAsync() => _api.LiesAsync(Slug, Mi);

    // Die gehaltene Anfrage des Menschen kommt erst beim Server an, wenn der Test sie freigibt: erst dann gilt die Quelle.
    public async Task WartetBisDieQuelleGesetztIstAsync(string quelle)
    {
        var frist = DateTime.UtcNow.AddSeconds(15);
        while ((await LiesAsync()).Quelle != quelle)
        {
            Assert.That(DateTime.UtcNow, Is.LessThan(frist), $"die Quelle „{quelle}“ wurde nicht gesetzt");
            await Task.Delay(100);
        }
    }

    public async Task<Apiantwort> WaehleAsync(string quelle) => await _api.SetzeQuelleAsync(Slug, Mi, $$"""{"quelle":"{{quelle}}"}""");

    // F0086: der Reihe nach alle drei Quellen — die Antwort nennt Quelle und wirksame Klassen, das Board dasselbe, die Vorgabe bleibt unberührt.
    public async Task DannFolgenDieDreiQuellenDemWechselAsync()
    {
        var anfang = await LiesAsync();
        Assert.That((anfang.Quelle, anfang.Klassen), Is.EqualTo(("vorgabe", new[] { Bug, Feature })));

        var eigene = BoardklassenApi.LiesAntwort(await WaehleAsync("eigene"));
        Assert.That((eigene.Quelle, eigene.Klassen), Is.EqualTo(("eigene", new[] { Bug, Feature })), "beginnt als Kopie der Vorgabe");
        await GleichDemBoardAsync(eigene);

        var vorgabeUnveraendert = new KlassenApi(vergabe.Instanz);
        Assert.That((await vorgabeUnveraendert.AendereAsync(vergabe.Cookie("sa"), Bug with { Bezeichnung = "Fehler im Betrieb" })).Status, Is.EqualTo(200));
        Assert.That((await LiesAsync()).Klassen, Is.EqualTo(new[] { Bug, Feature }), "die Kopie ist unabhängig von der Vorgabe");

        var keine = BoardklassenApi.LiesAntwort(await WaehleAsync("keine"));
        Assert.That((keine.Quelle, keine.Klassen), Is.EqualTo(("keine", Array.Empty<Klassenzeile>())));
        await GleichDemBoardAsync(keine);

        var zurueck = BoardklassenApi.LiesAntwort(await WaehleAsync("vorgabe"));
        Assert.That((zurueck.Quelle, zurueck.Klassen), Is.EqualTo(("vorgabe", new[] { Bug with { Bezeichnung = "Fehler im Betrieb" }, Feature })), "gilt wieder die Vorgabe, sofort");

        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var gleich = await WaehleAsync("vorgabe");
        Assert.That(gleich.Status, Is.EqualTo(200), gleich.Inhalt);
        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "die gleiche Quelle schreibt nichts");
    }

    // Matrix I0077 (Zugang): je Weg dieselben Abweisungen in derselben Reihenfolge; nach jeder keine geschriebene Zeile.
    public async Task DannWirdDerWegNachAusweisRechtUndFormAbgewiesenAsync()
    {
        var keyTk = await vergabe.KeyVonAsync("tk");
        var keyXa = await vergabe.KeyVonAsync("xa");
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        const string rumpf = """{"quelle":"eigene"}""";

        BoardklassenApi.PruefeFehler(await _api.SetzeQuelleAsync(Slug, null, rumpf), 401, "anmeldung.erforderlich");
        BoardklassenApi.PruefeFehler(await _api.SetzeQuelleAsync(Slug, "kanbanE.sitzung=erfunden", rumpf), 401, "anmeldung.erforderlich");
        // I0046 (ADR-0101): ein Key handelt als sein Benutzer selbst — Sicht (404) vor Recht (403) wie mit der Sitzung; der Agent mit Kopf steht in AgentensperreTests.
        var mitKey = await _api.SetzeQuelleAsync(Slug, null, rumpf, autorisierung: keyTk);
        BoardklassenApi.PruefeFehler(mitKey, 403, "recht.fehlt");
        var anderesBoard = await _api.SetzeQuelleAsync("gibt-es-nicht", null, rumpf, autorisierung: keyTk);
        BoardklassenApi.PruefeFehler(anderesBoard, 404, "board.nicht-gefunden");
        var keyUnsichtbar = await _api.SetzeQuelleAsync(Slug, null, rumpf, autorisierung: keyXa);
        Assert.That((keyUnsichtbar.Status, keyUnsichtbar.Inhalt), Is.EqualTo((anderesBoard.Status, anderesBoard.Inhalt)), "ein Key ohne Sicht erfährt nichts über die Existenz");
        var keyUndCookie = await _api.SetzeQuelleAsync(Slug, Mi, rumpf, autorisierung: keyTk);
        Assert.That((keyUndCookie.Status, keyUndCookie.Inhalt), Is.EqualTo((mitKey.Status, mitKey.Inhalt)), "Key und Cookie — es gilt der Key");

        var unbekannt = await _api.SetzeQuelleAsync("gibt-es-nicht", Mi, rumpf);
        BoardklassenApi.PruefeFehler(unbekannt, 404, "board.nicht-gefunden");
        foreach (var wer in new[] { "ab", "xa" })
        {
            var verborgen = await _api.SetzeQuelleAsync(Slug, vergabe.Cookie(wer), rumpf);
            Assert.That((verborgen.Status, verborgen.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), $"{wer} sieht das Board nicht");
        }

        foreach (var wer in new[] { "tk", "jb" })
        {
            BoardklassenApi.PruefeFehler(await _api.SetzeQuelleAsync(Slug, vergabe.Cookie(wer), rumpf), 403, "recht.fehlt");
        }

        BoardklassenApi.PruefeFehler(await _api.SetzeQuelleAsync(Slug, Mi, rumpf, herkunft: "https://boese.example"), 403, "herkunft.unzulaessig");
        foreach (var typ in new[] { "text/plain", "application/x-www-form-urlencoded", "multipart/form-data" })
        {
            BoardklassenApi.PruefeFehler(await _api.SetzeQuelleAsync(Slug, Mi, rumpf, typ), 415, "anfrage.kein-json");
        }

        foreach (var gestueckelt in new[] { false, true })
        {
            BoardklassenApi.PruefeFehler(await _api.SetzeQuelleAsync(Slug, Mi, rumpf.PadRight(2049), gestueckelt: gestueckelt), 413, "anfrage.zu-gross");
        }

        foreach (var form in new[] { "{}", """{"quelle":1}""", """{"quelle":null}""", """{"quelle":["eigene"]}""", """{"quelle":true}""", "[]", "x" })
        {
            var antwort = await _api.SetzeQuelleAsync(Slug, Mi, form);
            Assert.That((antwort.Status, antwort.Inhalt.Contains("anfrage.ungueltig")), Is.EqualTo((400, true)), $"{form}: {antwort.Inhalt}");
        }

        foreach (var wort in new[] { "Eigene", "EIGENE", " eigene", "eigene ", "Vorgabe", "keine\u0000", "none", "", "ａｌｌe", "eigene\n" })
        {
            BoardklassenApi.PruefeFehler(await _api.SetzeQuelleAsync(Slug, Mi, JsonSerializer.Serialize(new { quelle = wort })), 400, "klasse.quelle-ungueltig");
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile");
        var superadmin = await _api.SetzeQuelleAsync(Slug, vergabe.Cookie("sa"), rumpf);
        Assert.That(superadmin.Status, Is.EqualTo(200), "der Superadmin ohne eigenes Recht richtet ein: " + superadmin.Inhalt);

        // C7/E2: wie der Bestand („PUT …/titel“) gewinnt bei einem doppelten Feld das letzte; Fremdfelder bleiben ohne Wirkung (Audit setzt der Server).
        var doppelt = BoardklassenApi.LiesAntwort(await _api.SetzeQuelleAsync(Slug, Mi, """{"quelle":"eigene","quelle":"keine"}"""));
        Assert.That(doppelt.Quelle, Is.EqualTo("keine"), "ein doppeltes Feld: das letzte gilt, wie im Bestand");
        var fremd = BoardklassenApi.LiesAntwort(await _api.SetzeQuelleAsync(Slug, Mi,
            """{"quelle":"eigene","klassen":[{"schluessel":"x","bezeichnung":"X","farbe":"red"}],"gesetztVon":1,"gesetztAm":"2020-01-01"}"""));
        Assert.That((fremd.Quelle, fremd.Klassen), Is.EqualTo(("eigene", new[] { Bug, Feature })), "Fremdfelder ändern nichts: die Kopie der Vorgabe");
    }

    private async Task GleichDemBoardAsync(BoardklassenApi.Boardklassen erwartet)
    {
        var gelesen = await LiesAsync();
        Assert.That((gelesen.Quelle, gelesen.Klassen), Is.EqualTo((erwartet.Quelle, erwartet.Klassen)));
    }

    // F0087: auf der eigenen Liste anlegen, ändern, entfernen — die Antworten, das Board danach, die Abweisung beim zweiten Entfernen.
    public async Task DannPflegtDieEigeneListeAnlegenAendernUndEntfernenAsync()
    {
        Assert.That((await WaehleAsync("eigene")).Status, Is.EqualTo(200));
        const string risiko = """{"schluessel":"risiko","bezeichnung":"Risiko","farbe":"orange"}""";

        var angelegt = await _api.LegeAnAsync(Slug, Mi, risiko);
        Assert.That((angelegt.Status, angelegt.Inhalt), Is.EqualTo((201, risiko)));
        Assert.That((await LiesAsync()).Klassen, Is.EqualTo(new[] { Bug, Feature, new Klassenzeile("risiko", "Risiko", "orange") }), "ans Ende");

        var geaendert = await _api.AendereAsync(Slug, "bug", Mi, """{"bezeichnung":"Defekt","farbe":"teal"}""");
        Assert.That((geaendert.Status, geaendert.Inhalt), Is.EqualTo((200, """{"schluessel":"bug","bezeichnung":"Defekt","farbe":"teal"}""")));
        Assert.That((await LiesAsync()).Klassen.Select(klasse => klasse.Bezeichnung), Is.EqualTo(new[] { "Defekt", "Funktion", "Risiko" }));
        var gleich = await _api.AendereAsync(Slug, "bug", Mi, """{"bezeichnung":"Defekt","farbe":"teal"}""");
        Assert.That(gleich.Status, Is.EqualTo(200), "dieselben Werte: 200 ohne Schreiben");

        var entfernt = await _api.EntferneAsync(Slug, "feature", Mi);
        Assert.That((entfernt.Status, entfernt.Inhalt), Is.EqualTo((204, "")));
        Assert.That((await LiesAsync()).Klassen.Select(klasse => klasse.Schluessel), Is.EqualTo(new[] { "bug", "risiko" }));
        BoardklassenApi.PruefeFehler(await _api.EntferneAsync(Slug, "feature", Mi), 404, "klasse.unbekannt");
        BoardklassenApi.PruefeFehler(await _api.AendereAsync(Slug, "feature", Mi, """{"bezeichnung":"X","farbe":"red"}"""), 404, "klasse.unbekannt");

        BoardklassenApi.PruefeFehler(await _api.LegeAnAsync(Slug, Mi, """{"schluessel":"bug","bezeichnung":"Anders","farbe":"red"}"""), 409, "klasse.schluessel-vergeben");
        BoardklassenApi.PruefeFehler(await _api.LegeAnAsync(Slug, Mi, """{"schluessel":"neu","bezeichnung":"DEFEKT","farbe":"red"}"""), 409, "klasse.bezeichnung-vergeben");
        BoardklassenApi.PruefeFehler(await _api.AendereAsync(Slug, "bug", Mi, """{"bezeichnung":"risiko","farbe":"red"}"""), 409, "klasse.bezeichnung-vergeben");

        Assert.That((await WaehleAsync("vorgabe")).Status, Is.EqualTo(200));
        BoardklassenApi.PruefeFehler(await _api.LegeAnAsync(Slug, Mi, risiko), 409, "klasse.vorgabe-gilt");
        BoardklassenApi.PruefeFehler(await _api.AendereAsync(Slug, "bug", Mi, """{"bezeichnung":"X","farbe":"red"}"""), 409, "klasse.vorgabe-gilt");
        BoardklassenApi.PruefeFehler(await _api.EntferneAsync(Slug, "bug", Mi), 409, "klasse.vorgabe-gilt");

        Assert.That((await WaehleAsync("keine")).Status, Is.EqualTo(200));
        Assert.That((await _api.LegeAnAsync(Slug, Mi, risiko)).Status, Is.EqualTo(201), "unter „keine“ beginnt die eigene Liste mit dieser Klasse");
        var danach = await LiesAsync();
        Assert.That((danach.Quelle, danach.Klassen), Is.EqualTo(("eigene", new[] { new Klassenzeile("risiko", "Risiko", "orange") })));
    }

    // Matrix I0077: je Weg dieselben Abweisungen in derselben Reihenfolge; Pfadschlüssel vor Board; nach jeder keine geschriebene Zeile.
    // Ein archiviertes Board lässt die vier Schreibwege der Klassen wie ein unbekanntes Board ab (404, byte-gleich), für Administratorin und Superadmin; kein Bestand ändert sich,
    // und nach dem Zurückholen sind Quelle und Liste wie vorher.
    public async Task DannWeistEinArchiviertesBoardAlleVierSchreibwegeAbAsync()
    {
        Assert.That((await WaehleAsync("eigene")).Status, Is.EqualTo(200));
        var vorher = await LiesAsync();
        Assert.That(vorher.Klassen, Is.Not.Empty);
        var archiv = new BoardarchivApi(vergabe.Instanz, Mi);
        await archiv.ArchiviereAsync(Slug, "Entwicklung");
        var archiviert = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        const string rumpf = """{"bezeichnung":"Neu","farbe":"red"}""";
        const string anlage = """{"schluessel":"neu","bezeichnung":"Neu","farbe":"red"}""";
        const string quelle = """{"quelle":"keine"}""";
        var wege = new (string Name, Func<string, string, Task<Apiantwort>> Sende)[]
        {
            ("POST /klassen", (slug, cookie) => _api.LegeAnAsync(slug, cookie, anlage)),
            ("PUT /klassen/{schluessel}", (slug, cookie) => _api.AendereAsync(slug, "bug", cookie, rumpf)),
            ("DELETE /klassen/{schluessel}", (slug, cookie) => _api.EntferneAsync(slug, "bug", cookie)),
            ("PUT /klassenquelle", (slug, cookie) => _api.SetzeQuelleAsync(slug, cookie, quelle))
        };

        foreach (var (name, sende) in wege)
        {
            foreach (var wer in new[] { "mi", "sa" })
            {
                var unbekannt = await sende("gibt-es-nicht", vergabe.Cookie(wer));
                BoardklassenApi.PruefeFehler(unbekannt, 404, "board.nicht-gefunden");
                var antwort = await sende(Slug, vergabe.Cookie(wer));
                Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), $"{name} als {wer}: wie ein unbekanntes Board");
            }
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(archiviert), "kein Schreibweg ändert auf dem archivierten Board eine Zeile");
        await archiv.HoleZurueckAsync(Slug, "Entwicklung");
        var nachher = await LiesAsync();
        Assert.That(nachher.Quelle, Is.EqualTo(vorher.Quelle), "Quelle nach dem Zurückholen unverändert");
        Assert.That(nachher.Klassen, Is.EqualTo(vorher.Klassen), "Klassen nach dem Zurückholen unverändert");
    }

    public async Task DannWerdenAlleDreiWegeNachAusweisPfadRechtUndFormAbgewiesenAsync()
    {
        Assert.That((await WaehleAsync("eigene")).Status, Is.EqualTo(200));
        var keyTk = await vergabe.KeyVonAsync("tk");
        var keyXa = await vergabe.KeyVonAsync("xa");
        const string rumpf = """{"bezeichnung":"Neu","farbe":"red"}""";
        const string anlage = """{"schluessel":"neu","bezeichnung":"Neu","farbe":"red"}""";
        var wege = new (string Name, Func<string, string?, string?, string?, string, Task<Apiantwort>> Sende)[]
        {
            ("POST", (slug, cookie, auth, herkunft, _) => _api.LegeAnAsync(slug, cookie, anlage, autorisierung: auth, herkunft: herkunft)),
            ("PUT", (slug, cookie, auth, herkunft, schluessel) => _api.AendereAsync(slug, schluessel, cookie, rumpf, autorisierung: auth, herkunft: herkunft)),
            ("DELETE", (slug, cookie, auth, herkunft, schluessel) => _api.EntferneAsync(slug, schluessel, cookie, auth, herkunft))
        };
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);

        foreach (var (name, sende) in wege)
        {
            BoardklassenApi.PruefeFehler(await sende(Slug, null, null, null, "bug"), 401, "anmeldung.erforderlich");
            BoardklassenApi.PruefeFehler(await sende(Slug, "kanbanE.sitzung=erfunden", null, null, "bug"), 401, "anmeldung.erforderlich");
            // I0046 (ADR-0101): ein Key handelt als sein Benutzer selbst — jede Abweisung ist die der Sitzung desselben Benutzers (Pfad 400 vor Sicht 404 vor Recht 403).
            var mitKey = await sende(Slug, null, keyTk, null, "bug");
            BoardklassenApi.PruefeFehler(mitKey, 403, "recht.fehlt");
            foreach (var (slug, schluessel) in new[] { (Slug, "bug"), ("gibt-es-nicht", "bug"), ("gibt-es-nicht", "BUG"), ("gibt-es-nicht", "none"), (Slug, new string('a', 25)) })
            {
                if (name == "POST")
                {
                    continue;
                }

                var keyAntwort = await sende(slug, null, keyTk, null, schluessel);
                var sitzungAntwort = await sende(slug, vergabe.Cookie("tk"), null, null, schluessel);
                Assert.That((keyAntwort.Status, keyAntwort.Inhalt), Is.EqualTo((sitzungAntwort.Status, sitzungAntwort.Inhalt)), $"{name}: Key wie Sitzung bei „{slug}“ und „{schluessel}“");
            }

            var keyUnsichtbar = await sende(Slug, null, keyXa, null, "bug");
            var keyUnbekannt = await sende("gibt-es-nicht", null, keyTk, null, "bug");
            Assert.That((keyUnsichtbar.Status, keyUnsichtbar.Inhalt), Is.EqualTo((keyUnbekannt.Status, keyUnbekannt.Inhalt)), $"{name}: ein Key ohne Sicht erfährt nichts über die Existenz");
            var keyUndCookie = await sende(Slug, Mi, keyTk, null, "bug");
            Assert.That((keyUndCookie.Status, keyUndCookie.Inhalt), Is.EqualTo((mitKey.Status, mitKey.Inhalt)), $"{name}: Key und Cookie — es gilt der Key");

            if (name != "POST")
            {
                BoardklassenApi.PruefeFehler(await sende("gibt-es-nicht", Mi, null, null, "BUG"), 400, "klasse.schluessel-ungueltig");
                BoardklassenApi.PruefeFehler(await sende("gibt-es-nicht", Mi, null, null, "none"), 400, "klasse.schluessel-reserviert");
                BoardklassenApi.PruefeFehler(await sende(Slug, Mi, null, null, new string('a', 25)), 400, "klasse.schluessel-ungueltig");
                BoardklassenApi.PruefeFehler(await sende(Slug, "kanbanE.sitzung=erfunden", null, null, "BUG"), 401, "anmeldung.erforderlich");
            }

            var unbekannt = await sende("gibt-es-nicht", Mi, null, null, "bug");
            BoardklassenApi.PruefeFehler(unbekannt, 404, "board.nicht-gefunden");
            foreach (var wer in new[] { "ab", "xa" })
            {
                var verborgen = await sende(Slug, vergabe.Cookie(wer), null, null, "bug");
                Assert.That((verborgen.Status, verborgen.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), $"{name}: {wer} sieht das Board nicht");
            }

            foreach (var wer in new[] { "tk", "jb" })
            {
                BoardklassenApi.PruefeFehler(await sende(Slug, vergabe.Cookie(wer), null, null, "bug"), 403, "recht.fehlt");
            }

            BoardklassenApi.PruefeFehler(await sende(Slug, Mi, null, "https://boese.example", "bug"), 403, "herkunft.unzulaessig");
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile");
        foreach (var typ in new[] { "text/plain", "application/x-www-form-urlencoded" })
        {
            BoardklassenApi.PruefeFehler(await _api.LegeAnAsync(Slug, Mi, "{}", typ), 415, "anfrage.kein-json");
            BoardklassenApi.PruefeFehler(await _api.AendereAsync(Slug, "bug", Mi, "{}", typ), 415, "anfrage.kein-json");
        }

        foreach (var gestueckelt in new[] { false, true })
        {
            BoardklassenApi.PruefeFehler(await _api.LegeAnAsync(Slug, Mi, anlage.PadRight(2049), gestueckelt: gestueckelt), 413, "anfrage.zu-gross");
            BoardklassenApi.PruefeFehler(await _api.AendereAsync(Slug, "bug", Mi, rumpf.PadRight(2049), gestueckelt: gestueckelt), 413, "anfrage.zu-gross");
        }

        foreach (var form in new[] { "{}", """{"schluessel":"neu"}""", """{"schluessel":1,"bezeichnung":"X","farbe":"red"}""", "[]", """{"schluessel":"neu","bezeichnung":null,"farbe":"red"}""" })
        {
            var antwort = await _api.LegeAnAsync(Slug, Mi, form);
            Assert.That((antwort.Status, antwort.Inhalt.Contains("anfrage.ungueltig")), Is.EqualTo((400, true)), $"{form}: {antwort.Inhalt}");
        }

        BoardklassenApi.PruefeFehler(await _api.LegeAnAsync(Slug, Mi, """{"schluessel":"neu","bezeichnung":"","farbe":"red"}"""), 400, "klasse.bezeichnung-ungueltig");
        BoardklassenApi.PruefeFehler(await _api.LegeAnAsync(Slug, Mi, """{"schluessel":"neu","bezeichnung":"Neu","farbe":"lila"}"""), 400, "klasse.farbe-ungueltig");
        BoardklassenApi.PruefeFehler(await _api.LegeAnAsync(Slug, Mi, """{"schluessel":"neu","bezeichnung":"Neu","farbe":"#12"}"""), 400, "klasse.farbe-ungueltig");
        BoardklassenApi.PruefeFehler(await _api.LegeAnAsync(Slug, Mi, """{"schluessel":"BUG","bezeichnung":"Neu","farbe":"red"}"""), 400, "klasse.schluessel-ungueltig");
        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "auch keine Formabweisung schreibt");

        var delete = await _api.EntferneAsync(Slug, "bug", vergabe.Cookie("sa"));
        Assert.That(delete.Status, Is.EqualTo(204), "der Superadmin ohne eigenes Recht richtet ein: " + delete.Inhalt);
    }

    // Nacharbeit zu Muss 1/B2 (Befund UX und Code): der Wechsel von „eigene“ löscht nur die Klassen, die der Mensch in der Rückfrage gesehen hat. Eine andere Sitzung, die inzwischen
    // eine Klasse angelegt hat, macht die Bestätigung hinfällig: 409 `klasse.liste-geaendert`, nichts geschrieben; mit dem erneut gesehenen Stand gelingt der Wechsel.
    public async Task DannLoeschtDerWechselNurDieGesehenenKlassenAsync()
    {
        foreach (var ziel in new[] { "keine", "vorgabe" })
        {
            Assert.That((await WaehleAsync("eigene")).Status, Is.EqualTo(200));
            await GegebenEigeneKlasseAsync("risiko", "Risiko", "orange");
            var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);

            foreach (var gesehen in new[] { """["bug","feature"]""", """["bug","feature","zzz"]""", "[]", """["bug","feature","risiko","risiko-zwei"]""" })
            {
                var veraltet = await _api.SetzeQuelleAsync(Slug, Mi, $$"""{"quelle":"{{ziel}}","erwartet":{{gesehen}}}""");
                BoardklassenApi.PruefeFehler(veraltet, 409, "klasse.liste-geaendert");
                Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), $"{ziel} mit {gesehen}: nichts geschrieben");
            }

            var danach = await LiesAsync();
            Assert.That((danach.Quelle, danach.Klassen.Select(klasse => klasse.Schluessel)), Is.EqualTo(("eigene", new[] { "bug", "feature", "risiko" })));
            foreach (var form in new[] { """{"quelle":"__","erwartet":"bug"}""", """{"quelle":"__","erwartet":[1]}""", """{"quelle":"__","erwartet":null}""", """{"quelle":"__","erwartet":{"bug":1}}""",
                         """{"quelle":"__","erwartet":["bug",null]}""" })
            {
                var antwort = await _api.SetzeQuelleAsync(Slug, Mi, form.Replace("__", ziel));
                Assert.That((antwort.Status, antwort.Inhalt.Contains("anfrage.ungueltig")), Is.EqualTo((400, true)), $"{form}: {antwort.Inhalt}");
            }

            Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "auch eine falsche Form schreibt nichts");
            var gesehenUndGleich = await _api.SetzeQuelleAsync(Slug, Mi, $$"""{"quelle":"{{ziel}}","erwartet":["risiko","bug","feature"]}""");
            Assert.That(gesehenUndGleich.Status, Is.EqualTo(200), gesehenUndGleich.Inhalt);
            Assert.That(BoardklassenApi.LiesAntwort(gesehenUndGleich).Quelle, Is.EqualTo(ziel));
        }

        // Ohne Erwartung sagt der Aufrufer nichts über seinen Stand (wie `version` an den Karten); mit Erwartung, die nichts kostet (nichts zu verlieren), gilt sie nicht.
        Assert.That((await WaehleAsync("eigene")).Status, Is.EqualTo(200));
        var ohne = await _api.SetzeQuelleAsync(Slug, Mi, """{"quelle":"keine"}""");
        Assert.That(ohne.Status, Is.EqualTo(200), ohne.Inhalt);
        var nichtsZuVerlieren = await _api.SetzeQuelleAsync(Slug, Mi, """{"quelle":"vorgabe","erwartet":["x"]}""");
        Assert.That(nichtsZuVerlieren.Status, Is.EqualTo(200), nichtsZuVerlieren.Inhalt);
    }

    // Nacharbeit zu Muss 2 (Befund UX): „Entfernen“ gilt der Klasse, wie der Mensch sie in der Rückfrage gesehen hat; eine inzwischen umbenannte oder umgefärbte Klasse bleibt (409
    // `klasse.geaendert`). Die Erwartung steht in der Adresse (`bezeichnung`, `farbe`), der Weg liest weiter keinen Körper.
    public async Task DannEntferntDasEntfernenNurDieKlasseWieGesehenAsync()
    {
        Assert.That((await WaehleAsync("eigene")).Status, Is.EqualTo(200));
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);

        foreach (var abfrage in new[] { "?bezeichnung=Alt&farbe=%23b04a8c", "?bezeichnung=Funktion&farbe=red", "?bezeichnung=FUNKTION&farbe=%23b04a8c", "?bezeichnung=Funktion+&farbe=%23b04a8c",
                     "?bezeichnung=Alt", "?farbe=red", "?bezeichnung=&farbe=%23b04a8c" })
        {
            BoardklassenApi.PruefeFehler(await _api.EntferneAsync(Slug, "feature", Mi, abfrage: abfrage), 409, "klasse.geaendert");
            Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), $"{abfrage}: die Klasse bleibt");
        }

        foreach (var abfrage in new[] { "?bezeichnung=a&bezeichnung=b", "?bezeichnung=Funktion&bezeichnung=Funktion", "?farbe=%23b04a8c&farbe=%23b04a8c" })
        {
            BoardklassenApi.PruefeFehler(await _api.EntferneAsync(Slug, "feature", Mi, abfrage: abfrage), 400, "anfrage.ungueltig");
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "eine doppelte Erwartung ist keine Erwartung und schreibt nichts");
        BoardklassenApi.PruefeFehler(await _api.EntferneAsync(Slug, "gibt-es-nicht", Mi, abfrage: "?bezeichnung=Alt"), 404, "klasse.unbekannt");
        var entfernt = await _api.EntferneAsync(Slug, "feature", Mi, abfrage: "?bezeichnung=Funktion&farbe=%23b04a8c");
        Assert.That((entfernt.Status, entfernt.Inhalt), Is.EqualTo((204, "")));
        var nurName = await _api.EntferneAsync(Slug, "bug", Mi, abfrage: "?bezeichnung=Fehler");
        Assert.That(nurName.Status, Is.EqualTo(204), "eine Erwartung nur zum Namen prüft nur den Namen");
        Assert.That((await LiesAsync()).Klassen, Is.Empty);

        Assert.That((await WaehleAsync("vorgabe")).Status, Is.EqualTo(200));
        BoardklassenApi.PruefeFehler(await _api.EntferneAsync(Slug, "bug", Mi, abfrage: "?bezeichnung=Alt"), 409, "klasse.vorgabe-gilt");
    }

    // Nacharbeit zu Muss 3 (Befund UX): „Ändern“ schreibt nur, was der Mensch geändert hat; was eine andere Sitzung inzwischen am anderen Feld gespeichert hat, bleibt. Haben beide dasselbe
    // Feld geändert, überschreibt keiner den anderen blind (409 `klasse.geaendert`). Die Erwartung (`erwartet`) nennt, was der Mensch vor sich hatte.
    public async Task DannSchreibtDasAendernNurWasDerMenschGeaendertHatAsync()
    {
        Assert.That((await WaehleAsync("eigene")).Status, Is.EqualTo(200));
        var gesehen = """{"bezeichnung":"Fehler","farbe":"red"}""";
        Assert.That((await _api.AendereAsync(Slug, "bug", Mi, """{"bezeichnung":"Fehler","farbe":"teal"}""")).Status, Is.EqualTo(200), "die andere Sitzung ändert die Farbe");

        var nurName = await _api.AendereAsync(Slug, "bug", Mi, $$"""{"bezeichnung":"Defekt","farbe":"red","erwartet":{{gesehen}}}""");
        Assert.That((nurName.Status, nurName.Inhalt), Is.EqualTo((200, """{"schluessel":"bug","bezeichnung":"Defekt","farbe":"teal"}""")), "die Farbe der anderen Sitzung bleibt");
        Assert.That((await LiesAsync()).Klassen.First(), Is.EqualTo(new Klassenzeile("bug", "Defekt", "teal")));

        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        foreach (var konflikt in new[]
                 {
                     """{"bezeichnung":"Mangel","farbe":"red","erwartet":{"bezeichnung":"Fehler","farbe":"red"}}""",
                     """{"bezeichnung":"Fehler","farbe":"orange","erwartet":{"bezeichnung":"Fehler","farbe":"red"}}""",
                     """{"bezeichnung":"Defekt","farbe":"orange","erwartet":{"bezeichnung":"Fehler","farbe":"teal"}}""",
                     """{"bezeichnung":"Mangel","farbe":"teal","erwartet":{"bezeichnung":"Fehler"}}"""
                 })
        {
            BoardklassenApi.PruefeFehler(await _api.AendereAsync(Slug, "bug", Mi, konflikt), 409, "klasse.geaendert");
            Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), $"{konflikt}: ein Konflikt schreibt nichts");
        }

        var nichtsAngefasst = await _api.AendereAsync(Slug, "bug", Mi, $$"""{"bezeichnung":"Fehler","farbe":"red","erwartet":{{gesehen}}}""");
        Assert.That((nichtsAngefasst.Status, nichtsAngefasst.Inhalt), Is.EqualTo((200, """{"schluessel":"bug","bezeichnung":"Defekt","farbe":"teal"}""")), "nichts angefasst: es gilt, was gespeichert ist");
        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "kein Ereignis, keine Änderung");
        var nurFarbe = await _api.AendereAsync(Slug, "feature", Mi, """{"bezeichnung":"Funktion","farbe":"blue","erwartet":{"bezeichnung":"Funktion","farbe":"#B04A8C"}}""");
        Assert.That((nurFarbe.Status, nurFarbe.Inhalt), Is.EqualTo((200, """{"schluessel":"feature","bezeichnung":"Funktion","farbe":"blue"}""")), "die Farbe gilt ohne Rücksicht auf die Schreibweise der Erwartung");

        var ohneErwartung = await _api.AendereAsync(Slug, "bug", Mi, """{"bezeichnung":"Mangel","farbe":"red"}""");
        Assert.That((ohneErwartung.Status, ohneErwartung.Inhalt), Is.EqualTo((200, """{"schluessel":"bug","bezeichnung":"Mangel","farbe":"red"}""")), "ohne Erwartung bindet sich der Aufrufer nicht");

        foreach (var form in new[]
                 {
                     """{"bezeichnung":"X","farbe":"red","erwartet":null}""", """{"bezeichnung":"X","farbe":"red","erwartet":"Fehler"}""", """{"bezeichnung":"X","farbe":"red","erwartet":["Fehler"]}""",
                     """{"bezeichnung":"X","farbe":"red","erwartet":{"bezeichnung":5}}""", """{"bezeichnung":"X","farbe":"red","erwartet":{"bezeichnung":null}}""",
                     """{"bezeichnung":"X","farbe":"red","erwartet":{"schluessel":"bug"}}"""
                 })
        {
            var antwort = await _api.AendereAsync(Slug, "bug", Mi, form);
            Assert.That((antwort.Status, antwort.Inhalt.Contains("anfrage.ungueltig")), Is.EqualTo((400, true)), $"{form}: {antwort.Inhalt}");
        }
    }

    // Sicherheitsbericht Sollte 1: bei 1000 Schlüsseln lehnt auch die Pflege der Vorgabe mit 409 `klasse.schluessel-erschoepft` ab (nicht 500); ein bekannter Schlüssel kostet nichts.
    public async Task DannMeldetDieVorgabeBei1000SchluesselnErschoepftAlsKonfliktAsync()
    {
        await using (var verbindung = new SqlConnection(vergabe.Verbindung))
        {
            await verbindung.OpenAsync();
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = """
                WITH nr AS (SELECT TOP (998) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects a CROSS JOIN sys.all_objects b)
                INSERT INTO dbo.Klasse (Schluessel, ErstmalsVonBenutzerId) SELECT CONCAT('k', n), NULL FROM nr;
                """;
            await befehl.ExecuteNonQueryAsync();
        }

        var klassen = new KlassenApi(vergabe.Instanz);
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var neu = await klassen.LegeAnAsync(vergabe.Cookie("sa"), new Klassenzeile("einer-zuviel", "Einer zuviel", "red"));
        BoardklassenApi.PruefeFehler(neu, 409, "klasse.schluessel-erschoepft");
        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "nichts geschrieben");
    }

    // Der Mensch öffnet die Adresse des Boards und meldet sich an: erst dann zeigt die Oberfläche das Board.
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

    // Die eigene Liste mit „risiko“ (Karten dürfen die Klasse nur tragen, solange eine Liste sie führt).
    public async Task GegebenEigeneKlasseAsyncUeberQuelleAsync()
    {
        Assert.That((await WaehleAsync("eigene")).Status, Is.EqualTo(200));
        await GegebenEigeneKlasseAsync("risiko", "Risiko", "orange");
    }

    // „eigene“ ohne Zeilen: alle Klassen der Kopie entfernt, die Quelle bleibt „eigene“.
    public async Task WennDieLeereEigeneListeEntstehtAsync()
    {
        Assert.That((await WaehleAsync("eigene")).Status, Is.EqualTo(200));
        foreach (var klasse in new[] { Bug, Feature })
        {
            Assert.That((await _api.EntferneAsync(Slug, klasse.Schluessel, Mi)).Status, Is.EqualTo(204));
        }

        var gelesen = await LiesAsync();
        Assert.That((gelesen.Quelle, gelesen.Klassen), Is.EqualTo(("eigene", Array.Empty<Klassenzeile>())));
    }

    public async Task WennDieVorgabeLeerWirdAsync()
    {
        foreach (var klasse in new[] { Bug, Feature })
        {
            Assert.That((await new KlassenApi(vergabe.Instanz).EntferneAsync(vergabe.Cookie("sa"), klasse.Schluessel)).Status, Is.EqualTo(204));
        }
    }

    public async Task GegebenEigeneKlasseAsync(string schluessel, string bezeichnung, string farbe)
    {
        var antwort = await _api.LegeAnAsync(Slug, Mi, JsonSerializer.Serialize(new { schluessel, bezeichnung, farbe }));
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
    }

    public async Task<Guid> GegebenEineKarteMitKlasseAsync(string titel, string klasse)
    {
        var angelegt = await new AufgabeApi(vergabe.Instanz).LegeAnAsync(Mi, titel, Slug);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var json = JsonDocument.Parse(angelegt.Inhalt);
        var aufgabe = json.RootElement.GetProperty("id").GetGuid();
        var gesetzt = await vergabe.Instanz.SendeAsync(new Apianfrage(HttpMethod.Patch, "/api/aufgaben/" + aufgabe, JsonSerializer.Serialize(new { klasse }), "application/json", Mi));
        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
        return aufgabe;
    }

    public ValueTask DisposeAsync() => vergabe.DisposeAsync();
}
