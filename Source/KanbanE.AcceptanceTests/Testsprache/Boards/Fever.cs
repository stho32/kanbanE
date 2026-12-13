using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

// Testsprache „Fever-Einstellungen eines Boards“ (R00131, ADR-0086): Gegeben „Entwicklung“ von mi (Administratorin), tk bearbeitet, jb eingeladen, ab ohne Recht. Alles über die Wege der Anwendung;
// Bestände über die Testumgebung. Die Wettläufe stehen in den Integrationstests, die Oberfläche in den Browsertests.
internal sealed class Fever(Rechtevergabe vergabe) : IAsyncDisposable
{
    private const string Slug = Rechtevergabe.Board;
    private const string Vorgaben = "-|95|5|10-70|30-100|tag|-|perzentil,wochentage,gelb,rot,aufloesung";
    private const string Alle = """{"puffer":14,"perzentil":85,"wochentage":7,"gelb":{"von":20,"bis":60},"rot":{"von":40,"bis":90},"aufloesung":"woche","zieltermin":"2027-03-31"}""";
    private const string AlleStand = "14|85|7|20-60|40-90|woche|2027-03-31|";
    private readonly FeverApi _api = new(vergabe.Instanz);

    public static async Task<Fever> GegebenEntwicklungAsync()
    {
        var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        try
        {
            await vergabe.GegebenHatAsync("tk", "bearbeiten");
            await vergabe.GegebenHatAsync("jb", "eingeladen");
            return new Fever(vergabe);
        }
        catch
        {
            await vergabe.DisposeAsync();
            throw;
        }
    }

    public Rechtevergabe Vergabe => vergabe;

    public FeverApi Api => _api;

    public string Mi => vergabe.Cookie("mi");

    public async Task<string> LiesAsync(string? wer = null) => FeverApi.LiesStand(await _api.LiesAsync(Slug, wer is null ? Mi : vergabe.Cookie(wer)));

    public Task<Apiantwort> SetzeAsync(string rumpf) => _api.SetzeAsync(Slug, Mi, rumpf);

    public async Task GegebenAlleSiebenWerteGesetztAsync() => Assert.That(FeverApi.LiesStand(await SetzeAsync(Alle)), Is.EqualTo(AlleStand));

    // Kontrollpaar K1–K4: Vorgaben ohne Zeile, setzen und zurücklesen, nur Genanntes, zurücksetzen je Feld; die Antwort ist der ganze Stand und gleich dem Lese-Weg.
    public async Task DannGeltenDieVorgabenSetztUndLiestDieApiUndSetztJeFeldZurueckAsync()
    {
        foreach (var wer in new[] { "mi", "tk", "jb" })
        {
            Assert.That(await LiesAsync(wer), Is.EqualTo(Vorgaben), $"{wer} liest die Vorgaben");
        }

        Assert.That(await Datenbank(vergabe.Verbindung, "SELECT COUNT(*) FROM dbo.BoardFever"), Is.Zero, "Lesen legt keine Zeile an");
        var lesen = await _api.LiesAsync(Slug, Mi);
        Assert.That(lesen.Kopfzeilen, Has.Some.Matches<string>(zeile => zeile.StartsWith("cache-control:", StringComparison.OrdinalIgnoreCase) && (zeile.Contains("no-store") || zeile.Contains("private"))));

        var gesetzt = await SetzeAsync("""{"puffer":14,"perzentil":85,"gelb":{"von":10,"bis":60},"zieltermin":"2026-12-31"}""");
        var erwartet = "14|85|5|10-60|30-100|tag|2026-12-31|wochentage,rot,aufloesung";
        Assert.That(FeverApi.LiesStand(gesetzt), Is.EqualTo(erwartet), "die Antwort nennt den ganzen Stand");
        Assert.That(await LiesAsync(), Is.EqualTo(erwartet));
        Assert.That(await LiesAsync("jb"), Is.EqualTo(erwartet), "auch der Eingeladene liest den Stand");
        Assert.That(await Datenbank(vergabe.Verbindung, "SELECT COUNT(*) FROM dbo.BoardFever"), Is.EqualTo(1));
        Assert.That(await Datenbank(vergabe.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'board.fever-gesetzt'"), Is.EqualTo(1));

        Assert.That(FeverApi.LiesStand(await SetzeAsync("""{"perzentil":70}""")), Is.EqualTo("14|70|5|10-60|30-100|tag|2026-12-31|wochentage,rot,aufloesung"), "ein fehlendes Feld bleibt");
        Assert.That(FeverApi.LiesStand(await SetzeAsync("""{"puffer":null}""")), Is.EqualTo("-|70|5|10-60|30-100|tag|2026-12-31|wochentage,rot,aufloesung"), "null setzt nur dieses Feld zurück");
        Assert.That(FeverApi.LiesStand(await SetzeAsync("""{"gelb":null}""")), Is.EqualTo("-|70|5|10-70|30-100|tag|2026-12-31|wochentage,gelb,rot,aufloesung"), "die Zone geht auf die Vorgabe zurück");

        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        Assert.That(FeverApi.LiesStand(await SetzeAsync("""{"perzentil":70}""")), Is.EqualTo(await LiesAsync()), "derselbe Wert: 200 mit dem Stand");
        Assert.That(FeverApi.LiesStand(await SetzeAsync("""{"puffer":null}""")), Is.EqualTo(await LiesAsync()), "null auf ein Feld ohne Wert");
        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "unverändert schreibt nichts: keine Zeile, kein Ereignis");

        Assert.That(FeverApi.LiesStand(await SetzeAsync("""{"perzentil":95}""")), Does.StartWith("-|95|").And.Not.Contain("perzentil"), "ein Wert gleich der Vorgabe gilt als gesetzt");
        Assert.That(await Datenbank(vergabe.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'board.fever-gesetzt'"), Is.EqualTo(5));
        var boardlesen = await vergabe.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/boards/{Slug}", Cookie: Mi));
        Assert.That(boardlesen.Status, Is.EqualTo(200));
        Assert.That(boardlesen.Inhalt, Does.Not.Contain("perzentil").And.Not.Contain("zieltermin"), "das Boardlesen trägt keine Fever-Werte");
    }

    // Matrix I0081 A: je Abweisung dieselbe Reihenfolge; nach jeder keine geschriebene Zeile.
    public async Task DannWerdenFremdeKeysUndOhneRechtNachAusweisBoardUndRechtAbgewiesenAsync()
    {
        await GegebenAlleSiebenWerteGesetztAsync();
        var key = await vergabe.KeyVonAsync("mi");
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var zeile = await Datenbank(vergabe.Verbindung, "SELECT CHECKSUM_AGG(CHECKSUM(*)) FROM dbo.BoardFever");
        var gut = """{"perzentil":70}""";

        FeverApi.PruefeFehler(await _api.SetzeAsync(Slug, null, gut), 401, "anmeldung.erforderlich");
        FeverApi.PruefeFehler(await _api.SetzeAsync(Slug, "kanbanE.sitzung=erfunden", gut), 401, "anmeldung.erforderlich");
        var mitKey = await _api.SetzeAsync(Slug, null, gut, autorisierung: key);
        FeverApi.PruefeFehler(mitKey, 403, "anmeldung.sitzung-erforderlich");
        var keyAnderesBoard = await _api.SetzeAsync("gibt-es-nicht", null, "kein json", "text/plain", autorisierung: key);
        Assert.That((keyAnderesBoard.Status, keyAnderesBoard.Inhalt), Is.EqualTo((mitKey.Status, mitKey.Inhalt)), "ein Key erfährt nichts über Board und Körper");
        var keyUndCookie = await _api.SetzeAsync(Slug, Mi, gut, autorisierung: key);
        Assert.That((keyUndCookie.Status, keyUndCookie.Inhalt), Is.EqualTo((mitKey.Status, mitKey.Inhalt)), "Key und Cookie");
        var dreiKib = new string('x', 3072);
        Assert.That((await _api.SetzeAsync(Slug, null, dreiKib, autorisierung: key)).Inhalt, Is.EqualTo(mitKey.Inhalt), "der große Körper wird nicht einmal gelesen");

        var unbekannt = await _api.SetzeAsync("gibt-es-nicht", Mi, gut);
        FeverApi.PruefeFehler(unbekannt, 404, "board.nicht-gefunden");
        foreach (var wer in new[] { "ab", "xa" })
        {
            foreach (var rumpf in new[] { gut, "{", "{}", dreiKib })
            {
                var verborgen = await _api.SetzeAsync(Slug, vergabe.Cookie(wer), rumpf);
                Assert.That((verborgen.Status, verborgen.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), $"{wer} sieht das Board nicht");
            }
        }

        foreach (var wer in new[] { "tk", "jb" })
        {
            var erste = await _api.SetzeAsync(Slug, vergabe.Cookie(wer), gut);
            FeverApi.PruefeFehler(erste, 403, "recht.fehlt");
            foreach (var rumpf in new[] { "{", "{}", dreiKib, """{"perzentil":3}""" })
            {
                var antwort = await _api.SetzeAsync(Slug, vergabe.Cookie(wer), rumpf);
                Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((erste.Status, erste.Inhalt)), $"{wer}: das Recht kommt vor dem Körper");
            }
        }

        FeverApi.PruefeFehler(await _api.SetzeAsync(Slug, Mi, gut, herkunft: "https://boese.example"), 403, "herkunft.unzulaessig");
        foreach (var typ in new[] { "text/plain", "application/x-www-form-urlencoded", "multipart/form-data", "application/merge-patch+json", "application/json-patch+json" })
        {
            FeverApi.PruefeFehler(await _api.SetzeAsync(Slug, Mi, gut, typ), 415, "anfrage.kein-json");
        }

        FeverApi.PruefeFehler(await _api.SetzeAsync(Slug, Mi, gut.PadRight(1025)), 413, "anfrage.zu-gross");
        FeverApi.PruefeFehler(await _api.SetzeAsync(Slug, Mi, gut.PadRight(1025), gestueckelt: true), 413, "anfrage.zu-gross");
        FeverApi.PruefeFehler(await _api.SetzeAsync(Slug, Mi, "{", "text/plain"), 415, "anfrage.kein-json");
        var zu = await _api.SetzeAsync(Slug, Mi, "{", gestueckelt: false);
        Assert.That(zu.Status, Is.EqualTo(400));

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile");
        Assert.That(await Datenbank(vergabe.Verbindung, "SELECT CHECKSUM_AGG(CHECKSUM(*)) FROM dbo.BoardFever"), Is.EqualTo(zeile), "die Zeile ist byte-gleich");
        Assert.That(FeverApi.LiesStand(await _api.SetzeAsync(Slug, vergabe.Cookie("sa"), gut)), Does.StartWith("14|70|"), "der Superadmin ohne eigenes Recht ändert");
        Assert.That(FeverApi.LiesStand(await _api.SetzeAsync(Slug, Mi, gut.PadRight(1024))), Does.StartWith("14|70|"), "genau 1024 Byte gelten");
    }

    // Matrix I0081 B und D: Form, Typ, Wert. Form → anfrage.ungueltig; richtiger Typ, falscher Wert → fever.*-ungueltig; nichts wird geschrieben; die Grenzen beider Seiten gelten.
    public async Task DannWeistDieFormUndDerWertAbUndSchreibtNichtsAsync()
    {
        await GegebenAlleSiebenWerteGesetztAsync();
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var zeile = await Datenbank(vergabe.Verbindung, "SELECT CHECKSUM_AGG(CHECKSUM(*)) FROM dbo.BoardFever");

        var formen = new[] { "", "x", "{", """{"puffer":5,}""", "// c", "[]", "null", "\"x\"", "5", "{}", """{"puffer":5,"foo":1}""", """{"Puffer":5}""", """{"PUFFER":5}""", """{"vorgabe":[]}""",
            """{"boardId":7}""", """{"geaendertVonBenutzerId":1}""", """{"rechnenAb":"2026-11-01"}""", """{"__proto__":{}}""", """{"zieltermin ":"2027-01-01"}""", """{"puffer":5,"puffer":null}""",
            """{"puffer":null,"puffer":5}""", """{"puffer":5,"puffer":9}""", """{"gelb":{"von":1,"bis":2},"gelb":null}""", """{"gelb":{"von":1,"von":2,"bis":3}}""", """{"titel":"x"}""", """{"slug":"x"}""" };
        foreach (var form in formen)
        {
            FeverApi.PruefeFehler(await SetzeAsync(form), 400, "anfrage.ungueltig");
        }

        var wertfehler = new (string Rumpf, string Fehler)[]
        {
            ("""{"puffer":0}""", "fever.puffer-ungueltig"), ("""{"puffer":-1}""", "fever.puffer-ungueltig"), ("""{"puffer":3651}""", "fever.puffer-ungueltig"), ("""{"puffer":2147483648}""", "fever.puffer-ungueltig"),
            ("""{"puffer":1.5}""", "fever.puffer-ungueltig"), ("""{"puffer":14.0}""", "fever.puffer-ungueltig"), ("""{"puffer":1e1}""", "fever.puffer-ungueltig"), ("""{"puffer":"7"}""", "fever.puffer-ungueltig"),
            ("""{"puffer":true}""", "fever.puffer-ungueltig"), ("""{"puffer":[14]}""", "fever.puffer-ungueltig"), ("""{"puffer":99999999999999999999}""", "fever.puffer-ungueltig"),
            ("""{"perzentil":0}""", "fever.perzentil-ungueltig"), ("""{"perzentil":49}""", "fever.perzentil-ungueltig"), ("""{"perzentil":90}""", "fever.perzentil-ungueltig"), ("""{"perzentil":100}""", "fever.perzentil-ungueltig"),
            ("""{"perzentil":95.0}""", "fever.perzentil-ungueltig"), ("""{"perzentil":9.5e1}""", "fever.perzentil-ungueltig"), ("""{"perzentil":"95"}""", "fever.perzentil-ungueltig"),
            ("""{"wochentage":0}""", "fever.wochentage-ungueltig"), ("""{"wochentage":4}""", "fever.wochentage-ungueltig"), ("""{"wochentage":6}""", "fever.wochentage-ungueltig"), ("""{"wochentage":"5"}""", "fever.wochentage-ungueltig"),
            ("""{"wochentage":true}""", "fever.wochentage-ungueltig"),
            ("""{"gelb":{}}""", "fever.zonen-ungueltig"), ("""{"gelb":{"von":10}}""", "fever.zonen-ungueltig"), ("""{"gelb":{"bis":70}}""", "fever.zonen-ungueltig"),
            ("""{"gelb":{"von":null,"bis":null}}""", "fever.zonen-ungueltig"), ("""{"gelb":[10,70]}""", "fever.zonen-ungueltig"), ("""{"gelb":10}""", "fever.zonen-ungueltig"),
            ("""{"gelb":{"von":10,"bis":70,"x":1}}""", "fever.zonen-ungueltig"), ("""{"gelb":{"von":-1,"bis":10}}""", "fever.zonen-ungueltig"), ("""{"gelb":{"von":10,"bis":1001}}""", "fever.zonen-ungueltig"), ("""{"gelb":{"von":2.5,"bis":10}}""", "fever.zonen-ungueltig"),
            ("""{"gelb":{"von":"10","bis":20}}""", "fever.zonen-ungueltig"), ("""{"rot":{"von":1e2,"bis":200}}""", "fever.zonen-ungueltig"),
            ("""{"aufloesung":"Tag"}""", "fever.aufloesung-ungueltig"), ("""{"aufloesung":" tag"}""", "fever.aufloesung-ungueltig"), ("""{"aufloesung":"tag\u0000"}""", "fever.aufloesung-ungueltig"),
            ("""{"aufloesung":"tage"}""", "fever.aufloesung-ungueltig"), ("""{"aufloesung":7}""", "fever.aufloesung-ungueltig"), ("""{"aufloesung":""}""", "fever.aufloesung-ungueltig"), ("""{"aufloesung":"null"}""", "fever.aufloesung-ungueltig"),
            ("""{"zieltermin":"1999-12-31"}""", "fever.zieltermin-ungueltig"), ("""{"zieltermin":"2101-01-01"}""", "fever.zieltermin-ungueltig"), ("""{"zieltermin":"2026-02-30"}""", "fever.zieltermin-ungueltig"),
            ("""{"zieltermin":"2027-02-29"}""", "fever.zieltermin-ungueltig"), ("""{"zieltermin":"2026-1-1"}""", "fever.zieltermin-ungueltig"), ("""{"zieltermin":"2026-11-01T00:00:00"}""", "fever.zieltermin-ungueltig"),
            ("""{"zieltermin":"２０２６-１２-３１"}""", "fever.zieltermin-ungueltig"), ("""{"zieltermin":"٢٠٢٦-١٢-٣١"}""", "fever.zieltermin-ungueltig"), ("""{"zieltermin":"2026‑12‑31"}""", "fever.zieltermin-ungueltig"),
            ("""{"zieltermin":"2026-12-31 "}""", "fever.zieltermin-ungueltig"), ("""{"zieltermin":""}""", "fever.zieltermin-ungueltig"), ("""{"zieltermin":20261231}""", "fever.zieltermin-ungueltig"),
            ("""{"zieltermin":["2026-12-31"]}""", "fever.zieltermin-ungueltig"), ("""{"zieltermin":true}""", "fever.zieltermin-ungueltig"),
            ("""{"perzentil":70,"zieltermin":"x"}""", "fever.zieltermin-ungueltig"), ("""{"puffer":99999,"perzentil":70}""", "fever.puffer-ungueltig"),
            ("""{"zieltermin":"x","puffer":0}""", "fever.puffer-ungueltig")
        };
        foreach (var (rumpf, fehler) in wertfehler)
        {
            FeverApi.PruefeFehler(await SetzeAsync(rumpf), 400, fehler);
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile, auch keine Teilwirkung der gültigen Felder");
        Assert.That(await Datenbank(vergabe.Verbindung, "SELECT CHECKSUM_AGG(CHECKSUM(*)) FROM dbo.BoardFever"), Is.EqualTo(zeile), "die Zeile ist byte-gleich");
        Assert.That(await LiesAsync(), Is.EqualTo(AlleStand));

        // Grenzen beider Seiten gelten (Positivkontrollen) und werden unverändert zurückgelesen.
        foreach (var (rumpf, erwartetes) in new[]
        {
            ("""{"puffer":1}""", "1|85|"), ("""{"puffer":3650}""", "3650|85|"), ("""{"perzentil":50}""", "|50|"), ("""{"perzentil":95}""", "|95|"), ("""{"wochentage":5}""", "|5|"),
            ("""{"gelb":{"von":0,"bis":1000},"rot":{"von":0,"bis":1000}}""", "|0-1000|0-1000|"), ("""{"gelb":{"von":1000,"bis":0},"rot":{"von":1000,"bis":0}}""", "|1000-0|1000-0|"),
            ("""{"aufloesung":"monat"}""", "|monat|"), ("""{"zieltermin":"2000-01-01"}""", "|2000-01-01|"), ("""{"zieltermin":"2100-12-31"}""", "|2100-12-31|"), ("""{"zieltermin":"2028-02-29"}""", "|2028-02-29|")
        })
        {
            Assert.That(FeverApi.LiesStand(await SetzeAsync(rumpf)), Does.Contain(erwartetes), rumpf);
        }

        Assert.That(FeverApi.LiesStand(await SetzeAsync("""{"zieltermin":null}""")), Does.Contain("|monat|-|"), "nur JSON-null setzt den Zieltermin zurück");
    }

    // Matrix I0081 D5 und E5: eine Zone allein kann gegen die gespeicherte der anderen gelten oder nicht; geprüft wird am gemischten Stand, die Regel gilt an beiden Enden.
    public async Task DannPruefenDieZonenAmGemischtenStandAsync()
    {
        await GegebenAlleSiebenWerteGesetztAsync();
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);

        foreach (var rumpf in new[] { """{"gelb":{"von":41,"bis":60}}""", """{"gelb":{"von":20,"bis":91}}""", """{"rot":{"von":19,"bis":90}}""", """{"rot":{"von":40,"bis":59}}""",
            """{"gelb":{"von":41,"bis":91},"rot":{"von":40,"bis":90}}""" })
        {
            FeverApi.PruefeFehler(await SetzeAsync(rumpf), 400, "fever.zonen-ungueltig");
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "nichts geschrieben");
        Assert.That(await LiesAsync(), Is.EqualTo(AlleStand));
        Assert.That(FeverApi.LiesStand(await SetzeAsync("""{"gelb":{"von":40,"bis":90}}""")), Does.Contain("|40-90|40-90|"), "gleiche Grenzen gelten");
        FeverApi.PruefeFehler(await SetzeAsync("""{"rot":null}"""), 400, "fever.zonen-ungueltig");
        Assert.That(await LiesAsync(), Does.Contain("|40-90|40-90|"), "das Zurücksetzen von Rot auf die Vorgabe 30→100 läge unter Gelb 40: abgewiesen, nichts geändert");
        Assert.That(FeverApi.LiesStand(await SetzeAsync("""{"gelb":{"von":0,"bis":0},"rot":{"von":0,"bis":0}}""")), Does.Contain("|0-0|0-0|"));
        Assert.That(FeverApi.LiesStand(await SetzeAsync("""{"gelb":null,"rot":null}""")), Does.Contain("|10-70|30-100|"), "beide zusammen zurück auf die Vorgaben");
    }

    // Matrix I0081 Nachbarwege: eine andere Methode setzt nichts und setzt nichts zurück; die Boardwege nehmen den Körper nicht an.
    public async Task DannHatNurPatchWirkungUndAndereMethodenSetzenNichtsAsync()
    {
        await GegebenAlleSiebenWerteGesetztAsync();
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var zeile = await Datenbank(vergabe.Verbindung, "SELECT CHECKSUM_AGG(CHECKSUM(*)) FROM dbo.BoardFever");

        foreach (var methode in new[] { HttpMethod.Put, HttpMethod.Post, HttpMethod.Delete })
        {
            var antwort = await _api.SendeMitMethodeAsync(methode, Slug, Mi, """{"puffer":5}""");
            Assert.That(antwort.Status, Is.AnyOf(404, 405), $"{methode}: nie eine Wirkung");
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher));
        Assert.That(await Datenbank(vergabe.Verbindung, "SELECT CHECKSUM_AGG(CHECKSUM(*)) FROM dbo.BoardFever"), Is.EqualTo(zeile), "DELETE setzt nicht zurück, PUT ersetzt nichts");
        Assert.That(await LiesAsync(), Is.EqualTo(AlleStand));
    }

    // Matrix I0081 E2: wer das Board nicht sieht, erfährt nichts; ohne Ausweis 401; ein Key liest.
    public async Task DannLiestNurWerDasBoardSiehtAsync()
    {
        await GegebenAlleSiebenWerteGesetztAsync();
        var unbekannt = await _api.LiesAsync("gibt-es-nicht", Mi);
        FeverApi.PruefeFehler(unbekannt, 404, "board.nicht-gefunden");
        foreach (var wer in new[] { "ab", "xa" })
        {
            var verborgen = await _api.LiesAsync(Slug, vergabe.Cookie(wer));
            Assert.That((verborgen.Status, verborgen.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), $"{wer} sieht das Board nicht");
        }

        FeverApi.PruefeFehler(await _api.LiesAsync(Slug, null), 401, "anmeldung.erforderlich");
        var keyMi = await vergabe.KeyVonAsync("mi");
        Assert.That(FeverApi.LiesStand(await _api.LiesAsync(Slug, null, keyMi)), Is.EqualTo(AlleStand), "ein Key liest");
        var keyAb = await vergabe.KeyVonAsync("ab");
        var abKey = await _api.LiesAsync(Slug, null, keyAb);
        Assert.That((abKey.Status, abKey.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), "ein Key ohne Sicht erfährt nichts");
        foreach (var wer in new[] { "tk", "jb", "sa" })
        {
            Assert.That(await LiesAsync(wer), Is.EqualTo(AlleStand), wer);
        }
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
    public async Task AndereSitzungSetztAsync(string rumpf) => Assert.That((await SetzeAsync(rumpf)).Status, Is.EqualTo(200));

    public async Task AndereSitzungSetztRechnenAbAsync(string datum)
    {
        var antwort = await new BerichtsbasisApi(vergabe.Instanz).SetzeRechnenAbAsync(Slug, Mi, $$"""{"datum":"{{datum}}"}""");
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    // Der Stand in der Schreibweise von FeverApi.LiesStand; der Klick und die Antwort der Anwendung sind nebenläufig, deshalb wird bis zu fünf Sekunden nachgefragt.
    public async Task DannLiestDieApiAsync(string erwartet)
    {
        var stand = await LiesAsync();
        for (var versuch = 0; versuch < 50 && stand != erwartet; versuch++)
        {
            await Task.Delay(100);
            stand = await LiesAsync();
        }

        Assert.That(stand, Is.EqualTo(erwartet));
    }

    // Die Vorgabewerte der Seite gegen die des Servers (Board ohne Zeile): der Server nennt sie, die Seite zeigt sie.
    public async Task<string> VorgabenDesServersAsync() => await LiesAsync();

    private static async Task<int> Datenbank(string verbindung, string sql)
    {
        await using var sqlVerbindung = new Microsoft.Data.SqlClient.SqlConnection(verbindung);
        await sqlVerbindung.OpenAsync();
        await using var befehl = sqlVerbindung.CreateCommand();
        befehl.CommandText = sql;
        var wert = await befehl.ExecuteScalarAsync();
        return wert is DBNull or null ? 0 : Convert.ToInt32(wert);
    }

    public ValueTask DisposeAsync() => vergabe.DisposeAsync();
}
