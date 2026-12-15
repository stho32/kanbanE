using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

// Testsprache „Termine eines Boards“ (R00129, ADR-0084, Angriffsmatrix I0079): Gegeben „Entwicklung“ von mi (Administratorin), tk bearbeitet, jb eingeladen, ab ohne Recht, der Superadmin
// ohne eigenes Recht. Alles über die Wege der Anwendung; Bestände über die Testumgebung.
internal sealed class Boardtermine(Rechtevergabe vergabe) : IAsyncDisposable
{
    private const string Slug = Rechtevergabe.Board;
    private readonly TermineApi _api = new(vergabe.Instanz);

    public static async Task<Boardtermine> GegebenEntwicklungAsync()
    {
        var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        try
        {
            await vergabe.GegebenHatAsync("tk", "bearbeiten");
            await vergabe.GegebenHatAsync("jb", "eingeladen");
            return new Boardtermine(vergabe);
        }
        catch
        {
            await vergabe.DisposeAsync();
            throw;
        }
    }

    public string Mi => vergabe.Cookie("mi");

    // Kriterium von F0093: der Administrator setzt „Release“ mit Datum, Farbe, Linie und Stärke, die API liest ihn zurück — mit genau den sieben Feldern, für jeden, der das Board sieht.
    public async Task DannLiestDieApiDenGesetztenTerminZurueckAsync()
    {
        var gesetzt = await _api.SetzeAsync(Slug, Mi, TermineApi.Rumpf());
        Assert.That(gesetzt.Status, Is.EqualTo(201), gesetzt.Inhalt);
        var id = TermineApi.LiesId(gesetzt);
        Assert.That(gesetzt.Inhalt, Is.EqualTo($$"""{"id":{{id}},"name":"Release","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick","version":1}"""));

        var erwartet = $$"""{"termine":[{"id":{{id}},"name":"Release","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick","version":1}]}""";
        var key = await vergabe.KeyVonAsync("mi");
        foreach (var antwort in new[] { await _api.LiesAsync(Slug, Mi), await _api.LiesAsync(Slug, vergabe.Cookie("tk")), await _api.LiesAsync(Slug, vergabe.Cookie("jb")),
                     await _api.LiesAsync(Slug, null, key), await _api.LiesAsync(Slug, vergabe.Cookie("sa")) })
        {
            Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((200, erwartet)), "alle, die das Board sehen, lesen dasselbe — auch mit Key");
            Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store"));
        }

        var geaendert = await _api.AendereAsync(Slug, id.ToString(), Mi, TermineApi.Aenderung("Release", "2026-12-19", "red", "gestrichelt", "dick", 1));
        Assert.That((geaendert.Status, geaendert.Inhalt), Is.EqualTo((200, $$"""{"id":{{id}},"name":"Release","datum":"2026-12-19","farbe":"red","linie":"gestrichelt","staerke":"dick","version":2}""")));
        var zweiteSitzung = await _api.AendereAsync(Slug, id.ToString(), vergabe.Cookie("sa"), TermineApi.Aenderung("Release", "2026-12-20", "blue", "gepunktet", "duenn", 1));
        TermineApi.PruefeFehler(zweiteSitzung, 409, "termin.veraltet");
        var ohneNeues = await _api.AendereAsync(Slug, id.ToString(), vergabe.Cookie("sa"), TermineApi.Aenderung("Release", "2026-12-19", "red", "gestrichelt", "dick", 2));
        Assert.That((ohneNeues.Status, ohneNeues.Inhalt.Contains("\"version\":2")), Is.EqualTo((200, true)), "ohne neue Werte bleibt der Stand");

        var entfernt = await _api.EntferneAsync(Slug, id.ToString(), Mi, abfrage: "version=2");
        Assert.That((entfernt.Status, entfernt.Inhalt), Is.EqualTo((204, "")));
        TermineApi.PruefeFehler(await _api.EntferneAsync(Slug, id.ToString(), Mi, abfrage: "version=2"), 404, "termin.nicht-gefunden");
        Assert.That((await _api.LiesAsync(Slug, Mi)).Inhalt, Is.EqualTo("""{"termine":[]}"""));
    }

    // Befund Muss (code-/ux-reviewer 79, Datenverlust): das Entfernen gilt nur für den Stand, den der Mensch sah. Ein veralteter Stand ist 409 `termin.veraltet`, die Zeile bleibt und
    // nichts wird geweckt; fehlt der Stand oder ist er unlesbar, ist es ein 400 vor jeder Suche; erst der aktuelle Stand entfernt (Gegenprobe).
    public async Task DannEntferntDasEntfernenNurDenGesehenenStandAsync()
    {
        var id = TermineApi.LiesId(await _api.SetzeAsync(Slug, Mi, TermineApi.Rumpf()));
        var geaendert = await _api.AendereAsync(Slug, id.ToString(), vergabe.Cookie("sa"), TermineApi.Aenderung("Release 2", "2026-12-19", "red", "gestrichelt", "dick", 1));
        Assert.That(geaendert.Status, Is.EqualTo(200), geaendert.Inhalt);
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var termine = await Termineinhalt.LiesAsync(vergabe.Verbindung);

        TermineApi.PruefeFehler(await _api.EntferneAsync(Slug, id.ToString(), Mi, abfrage: "version=1"), 409, "termin.veraltet", "alter Stand");
        TermineApi.PruefeFehler(await _api.EntferneAsync(Slug, id.ToString(), Mi, abfrage: "version=2147483647"), 409, "termin.veraltet", "größter Stand");
        TermineApi.PruefeFehler(await _api.EntferneAsync(Slug, id.ToString(), Mi, abfrage: "version=3"), 409, "termin.veraltet", "Stand aus der Zukunft");
        TermineApi.PruefeFehler(await _api.EntferneAsync(Slug, id.ToString(), Mi, abfrage: null), 400, "anfrage.ungueltig", "ohne Stand");
        TermineApi.PruefeFehler(await _api.EntferneAsync(Slug, id.ToString(), Mi, abfrage: "andere=2"), 400, "anfrage.ungueltig", "nur ein fremder Schlüssel");
        TermineApi.PruefeFehler(await _api.EntferneAsync(Slug, id.ToString(), Mi, abfrage: "version%5B%5D=2"), 400, "anfrage.ungueltig", "Feldschreibweise ist nicht der Schlüssel");
        foreach (var abfrage in new[] { "version=", "version=0", "version=-1", "version=%2B2", "version=2.0", "version=02", "version=abc", "version=2%20", "version=99999999999999999999",
                     "version=2147483648", "version=2&version=2", "version=2&version=1", "version=%EF%BC%92" })
        {
            TermineApi.PruefeFehler(await _api.EntferneAsync(Slug, id.ToString(), Mi, abfrage: abfrage), 400, "termin.version-ungueltig", abfrage);
        }

        TermineApi.PruefeFehler(await _api.EntferneAsync(Slug, "999999", Mi, abfrage: "version=2"), 404, "termin.nicht-gefunden", "unbekannter Termin vor dem Stand");
        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile");
        Assert.That(await Termineinhalt.LiesAsync(vergabe.Verbindung), Is.EqualTo(termine), "der geänderte Termin steht unverändert da");
        Assert.That(TermineApi.LiesNamen(await _api.LiesAsync(Slug, Mi)), Is.EqualTo(new[] { "Release 2" }));

        var aktuell = await _api.EntferneAsync(Slug, id.ToString(), Mi, abfrage: "version=2");
        Assert.That((aktuell.Status, aktuell.Inhalt), Is.EqualTo((204, "")), "Gegenprobe: der aktuelle Stand entfernt");
        Assert.That(TermineApi.LiesNamen(await _api.LiesAsync(Slug, Mi)), Is.Empty);
    }

    // Matrix A, C: je Weg dieselben Abweisungen in derselben Reihenfolge, nach jeder keine geschriebene Zeile.
    public async Task DannWerdenAlleDreiWegeNachAusweisPfadRechtUndFormAbgewiesenAsync()
    {
        var id = TermineApi.LiesId(await _api.SetzeAsync(Slug, Mi, TermineApi.Rumpf()));
        var keyTk = await vergabe.KeyVonAsync("tk");
        var keyXa = await vergabe.KeyVonAsync("xa");
        var rumpf = TermineApi.Aenderung("Release", "2026-12-19", "red", "gestrichelt", "dick", 1);
        var wege = new (string Name, Func<string, string?, string?, string?, string, Task<Apiantwort>> Sende)[]
        {
            ("POST", (slug, cookie, auth, herkunft, _) => _api.SetzeAsync(slug, cookie, TermineApi.Rumpf("Neu"), autorisierung: auth, herkunft: herkunft)),
            ("PUT", (slug, cookie, auth, herkunft, kennung) => _api.AendereAsync(slug, kennung, cookie, rumpf, autorisierung: auth, herkunft: herkunft)),
            ("DELETE", (slug, cookie, auth, herkunft, kennung) => _api.EntferneAsync(slug, kennung, cookie, auth, herkunft))
        };
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var termine = await Termineinhalt.LiesAsync(vergabe.Verbindung);

        foreach (var (name, sende) in wege)
        {
            var kennung = id.ToString();
            TermineApi.PruefeFehler(await sende(Slug, null, null, null, kennung), 401, "anmeldung.erforderlich");
            TermineApi.PruefeFehler(await sende(Slug, "kanbanE.sitzung=erfunden", null, null, kennung), 401, "anmeldung.erforderlich");
            // I0046 (ADR-0101): ein Key handelt als sein Benutzer selbst — jede Abweisung ist die der Sitzung desselben Benutzers (Pfad 400 vor Sicht 404 vor Recht 403).
            var mitKey = await sende(Slug, null, keyTk, null, kennung);
            TermineApi.PruefeFehler(mitKey, 403, "recht.fehlt");
            if (name != "POST")
            {
                foreach (var (slug, schlecht) in new[] { (Slug, kennung), ("gibt-es-nicht", kennung), ("gibt-es-nicht", "abc"), ("gibt-es-nicht", "0"), ("gibt-es-nicht", "1234567890") })
                {
                    var keyAntwort = await sende(slug, null, keyTk, null, schlecht);
                    var sitzungAntwort = await sende(slug, vergabe.Cookie("tk"), null, null, schlecht);
                    Assert.That((keyAntwort.Status, keyAntwort.Inhalt), Is.EqualTo((sitzungAntwort.Status, sitzungAntwort.Inhalt)), $"{name}: Key wie Sitzung bei „{slug}“ und „{schlecht}“");
                }
            }

            var keyUnsichtbar = await sende(Slug, null, keyXa, null, kennung);
            var keyUnbekannt = await sende("gibt-es-nicht", null, keyTk, null, kennung);
            Assert.That((keyUnsichtbar.Status, keyUnsichtbar.Inhalt), Is.EqualTo((keyUnbekannt.Status, keyUnbekannt.Inhalt)), $"{name}: ein Key ohne Sicht erfährt nichts über die Existenz");
            var keyUndCookie = await sende(Slug, Mi, keyTk, null, kennung);
            Assert.That((keyUndCookie.Status, keyUndCookie.Inhalt), Is.EqualTo((mitKey.Status, mitKey.Inhalt)), $"{name}: Key und Cookie — es gilt der Key");

            if (name != "POST")
            {
                foreach (var schlecht in new[] { "abc", "-1", "+1", "0", "00000001", "1.0", "1e3", "0x1", "１２", "٣", "²", "1234567890", "2147483648", new string('1', 1000) })
                {
                    TermineApi.PruefeFehler(await sende("gibt-es-nicht", Mi, null, null, Uri.EscapeDataString(schlecht)), 400, "termin.id-ungueltig", $"{name} Id „{schlecht.Take(12).ToArray().AsSpan().ToString()}“ (Länge {schlecht.Length})");
                    TermineApi.PruefeFehler(await sende(Slug, vergabe.Cookie("jb"), null, null, Uri.EscapeDataString(schlecht)), 400, "termin.id-ungueltig", $"{name} jb Id „{schlecht.Take(12).ToArray().AsSpan().ToString()}“");
                }
            }

            var unbekannt = await sende("gibt-es-nicht", Mi, null, null, kennung);
            TermineApi.PruefeFehler(unbekannt, 404, "board.nicht-gefunden");
            foreach (var wer in new[] { "ab", "xa" })
            {
                var verborgen = await sende(Slug, vergabe.Cookie(wer), null, null, kennung);
                Assert.That((verborgen.Status, verborgen.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), $"{name}: {wer} sieht das Board nicht");
            }

            foreach (var wer in new[] { "tk", "jb" })
            {
                TermineApi.PruefeFehler(await sende(Slug, vergabe.Cookie(wer), null, null, kennung), 403, "recht.fehlt");
                TermineApi.PruefeFehler(await sende(Slug, vergabe.Cookie(wer), null, null, "999999"), 403, "recht.fehlt");
            }

            TermineApi.PruefeFehler(await sende(Slug, Mi, null, "https://boese.example", kennung), 403, "herkunft.unzulaessig");
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile");
        Assert.That(await Termineinhalt.LiesAsync(vergabe.Verbindung), Is.EqualTo(termine));
        foreach (var typ in new[] { "text/plain", "application/x-www-form-urlencoded" })
        {
            TermineApi.PruefeFehler(await _api.SetzeAsync(Slug, Mi, "{}", typ), 415, "anfrage.kein-json");
            TermineApi.PruefeFehler(await _api.AendereAsync(Slug, id.ToString(), Mi, "{}", typ), 415, "anfrage.kein-json");
        }
    }

    // Matrix C, D: Größe, Form, Typen, Felder, Folge der Werte, Stand — nach jeder Abweisung keine Zeile.
    public async Task DannWerdenKoerperFormUndWerteInDerFestenFolgeAbgewiesenAsync()
    {
        var id = TermineApi.LiesId(await _api.SetzeAsync(Slug, Mi, TermineApi.Rumpf()));
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var termine = await Termineinhalt.LiesAsync(vergabe.Verbindung);
        var grenze = TermineApi.Rumpf("Grenze");
        var ausgefuellt = TermineApi.Rumpf(new string('a', 100)).PadRight(2048);
        Assert.That(ausgefuellt.Length, Is.EqualTo(2048));

        foreach (var gestueckelt in new[] { false, true })
        {
            TermineApi.PruefeFehler(await _api.SetzeAsync(Slug, Mi, TermineApi.Rumpf("Zu gross").PadRight(2049), gestueckelt: gestueckelt), 400, "anfrage.ungueltig");
        }

        foreach (var form in new[] { "", "x", "{", """{"name":"a",}""", "// c", "\"x\"", "null", "[]", "[{}]", "{}", """{"name":"Doppelt","name":"Zwei","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick"}""",
                     """{"Name":"A","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick"}""", """{"name":"A","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick","farbeHex":"#fff"}""",
                     """{"name":"A","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick","version":5}""", """{"name":"A","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick","id":1,"boardId":2}""",
                     """{"name":"A","datum":"2026-12-15","farbe":"red","staerke":"dick"}""", """{"name":1,"datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick"}""",
                     """{"name":null,"datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick"}""", """{"name":"A","datum":20261215,"farbe":"red","linie":"gestrichelt","staerke":"dick"}""",
                     """{"name":"A","datum":"2026-12-15","farbe":["red"],"linie":"gestrichelt","staerke":"dick"}""", """{"name":"A","datum":"2026-12-15","farbe":"red","linie":true,"staerke":"dick"}""" })
        {
            var antwort = await _api.SetzeAsync(Slug, Mi, form);
            TermineApi.PruefeFehler(antwort, 400, "anfrage.ungueltig");
        }

        foreach (var typFalsch in new[] { "\"1\"", "1.0", "1.5", "1e0", "null", "true" })
        {
            var rumpf = $$"""{"name":"Release","datum":"2026-12-19","farbe":"red","linie":"gestrichelt","staerke":"dick","version":{{typFalsch}}}""";
            TermineApi.PruefeFehler(await _api.AendereAsync(Slug, id.ToString(), Mi, rumpf), 400, "anfrage.ungueltig");
        }

        TermineApi.PruefeFehler(await _api.AendereAsync(Slug, id.ToString(), Mi, """{"name":"Release","datum":"2026-12-19","farbe":"red","linie":"gestrichelt","staerke":"dick"}"""), 400, "anfrage.ungueltig");
        foreach (var version in new[] { "0", "-1", "2147483648", "99999999999999999999" })
        {
            var rumpf = $$"""{"name":"Release","datum":"2026-12-19","farbe":"red","linie":"gestrichelt","staerke":"dick","version":{{version}}}""";
            TermineApi.PruefeFehler(await _api.AendereAsync(Slug, id.ToString(), Mi, rumpf), 400, "termin.version-ungueltig");
        }

        TermineApi.PruefeFehler(await _api.AendereAsync(Slug, id.ToString(), Mi, TermineApi.Aenderung("Release", "2026-12-19", "red", "gestrichelt", "dick", 2)), 409, "termin.veraltet");

        // D1: die Folge der 400 — alles ungültig zugleich, danach je ein Feld gültig gemacht.
        var folge = new (string Name, string Datum, string Farbe, string Linie, string Staerke, string Fehler)[]
        {
            ("", "15.12.2026", "#ff0000", "wellig", "fett", "termin.name-leer"),
            ("Release", "15.12.2026", "#ff0000", "wellig", "fett", "termin.datum-ungueltig"),
            ("Release", "2026-12-15", "#ff0000", "wellig", "fett", "termin.farbe-ungueltig"),
            ("Release", "2026-12-15", "red", "wellig", "fett", "termin.linie-ungueltig"),
            ("Release", "2026-12-15", "red", "gestrichelt", "fett", "termin.staerke-ungueltig"),
            ("a\nb", "2026-12-15", "red", "gestrichelt", "dick", "termin.name-ungueltig"),
            (new string('a', 101), "2026-12-15", "red", "gestrichelt", "dick", "termin.name-zu-lang"),
            ("Release", "2101-01-01", "red", "gestrichelt", "dick", "termin.datum-ungueltig"),
            ("Release", "2026-02-29", "red", "gestrichelt", "dick", "termin.datum-ungueltig"),
            ("Release", "2026-12-15T10:00", "red", "gestrichelt", "dick", "termin.datum-ungueltig"),
            ("Release", "２０２６-１２-１５", "red", "gestrichelt", "dick", "termin.datum-ungueltig"),
            ("Release", "2026-12-15", "RED", "gestrichelt", "dick", "termin.farbe-ungueltig"),
            ("Release", "2026-12-15", "grey ", "gestrichelt", "dick", "termin.farbe-ungueltig")
        };
        foreach (var (name, datum, farbe, linie, staerke, fehler) in folge)
        {
            TermineApi.PruefeFehler(await _api.SetzeAsync(Slug, Mi, TermineApi.Rumpf(name, datum, farbe, linie, staerke)), 400, fehler);
            TermineApi.PruefeFehler(await _api.AendereAsync(Slug, id.ToString(), Mi, TermineApi.Aenderung(name, datum, farbe, linie, staerke, 1)), 400, fehler);
        }

        // D13: unbekannter Stand ist 404 erst nach den Werten, Termin eines anderen Boards wie eine erfundene Id.
        TermineApi.PruefeFehler(await _api.AendereAsync(Slug, "999999", Mi, TermineApi.Aenderung("Release", "15.12.2026", "red", "gestrichelt", "dick", 1)), 400, "termin.datum-ungueltig");
        TermineApi.PruefeFehler(await _api.AendereAsync(Slug, "999999", Mi, TermineApi.Aenderung("Release", "2026-12-15", "red", "gestrichelt", "dick", 1)), 404, "termin.nicht-gefunden");
        TermineApi.PruefeFehler(await _api.EntferneAsync(Slug, "999999", Mi), 404, "termin.nicht-gefunden");

        // C6: DELETE mit Körper.
        foreach (var koerper in new[] { "x", "{}", "null" })
        {
            TermineApi.PruefeFehler(await _api.EntferneAsync(Slug, id.ToString(), Mi, rumpf: koerper), 400, "anfrage.ungueltig");
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile");
        Assert.That(await Termineinhalt.LiesAsync(vergabe.Verbindung), Is.EqualTo(termine));

        // Genau an der Grenze und der Name als Fremdtext: gespeichert und byte-gleich zurückgelesen.
        var gesetzt = await _api.SetzeAsync(Slug, Mi, ausgefuellt);
        Assert.That(gesetzt.Status, Is.EqualTo(201), gesetzt.Inhalt);
        foreach (var name in new[] { "<b>x</b>", "\"><img src=x onerror=window.__x=1>", "'; DROP TABLE dbo.BoardTermin;--", "\U0001F642 Ä" })
        {
            Assert.That((await _api.SetzeAsync(Slug, Mi, TermineApi.Rumpf(name))).Status, Is.EqualTo(201), name);
        }

        var gelesen = TermineApi.LiesNamen(await _api.LiesAsync(Slug, Mi));
        Assert.That(gelesen, Does.Contain("<b>x</b>").And.Contain("\U0001F642 Ä").And.Contain("'; DROP TABLE dbo.BoardTermin;--"));
    }

    // Matrix A5/A6/A10/A16/E3: Sicht und Archiv, Methoden, Sammelwege — dieselbe Antwort wie bei einem unbekannten Board.
    public async Task DannSehenNurBerechtigteDieTermineUndFalscheWegeWirkenNichtAsync()
    {
        await _api.SetzeAsync(Slug, Mi, TermineApi.Rumpf());
        await vergabe.LegeBoardAnAsync("mi", "Geheim");
        await _api.SetzeAsync("geheim", Mi, TermineApi.Rumpf("Geheimtermin"));
        var unbekannt = await _api.LiesAsync("gibt-es-nicht", Mi);
        TermineApi.PruefeFehler(unbekannt, 404, "board.nicht-gefunden");
        foreach (var wer in new[] { "tk", "jb", "ab" })
        {
            var antwort = await _api.LiesAsync("geheim", vergabe.Cookie(wer));
            Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), $"{wer} sieht „Geheim“ nicht");
        }

        var abKey = await vergabe.KeyVonAsync("ab");
        var mitKeyOhneRecht = await _api.LiesAsync("geheim", null, abKey);
        Assert.That((mitKeyOhneRecht.Status, mitKeyOhneRecht.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)));
        TermineApi.PruefeFehler(await _api.LiesAsync(Slug, null), 401, "anmeldung.erforderlich");
        Assert.That((await _api.LiesAsync("geheim", vergabe.Cookie("sa"))).Status, Is.EqualTo(200), "der Superadmin sieht jedes Board");

        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        foreach (var (methode, pfad) in new[] { (HttpMethod.Delete, TermineApi.Sammlung(Slug)), (HttpMethod.Put, TermineApi.Sammlung(Slug)), (HttpMethod.Patch, TermineApi.Sammlung(Slug)),
                     (HttpMethod.Get, TermineApi.Einzeln(Slug, "1")), (HttpMethod.Delete, TermineApi.Sammlung(Slug) + "?alle=1") })
        {
            var antwort = await _api.SendeAsync(methode, pfad, Mi, methode == HttpMethod.Delete ? """{"alle":true}""" : null);
            Assert.That(antwort.Status, Is.AnyOf(400, 404, 405), $"{methode} {pfad}");
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "kein Sammelweg wirkt");

        // Archiviert: auch Lesen und Schreiben wie ein unbekanntes Board.
        var archiv = new BoardarchivApi(vergabe.Instanz, Mi);
        await archiv.ArchiviereAsync(Slug, "Entwicklung");
        var archiviert = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        foreach (var wer in new[] { "mi", "sa" })
        {
            var cookie = vergabe.Cookie(wer);
            foreach (var antwort in new[] { await _api.LiesAsync(Slug, cookie), await _api.SetzeAsync(Slug, cookie, TermineApi.Rumpf("Neu")), await _api.AendereAsync(Slug, "1", cookie, TermineApi.Aenderung("Release", "2026-12-19", "red", "gestrichelt", "dick", 1)),
                         await _api.EntferneAsync(Slug, "1", cookie) })
            {
                TermineApi.PruefeFehler(antwort, 404, "board.nicht-gefunden");
            }
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(archiviert));
    }

    // Matrix B1: Punktsegmente roh, nie wirkt ein anderer Weg (das Board bleibt, alle Termine bleiben).
    public async Task DannWirktKeinPunktsegmentAufEinenAnderenWegAsync()
    {
        var id = TermineApi.LiesId(await _api.SetzeAsync(Slug, Mi, TermineApi.Rumpf()));
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var kopfzeilen = new[] { $"Cookie: {Mi}", "Origin: " + vergabe.Instanz.Adresse };
        foreach (var ziel in new[] { "..", ".", "%2e%2e", "%2E%2E", ".%2e", "%252e%252e", $"{id}/..", $"{id}/../..", "..%2f..%2f", "%2e%2e/%2e%2e", $"{id}%2f..%2f.." })
        {
            var antwort = await vergabe.Instanz.SendeRohMitMethodeAsync("DELETE", $"/api/boards/{Slug}/termine/{ziel}", kopfzeilen);
            Assert.That(antwort.Status, Is.Not.EqualTo(204).And.Not.EqualTo(500).And.Not.EqualTo(200), $"DELETE …/termine/{ziel}");
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "das Board bleibt, kein Termin ändert sich");
        Assert.That((await _api.LiesAsync(Slug, Mi)).Status, Is.EqualTo(200));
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

    public Task<Apiantwort> SetzeAsync(string name, string datum, string farbe = "red", string linie = "gestrichelt", string staerke = "dick") =>
        _api.SetzeAsync(Slug, Mi, TermineApi.Rumpf(name, datum, farbe, linie, staerke));

    public Task<Apiantwort> LiesAsync() => _api.LiesAsync(Slug, Mi);

    public Task<Apiantwort> AendereAsync(int id, string name, string datum, string farbe, string linie, string staerke, int version) =>
        _api.AendereAsync(Slug, id.ToString(), Mi, TermineApi.Aenderung(name, datum, farbe, linie, staerke, version));

    public Task<Apiantwort> EntferneAsync(int id, int version = 1) => _api.EntferneAsync(Slug, id.ToString(), Mi, abfrage: $"version={version}");

    public Task<Apiantwort> EntferneMitSitzungAsync(int id, string kuerzel) => _api.EntferneAsync(Slug, id.ToString(), vergabe.Cookie(kuerzel));

    public ValueTask DisposeAsync() => vergabe.DisposeAsync();

    private static class Termineinhalt
    {
        public static async Task<string> LiesAsync(string verbindung)
        {
            await using var conn = new Microsoft.Data.SqlClient.SqlConnection(verbindung);
            await conn.OpenAsync();
            await using var befehl = conn.CreateCommand();
            befehl.CommandText = """
                SELECT ISNULL(STRING_AGG(CONCAT(Id, '|', BoardId, '|', Name, '|', CONVERT(VARCHAR(10), Datum, 23), '|', Farbe, '|', Linie, '|', Staerke, '|', Version, '|', GeaendertAm, '|', GeaendertVonBenutzerId), ';')
                       WITHIN GROUP (ORDER BY Id), N'keine')
                  FROM dbo.BoardTermin;
                """;
            return (string)(await befehl.ExecuteScalarAsync())!;
        }
    }
}
