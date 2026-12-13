using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

// Testsprache „Berichtsbasis eines Boards“ (R00130, ADR-0085): Gegeben „Entwicklung“ von mi (Administratorin) mit den Spalten „Zu erledigen“, „Prüfung“, „In Arbeit“, „Erledigt“,
// tk bearbeitet, jb eingeladen, ab ohne Recht. Alles über die Wege der Anwendung; Bestände über die Testumgebung. Die Wettläufe stehen in den Integrationstests.
internal sealed class Berichtsbasis(Rechtevergabe vergabe) : IAsyncDisposable
{
    private const string Slug = Rechtevergabe.Board;
    private readonly BerichtsbasisApi _api = new(vergabe.Instanz);
    private readonly SpaltenApi _spalten = new(vergabe.Instanz);

    public static async Task<Berichtsbasis> GegebenEntwicklungMitPruefungAsync()
    {
        var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        try
        {
            await vergabe.GegebenHatAsync("tk", "bearbeiten");
            await vergabe.GegebenHatAsync("jb", "eingeladen");
            var spalten = new SpaltenApi(vergabe.Instanz);
            Assert.That((await spalten.LegeAnAsync(Slug, vergabe.Cookie("mi"), """{"name":"Prüfung","index":1}""")).Status, Is.EqualTo(201));
            return new Berichtsbasis(vergabe);
        }
        catch
        {
            await vergabe.DisposeAsync();
            throw;
        }
    }

    public Rechtevergabe Vergabe => vergabe;

    public BerichtsbasisApi Api => _api;

    public string Mi => vergabe.Cookie("mi");

    public async Task<int> SpalteAsync(string name) => (await _spalten.LiesAsync(Slug, Mi)).Single(spalte => spalte.Name == name).Id;

    public async Task<string> AbschlussAsync() => (await _spalten.LiesAsync(Slug, Mi)).Single(spalte => spalte.Abschluss).Name;

    public async Task<BerichtsbasisApi.Berichtsbasisstand> LiesAsync() => BerichtsbasisApi.LiesStand(await _api.LiesAsync(Slug, Mi));

    public Task<Apiantwort> SetzeDatumAsync(string datum) => _api.SetzeRechnenAbAsync(Slug, Mi, $$"""{"datum":"{{datum}}"}""");

    public Task<Apiantwort> SetzeSpalteAsync(int spalte) => _api.SetzeErledigtHeisstAsync(Slug, Mi, $$"""{"spalteId":{{spalte}}}""");

    // Kontrollpaar der Matrix I0080 (K1–K7): setzen, zurücklesen, gleich noch einmal, zurücksetzen; die Antwort ist der ganze Stand und gleich dem Lese-Weg.
    public async Task DannSetztUndLiestDieApiBeideWerteAsync()
    {
        var abschluss = await SpalteAsync("Erledigt");
        var pruefung = await SpalteAsync("Prüfung");
        var anfang = await LiesAsync();
        Assert.That(anfang, Is.EqualTo(new BerichtsbasisApi.Berichtsbasisstand(null, abschluss, "Erledigt", false)), "ohne Einstellung: von Anfang an, Abschlussspalte, nicht gesetzt");

        var datum = await SetzeDatumAsync("2026-11-01");
        Assert.That(BerichtsbasisApi.LiesStand(datum), Is.EqualTo(new BerichtsbasisApi.Berichtsbasisstand("2026-11-01", abschluss, "Erledigt", false)));
        var spalte = await SetzeSpalteAsync(pruefung);
        var beide = new BerichtsbasisApi.Berichtsbasisstand("2026-11-01", pruefung, "Prüfung", true);
        Assert.That(BerichtsbasisApi.LiesStand(spalte), Is.EqualTo(beide), "die Antwort nennt den ganzen Stand");
        Assert.That(await LiesAsync(), Is.EqualTo(beide), "der Lese-Weg gibt beide Werte zurück");

        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        Assert.That(BerichtsbasisApi.LiesStand(await SetzeDatumAsync("2026-11-01")), Is.EqualTo(beide), "derselbe Wert: 200 mit dem Stand");
        Assert.That(BerichtsbasisApi.LiesStand(await SetzeSpalteAsync(pruefung)), Is.EqualTo(beide));
        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "derselbe Wert schreibt nichts: keine Zeile, kein Ereignis");

        var zurueckDatum = await _api.SetzeRechnenAbAsync(Slug, Mi, """{"datum":null}""");
        Assert.That(BerichtsbasisApi.LiesStand(zurueckDatum), Is.EqualTo(new BerichtsbasisApi.Berichtsbasisstand(null, pruefung, "Prüfung", true)), "nur das Datum ist zurückgesetzt");
        var zurueckSpalte = await _api.SetzeErledigtHeisstAsync(Slug, Mi, """{"spalteId":null}""");
        Assert.That(BerichtsbasisApi.LiesStand(zurueckSpalte), Is.EqualTo(anfang), "ganz zurück: wie am Anfang");
        Assert.That(await Datenbank(vergabe.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'board.rechnen-ab-gesetzt'"), Is.EqualTo(2));
        Assert.That(await Datenbank(vergabe.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'board.erledigt-heisst-gesetzt'"), Is.EqualTo(2));
    }

    // Matrix I0080 A–C: je Weg dieselben Abweisungen in derselben Reihenfolge; nach jeder keine geschriebene Zeile.
    public async Task DannWerdenBeideSchreibwegeNachAusweisRechtUndFormAbgewiesenAsync()
    {
        var key = await vergabe.KeyVonAsync("mi");
        var pruefung = await SpalteAsync("Prüfung");
        var wege = new (string Name, string Gut, Func<string, string?, string, string?, string?, bool, string, Task<Apiantwort>> Sende)[]
        {
            ("rechnen-ab", """{"datum":"2026-11-01"}""", (slug, cookie, rumpf, auth, herkunft, stueckeln, typ) =>
                _api.SetzeRechnenAbAsync(slug, cookie, rumpf, typ, stueckeln, auth, herkunft)),
            ("erledigt-heisst", $$"""{"spalteId":{{pruefung}}}""", (slug, cookie, rumpf, auth, herkunft, stueckeln, typ) =>
                _api.SetzeErledigtHeisstAsync(slug, cookie, rumpf, typ, stueckeln, auth, herkunft))
        };
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);

        foreach (var (name, gut, sende) in wege)
        {
            BerichtsbasisApi.PruefeFehler(await sende(Slug, null, gut, null, null, false, BerichtsbasisApi.Json), 401, "anmeldung.erforderlich");
            BerichtsbasisApi.PruefeFehler(await sende(Slug, "kanbanE.sitzung=erfunden", gut, null, null, false, BerichtsbasisApi.Json), 401, "anmeldung.erforderlich");
            var mitKey = await sende(Slug, null, gut, key, null, false, BerichtsbasisApi.Json);
            BerichtsbasisApi.PruefeFehler(mitKey, 403, "anmeldung.sitzung-erforderlich");
            var keyAnderesBoard = await sende("gibt-es-nicht", null, "kein json", key, null, false, "text/plain");
            Assert.That((keyAnderesBoard.Status, keyAnderesBoard.Inhalt), Is.EqualTo((mitKey.Status, mitKey.Inhalt)), $"{name}: ein Key erfährt nichts über Board und Körper");
            var keyUndCookie = await sende(Slug, Mi, gut, key, null, false, BerichtsbasisApi.Json);
            Assert.That((keyUndCookie.Status, keyUndCookie.Inhalt), Is.EqualTo((mitKey.Status, mitKey.Inhalt)), $"{name}: Key und Cookie");

            var unbekannt = await sende("gibt-es-nicht", Mi, gut, null, null, false, BerichtsbasisApi.Json);
            BerichtsbasisApi.PruefeFehler(unbekannt, 404, "board.nicht-gefunden");
            foreach (var wer in new[] { "ab", "xa" })
            {
                var verborgen = await sende(Slug, vergabe.Cookie(wer), gut, null, null, false, BerichtsbasisApi.Json);
                Assert.That((verborgen.Status, verborgen.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), $"{name}: {wer} sieht das Board nicht");
            }

            foreach (var wer in new[] { "tk", "jb" })
            {
                BerichtsbasisApi.PruefeFehler(await sende(Slug, vergabe.Cookie(wer), gut, null, null, false, BerichtsbasisApi.Json), 403, "recht.fehlt");
            }

            BerichtsbasisApi.PruefeFehler(await sende(Slug, Mi, gut, null, "https://boese.example", false, BerichtsbasisApi.Json), 403, "herkunft.unzulaessig");
            foreach (var typ in new[] { "text/plain", "application/x-www-form-urlencoded", "multipart/form-data" })
            {
                BerichtsbasisApi.PruefeFehler(await sende(Slug, Mi, gut, null, null, false, typ), 415, "anfrage.kein-json");
            }

            foreach (var gestueckelt in new[] { false, true })
            {
                BerichtsbasisApi.PruefeFehler(await sende(Slug, Mi, gut.PadRight(1025), null, null, gestueckelt, BerichtsbasisApi.Json), 413, "anfrage.zu-gross");
            }
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile");
        Assert.That((await sendeAlsSuperadminAsync()).Status, Is.EqualTo(200), "der Superadmin ohne eigenes Recht richtet ein");

        async Task<Apiantwort> sendeAlsSuperadminAsync() => await _api.SetzeRechnenAbAsync(Slug, vergabe.Cookie("sa"), """{"datum":"2026-11-02"}""");
    }

    // Matrix I0080 C und D: Form, Typ und Wert. Form → anfrage.ungueltig; richtiger Typ, falscher Wert → berichtsbasis.*-ungueltig; nichts wird geschrieben.
    public async Task DannWeistDieFormUndDerWertAbUndSchreibtNichtsAsync()
    {
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var formen = new[] { "{}", """{"datum":20261101}""", """{"datum":true}""", """{"datum":["2026-11-01"]}""", """{"datum":{}}""", """{"datum":"2026-11-01","datum":"2026-12-01"}""",
            """{"datum":"2026-11-01","extra":1}""", """{"spalteId":3}""", """{"Datum":"2026-11-01"}""", "[]", "x", "null", "\"2026-11-01\"", "" };
        foreach (var form in formen)
        {
            var antwort = await _api.SetzeRechnenAbAsync(Slug, Mi, form);
            BerichtsbasisApi.PruefeFehler(antwort, 400, "anfrage.ungueltig");
        }

        var werte = new[] { "", "2026-1-1", "2026-11-01T00:00:00", " 2026-11-01", "2026-11-01 ", "01.11.2026", "2026-02-30", "2026-13-01", "1999-12-31", "2101-01-01", "0001-01-01", "9999-12-31",
            "２０２６-１１-０１", "٢٠٢٦-١١-٠١", "2026‐11‐01", "2026‑11‑01", "2026-11-0​1", "2025-02-29" };
        foreach (var wert in werte)
        {
            var antwort = await _api.SetzeRechnenAbAsync(Slug, Mi, JsonSerializer.Serialize(new { datum = wert }));
            BerichtsbasisApi.PruefeFehler(antwort, 400, "berichtsbasis.datum-ungueltig");
        }

        var spaltenformen = new[] { "{}", """{"spalteId":"7"}""", """{"spalteId":true}""", """{"spalteId":[7]}""", """{"spalteId":3,"spalteId":4}""", """{"spalteId":3,"extra":1}""", """{"datum":"2026-11-01"}""" };
        foreach (var form in spaltenformen)
        {
            var antwort = await _api.SetzeErledigtHeisstAsync(Slug, Mi, form);
            var erwartet = form.Contains("\"spalteId\":\"7\"") || form.Contains("true") || form.Contains("[7]") ? "berichtsbasis.spalte-ungueltig" : "anfrage.ungueltig";
            BerichtsbasisApi.PruefeFehler(antwort, 400, erwartet);
        }

        foreach (var wert in new[] { "0", "-1", "1.0", "1e0", "2147483648", "99999999999999999999", "\"\"", "-0" })
        {
            BerichtsbasisApi.PruefeFehler(await _api.SetzeErledigtHeisstAsync(Slug, Mi, $$"""{"spalteId":{{wert}}}"""), 400, "berichtsbasis.spalte-ungueltig");
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile");

        Assert.That(BerichtsbasisApi.LiesStand(await SetzeDatumAsync("2000-01-01")).RechnenAb, Is.EqualTo("2000-01-01"), "unterste Grenze gilt");
        Assert.That(BerichtsbasisApi.LiesStand(await SetzeDatumAsync("2100-12-31")).RechnenAb, Is.EqualTo("2100-12-31"), "oberste Grenze gilt");
        Assert.That(BerichtsbasisApi.LiesStand(await SetzeDatumAsync("2028-02-29")).RechnenAb, Is.EqualTo("2028-02-29"), "Schalttag gilt");
        var leer = await _api.SetzeRechnenAbAsync(Slug, Mi, """{"datum":""}""");
        BerichtsbasisApi.PruefeFehler(leer, 400, "berichtsbasis.datum-ungueltig");
        Assert.That((await LiesAsync()).RechnenAb, Is.EqualTo("2028-02-29"), "der leere Text setzt nicht zurück");
    }

    // Matrix I0080 E1–E4, H: eine fremde, entfernte oder erfundene Spalte ist byte-gleich 404; eine Spalte, auf die „Erledigt heißt“ zeigt, lässt sich nicht entfernen.
    public async Task DannHaeltDieEinstellungDieSpalteFestUndNurEigeneSpaltenGeltenAsync()
    {
        var pruefung = await SpalteAsync("Prüfung");
        var arbeit = await SpalteAsync("In Arbeit");
        var anderesBoard = await Spalten("betrieb");
        var entfernt = (await _spalten.LegeAnAsync(Slug, Mi, """{"name":"Weg"}""")).Inhalt;
        var entferntId = JsonDocument.Parse(entfernt).RootElement.GetProperty("id").GetInt32();
        Assert.That((await _spalten.EntferneAsync(Slug, entferntId.ToString(), Mi)).Status, Is.EqualTo(204));
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);

        var erste = await SetzeSpalteAsync(anderesBoard);
        BerichtsbasisApi.PruefeFehler(erste, 404, "spalte.nicht-gefunden");
        foreach (var id in new[] { entferntId, 987654 })
        {
            var antwort = await SetzeSpalteAsync(id);
            Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((erste.Status, erste.Inhalt)), $"Spalte {id}: byte-gleich zur fremden");
        }

        Assert.That(erste.Inhalt, Does.Not.Contain(anderesBoard.ToString()), "keine Id im Text");
        var superadmin = await _api.SetzeErledigtHeisstAsync(Slug, vergabe.Cookie("sa"), $$"""{"spalteId":{{anderesBoard}}}""");
        Assert.That((superadmin.Status, superadmin.Inhalt), Is.EqualTo((erste.Status, erste.Inhalt)), "auch der Superadmin findet die Spalte eines anderen Boards nicht");
        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "nichts geschrieben");

        Assert.That((await SetzeSpalteAsync(pruefung)).Status, Is.EqualTo(200));
        var verwendet = await _spalten.EntferneAsync(Slug, pruefung.ToString(), Mi);
        SpaltenApi.PruefeFehler(verwendet, 409, "spalte.in-verwendung");
        Assert.That((await _spalten.EntferneAsync(Slug, arbeit.ToString(), Mi)).Status, Is.EqualTo(204), "eine Spalte, auf die nichts zeigt, geht");
        Assert.That((await _api.SetzeErledigtHeisstAsync(Slug, Mi, """{"spalteId":null}""")).Status, Is.EqualTo(200));
        Assert.That((await _spalten.EntferneAsync(Slug, pruefung.ToString(), Mi)).Status, Is.EqualTo(204), "nach dem Zurücksetzen hält nichts mehr");
        Assert.That((await LiesAsync()).Name, Is.EqualTo(await AbschlussAsync()), "die Abschlussspalte zählt wieder");

        async Task<int> Spalten(string titel)
        {
            await vergabe.LegeBoardAnAsync("mi", "Betrieb");
            return (await _spalten.LiesAsync(titel, Mi)).Last().Id;
        }
    }

    // Matrix I0080 F1–F6, J: Lese-Weg für jeden Sichtberechtigten (auch mit Key), nie für Unsichtbare; Cache-Kopf; der Weckruf ohne Inhalt.
    public async Task DannLiestDerLeseWegNurFuerSichtberechtigteUndWecktOhneInhaltAsync()
    {
        var key = await vergabe.KeyVonAsync("mi");
        foreach (var wer in new[] { "mi", "tk", "jb", "sa" })
        {
            var antwort = await _api.LiesAsync(Slug, vergabe.Cookie(wer));
            Assert.That(antwort.Status, Is.EqualTo(200), wer);
            Assert.That(antwort.Kopfzeilen.Select(kopf => kopf.ToLowerInvariant()), Has.Some.StartWith("cache-control:").And.Some.Contain("no-store"), "keine Ablage im Zwischenspeicher");
        }

        Assert.That((await _api.LiesAsync(Slug, null, key)).Status, Is.EqualTo(200), "ein Key darf lesen");
        var unbekannt = await _api.LiesAsync("gibt-es-nicht", Mi);
        BerichtsbasisApi.PruefeFehler(unbekannt, 404, "board.nicht-gefunden");
        foreach (var wer in new[] { "ab", "xa" })
        {
            var verborgen = await _api.LiesAsync(Slug, vergabe.Cookie(wer));
            Assert.That((verborgen.Status, verborgen.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), wer);
        }

        BerichtsbasisApi.PruefeFehler(await _api.LiesAsync(Slug, null), 401, "anmeldung.erforderlich");

        await vergabe.LiesStromAsync("jb", async liesJb =>
        {
            var pruefung = await SpalteAsync("Prüfung");
            Assert.That((await SetzeDatumAsync("2026-11-01")).Status, Is.EqualTo(200));
            var rahmen = await liesJb();
            Assert.That(rahmen?.Art, Is.EqualTo("board.berichtsbasis-geaendert"));
            using var daten = JsonDocument.Parse(rahmen!.Daten);
            Assert.That(daten.RootElement.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "id", "art", "board", "zeit" }));
            Assert.That(rahmen.Daten, Does.Not.Contain("2026-11-01").And.Not.Contain("Prüfung").And.Not.Contain(pruefung.ToString() + ",").And.Not.Contain("spalte"));

            Assert.That((await SetzeDatumAsync("2026-11-01")).Status, Is.EqualTo(200), "derselbe Wert weckt nicht");
            BerichtsbasisApi.PruefeFehler(await _api.SetzeRechnenAbAsync(Slug, vergabe.Cookie("jb"), """{"datum":"2026-12-01"}"""), 403, "recht.fehlt");
            Assert.That((await SetzeSpalteAsync(pruefung)).Status, Is.EqualTo(200));
            var zweiter = await liesJb();
            Assert.That(zweiter?.Art, Is.EqualTo("board.berichtsbasis-geaendert"), "der nächste Rahmen ist der der Spalte, die Abweisungen und der gleiche Wert weckten nicht");
        });
    }

    // Matrix I0080 I: Duplizieren trägt die Einstellung auf die neue Spalte.
    public async Task DannTraegtDieKopieDieEinstellungAufIhreEigeneSpalteAsync()
    {
        var pruefung = await SpalteAsync("Prüfung");
        await SetzeDatumAsync("2026-11-01");
        await SetzeSpalteAsync(pruefung);
        var boards = new BoardApi(vergabe.Instanz);
        var kopie = await boards.SendeKopieAsync(Slug, """{"titel":"Kopie Berichte"}""", Mi);
        Assert.That(kopie.Status, Is.EqualTo(201), kopie.Inhalt);
        var kopieSlug = JsonDocument.Parse(kopie.Inhalt).RootElement.GetProperty("slug").GetString()!;

        var stand = BerichtsbasisApi.LiesStand(await _api.LiesAsync(kopieSlug, Mi));
        var kopienPruefung = (await _spalten.LiesAsync(kopieSlug, Mi)).Single(spalte => spalte.Name == "Prüfung").Id;
        Assert.That(stand, Is.EqualTo(new BerichtsbasisApi.Berichtsbasisstand("2026-11-01", kopienPruefung, "Prüfung", true)));
        Assert.That(kopienPruefung, Is.Not.EqualTo(pruefung), "eine neue Spalte, nie die der Vorlage");
        Assert.That(await LiesAsync(), Is.EqualTo(new BerichtsbasisApi.Berichtsbasisstand("2026-11-01", pruefung, "Prüfung", true)), "die Vorlage bleibt");
    }

    // Matrix I0080 B1 und archiviert: die falsche Methode setzt nichts zurück; ein archiviertes Board lässt die Wege wie ein unbekanntes ab.
    public async Task DannSetztNurPutUndDasArchivierteBoardWeistAlleDreiWegeAbAsync()
    {
        await SetzeDatumAsync("2026-11-01");
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        foreach (var weg in new[] { "rechnen-ab", "erledigt-heisst" })
        {
            foreach (var methode in new[] { HttpMethod.Delete, HttpMethod.Patch, HttpMethod.Post })
            {
                var antwort = await _api.SendeMitMethodeAsync(methode, Slug, weg, Mi);
                Assert.That(antwort.Status, Is.EqualTo(405), $"{methode} {weg}");
            }
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "keine falsche Methode setzt etwas zurück");

        var archiv = new BoardarchivApi(vergabe.Instanz, Mi);
        await archiv.ArchiviereAsync(Slug, "Entwicklung");
        var archiviert = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var wege = new (string Name, Func<string, string, Task<Apiantwort>> Sende)[]
        {
            ("GET berichtsbasis", (slug, cookie) => _api.LiesAsync(slug, cookie)),
            ("PUT rechnen-ab", (slug, cookie) => _api.SetzeRechnenAbAsync(slug, cookie, """{"datum":"2026-12-01"}""")),
            ("PUT erledigt-heisst", (slug, cookie) => _api.SetzeErledigtHeisstAsync(slug, cookie, """{"spalteId":null}"""))
        };
        foreach (var (name, sende) in wege)
        {
            foreach (var wer in new[] { "mi", "sa" })
            {
                var unbekannt = await sende("gibt-es-nicht", vergabe.Cookie(wer));
                BerichtsbasisApi.PruefeFehler(unbekannt, 404, "board.nicht-gefunden");
                var antwort = await sende(Slug, vergabe.Cookie(wer));
                Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), $"{name} als {wer}: wie ein unbekanntes Board");
            }
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(archiviert), "kein Weg ändert auf dem archivierten Board eine Zeile");
        await archiv.HoleZurueckAsync(Slug, "Entwicklung");
        Assert.That((await LiesAsync()).RechnenAb, Is.EqualTo("2026-11-01"), "nach dem Zurückholen wie vorher");
    }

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

    public Task WarteAufOffeneStroemeAsync(int anzahl) => vergabe.WarteAufOffeneStroemeAsync(anzahl);

    // Das zweite Fenster des Tests: ein anderer Mensch ändert die Einstellung über die API.
    public async Task AndereSitzungSetztAsync(string? datum, string? spalte)
    {
        var rumpfDatum = datum is null ? """{"datum":null}""" : $$"""{"datum":"{{datum}}"}""";
        Assert.That((await _api.SetzeRechnenAbAsync(Slug, Mi, rumpfDatum)).Status, Is.EqualTo(200));
        var rumpfSpalte = spalte is null ? """{"spalteId":null}""" : $$"""{"spalteId":{{await SpalteAsync(spalte)}}}""";
        Assert.That((await _api.SetzeErledigtHeisstAsync(Slug, Mi, rumpfSpalte)).Status, Is.EqualTo(200));
    }

    public async Task AndereSitzungBenenntDieSpalteUmAsync(string name, string neu)
    {
        var antwort = await _spalten.BenenneUmAsync(Slug, (await SpalteAsync(name)).ToString(), Mi, JsonSerializer.Serialize(new { name = neu }));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    // Füllt das Board bis zur Höchstzahl aktiver Spalten (50); die Namen „Spalte 05“ … stehen in der Reihenfolge des Boards.
    public async Task GegebenEinBoardMitFuenfzigSpaltenAsync()
    {
        var vorhanden = (await _spalten.LiesAsync(Slug, Mi)).Count;
        for (var nummer = 1; vorhanden < 50; nummer++, vorhanden++)
        {
            var antwort = await _spalten.LegeAnAsync(Slug, Mi, JsonSerializer.Serialize(new { name = $"Spalte {nummer:00}", index = vorhanden - 1 }));
            Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        }
    }

    public async Task<IReadOnlyList<string>> SpaltennamenInReihenfolgeAsync() => (await _spalten.LiesAsync(Slug, Mi)).Select(spalte => spalte.Name).ToList();

    public async Task AndereSitzungEntferntDieSpalteAsync(string name)
    {
        var antwort = await _spalten.EntferneAsync(Slug, (await SpalteAsync(name)).ToString(), Mi);
        Assert.That(antwort.Status, Is.EqualTo(204));
    }

    public async Task GegebenEineSpalteMitDemNamenAsync(string name)
    {
        var antwort = await _spalten.LegeAnAsync(Slug, Mi, JsonSerializer.Serialize(new { name }));
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
    }

    public async Task DannLiestDieApiAsync(string? datum, string? spalte)
    {
        // Der Klick und die Antwort der Anwendung sind nebenläufig: der Lese-Weg wird bis zu fünf Sekunden nachgefragt, bevor er als falsch gilt.
        var stand = await LiesAsync();
        for (var versuch = 0; versuch < 50 && (stand.RechnenAb != datum || stand.Gesetzt != (spalte is not null) || (spalte is not null && stand.Name != spalte)); versuch++)
        {
            await Task.Delay(100);
            stand = await LiesAsync();
        }

        Assert.That(stand.RechnenAb, Is.EqualTo(datum));
        Assert.That((stand.Gesetzt, stand.Gesetzt ? stand.Name : null), Is.EqualTo((spalte is not null, spalte)));
    }

    private static async Task<int> Datenbank(string verbindung, string sql) => await ZaehleAsync(verbindung, sql);

    private static async Task<int> ZaehleAsync(string verbindung, string sql)
    {
        await using var sqlVerbindung = new Microsoft.Data.SqlClient.SqlConnection(verbindung);
        await sqlVerbindung.OpenAsync();
        await using var befehl = sqlVerbindung.CreateCommand();
        befehl.CommandText = sql;
        return (int)(await befehl.ExecuteScalarAsync())!;
    }

    public ValueTask DisposeAsync() => vergabe.DisposeAsync();
}
