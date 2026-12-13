using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Transkripterfassung;

// Testsprache „Transkripte erfassen“ je Board (R00135, ADR-0087, Angriffsmatrix I0082): „Entwicklung“ ohne eigenen Wert mit mi (Administratorin), ra (zweiter Administrator), tk (bearbeitet),
// jb (eingeladen), ab ohne Recht und sa (Superadmin); „Geheim“ sieht nur mi (mit eigenem Wert aus), „Altprojekt“ ist archiviert, „Weg“ gelöscht. Die Vorgabe der Instanz steht auf an.
// Alles über die Wege der Anwendung; Bestände nur zum Nachzählen. Die Wettläufe stehen in den Integrationstests, die Oberfläche in den Browsertests.
internal sealed class BoardTranskripte(Rechtevergabe vergabe) : IAsyncDisposable
{
    public const string Slug = Rechtevergabe.Board;
    public const string Geheim = "geheim";
    public const string Altprojekt = "altprojekt";
    public const string Weg = "weg";
    private const string Aus = """{"erfassen":false}""";
    private const string An = """{"erfassen":true}""";
    private readonly BoardTranskripteApi _api = new(vergabe.Instanz);

    public static async Task<BoardTranskripte> GegebenEntwicklungAsync()
    {
        var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        try
        {
            await vergabe.GegebenHatAsync("tk", "bearbeiten");
            await vergabe.GegebenHatAsync("jb", "eingeladen");
            await vergabe.GegebenBenutzerAsync("ra", "Rafael Adler");
            await vergabe.GegebenHatAsync("ra", "administrator");
            var welt = new BoardTranskripte(vergabe);
            await vergabe.LegeBoardAnAsync("mi", "Geheim");
            await vergabe.LegeBoardAnAsync("mi", "Altprojekt");
            await vergabe.LegeBoardAnAsync("mi", "Weg");
            Assert.That((await welt._api.WaehleAsync(Geheim, vergabe.Cookie("mi"), false)).Status, Is.EqualTo(200), "Geheim trägt einen eigenen Wert aus");
            await new BoardarchivApi(vergabe.Instanz, vergabe.Cookie("mi")).ArchiviereAsync(Altprojekt, "Altprojekt");
            var geloescht = await vergabe.SendeAsync(new Apianfrage(HttpMethod.Delete, $"/api/boards/{Weg}", Cookie: vergabe.Cookie("mi")));
            Assert.That(geloescht.Status, Is.EqualTo(200), geloescht.Inhalt);
            return welt;
        }
        catch
        {
            await vergabe.DisposeAsync();
            throw;
        }
    }

    public Rechtevergabe Vergabe => vergabe;

    public BoardTranskripteApi Api => _api;

    public string Mi => vergabe.Cookie("mi");

    public string Sa => vergabe.Cookie("sa");

    public async Task<string> LiesAsync(string wer, string slug = Slug) => BoardTranskripteApi.LiesStand(await _api.LiesAsync(slug, vergabe.Cookie(wer)));

    public async Task<string> WaehleAsync(string wer, bool erfassen, string slug = Slug) => BoardTranskripteApi.LiesStand(await _api.WaehleAsync(slug, vergabe.Cookie(wer), erfassen));

    public async Task<string> SetzeZurueckAsync(string wer, string slug = Slug) => BoardTranskripteApi.LiesStand(await _api.SetzeZurueckAsync(slug, vergabe.Cookie(wer)));

    public async Task StelleVorgabeAsync(bool erfassen)
    {
        var antwort = await new TranskriptvorgabeApi(vergabe.Instanz).SetzeAsync(Sa, erfassen);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    public Task<string> ZustandAsync() => Rechtebestand.ZustandAsync(vergabe.Verbindung);

    // „Zeilen gleich“ (Angriffsmatrix I0082): die Zeilenzahl aller Tabellen, die Zeile des Boards mit Setzer und Zeit, die Vorgabe und die Zahl der Ereignisse dieser Art.
    public async Task<string> ZeilenAsync() =>
        string.Join('/', await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung),
            await Skalar("SELECT ISNULL(CONVERT(VARCHAR(20), CHECKSUM_AGG(CHECKSUM(BoardId, Erfassen, GesetztAm, GesetztVonBenutzerId))), '0') FROM dbo.BoardTranskriptwert"),
            await Skalar("SELECT ISNULL(CONVERT(VARCHAR(20), CHECKSUM_AGG(CHECKSUM(Id, Erfassen, GesetztAm, GesetztVonBenutzerId))), '0') FROM dbo.Transkriptvorgabe"));

    public Task<string> VerlaufAsync() =>
        Skalar("SELECT ISNULL(STRING_AGG(CONCAT(AlterWert, '>', NeuerWert), ';') WITHIN GROUP (ORDER BY Nr), '') FROM dbo.BoardEreignis WHERE Art = 'board.transkripte-gesetzt' AND BoardId = (SELECT Id FROM dbo.Board WHERE Slug = 'entwicklung')");

    // Kontrollpaar K1–K4 und die Szenarien von US-1: lesen, setzen, zurück, die Vorgabe wechselt danach — jeder liest denselben Stand, die Antwort ist der Stand dieser Handlung.
    public async Task DannGeltenLesenWaehlenZuruecksetzenUndDerWechselDerVorgabeAsync()
    {
        foreach (var wer in new[] { "jb", "tk", "mi", "ra", "sa" })
        {
            Assert.That(await LiesAsync(wer), Is.EqualTo("an/vorgabe/an"), $"{wer} liest die Vorgabe");
        }

        var key = await vergabe.KeyVonAsync("mi");
        Assert.That(BoardTranskripteApi.LiesStand(await _api.LiesAsync(Slug, null, key)), Is.EqualTo("an/vorgabe/an"), "auch ein Key liest");
        Assert.That(await Skalar("SELECT COUNT(*) FROM dbo.BoardTranskriptwert WHERE BoardId = (SELECT Id FROM dbo.Board WHERE Slug = 'entwicklung')"), Is.EqualTo("0"), "Lesen legt keine Zeile an");

        Assert.That(await WaehleAsync("mi", false), Is.EqualTo("aus/board/an"), "die Antwort ist der Stand dieser Handlung");
        foreach (var wer in new[] { "mi", "tk", "jb", "ra", "sa" })
        {
            Assert.That(await LiesAsync(wer), Is.EqualTo("aus/board/an"), wer);
        }

        Assert.That(BoardTranskripteApi.LiesStand(await _api.LiesAsync(Slug, null, key)), Is.EqualTo("aus/board/an"), "der API-Key liest denselben Stand");
        Assert.That(await WaehleAsync("ra", true), Is.EqualTo("an/board/an"), "ein Wert gleich der Vorgabe ist ein eigener Wert");
        Assert.That(await LiesAsync("jb"), Is.EqualTo("an/board/an"));

        Assert.That(await SetzeZurueckAsync("mi"), Is.EqualTo("an/vorgabe/an"));
        Assert.That(await LiesAsync("jb"), Is.EqualTo("an/vorgabe/an"));
        await StelleVorgabeAsync(false);
        Assert.That(await LiesAsync("jb"), Is.EqualTo("aus/vorgabe/aus"), "ohne dass am Board noch einmal etwas gesetzt wurde");
        await StelleVorgabeAsync(true);

        await WaehleAsync("mi", true);
        await StelleVorgabeAsync(false);
        Assert.That(await LiesAsync("jb"), Is.EqualTo("an/board/aus"), "der eigene Wert bleibt beim Wechsel der Vorgabe");
        Assert.That(await SetzeZurueckAsync("sa"), Is.EqualTo("aus/vorgabe/aus"), "der Superadmin ohne Boardrecht setzt zurück");
        Assert.That(await WaehleAsync("sa", true), Is.EqualTo("an/board/aus"), "und wählt");
        Assert.That(await LiesAsync("jb"), Is.EqualTo("an/board/aus"));
        Assert.That(await Skalar("SELECT CONCAT(Erfassen, '|', (SELECT Kuerzel FROM dbo.Person p JOIN dbo.Benutzer b ON b.PersonId = p.Id WHERE b.Id = GesetztVonBenutzerId)) FROM dbo.BoardTranskriptwert"
            + " WHERE BoardId = (SELECT Id FROM dbo.Board WHERE Slug = 'entwicklung')"), Is.EqualTo("1|sa"), "Setzer ist der Handelnde");
        Assert.That(await Skalar("SELECT COUNT(*) FROM dbo.Board WHERE Slug = 'entwicklung' AND GeloeschtAm IS NULL"), Is.EqualTo("1"));
    }

    // US-1 „Zweimal dasselbe“: 200 mit dem Stand, nichts geschrieben — auch Setzer und Zeit bleiben, auch bei einem anderen Handelnden; „zurück“ ohne eigenen Wert legt nichts an.
    public async Task DannSchreibtDieselbeWahlNichtNochEinmalAsync()
    {
        await WaehleAsync("mi", false);
        var vorher = await ZeilenAsync();
        Assert.That(await WaehleAsync("mi", false), Is.EqualTo("aus/board/an"));
        Assert.That(await WaehleAsync("ra", false), Is.EqualTo("aus/board/an"), "auch ein anderer Handelnder ändert Setzer und Zeit nicht");
        Assert.That(await ZeilenAsync(), Is.EqualTo(vorher), "kein Ereignis, keine Zeile, Zeit und Setzer bleiben");
        await SetzeZurueckAsync("mi");
        vorher = await ZeilenAsync();
        Assert.That(await SetzeZurueckAsync("ra"), Is.EqualTo("an/vorgabe/an"));
        Assert.That(await SetzeZurueckAsync("mi", Slug), Is.EqualTo("an/vorgabe/an"));
        Assert.That(await ZeilenAsync(), Is.EqualTo(vorher), "zurück ohne eigenen Wert schreibt nichts");
        Assert.That(await VerlaufAsync(), Is.EqualTo("\"vorgabe\">\"aus\";\"aus\">\"vorgabe\""));
    }

    // Matrix A (Folge 401 → 403 Key → 404 → 403 Recht → 415 → 413 → 400): je Abweisung dieselbe Antwort für beide Verben, nach jeder nichts geschrieben.
    public async Task DannWeistJederWegInDerReihenfolgeDerPruefungAbUndSchreibtNichtsAsync()
    {
        await WaehleAsync("mi", false);
        var keyMi = await vergabe.KeyVonAsync("mi");
        var keySa = await vergabe.KeyVonAsync("sa");
        var vorher = await ZeilenAsync();
        var gross = new string('x', 3072);

        foreach (var slug in new[] { Slug, Geheim, Altprojekt, Weg, "gibt-es-nicht" })
        {
            BoardTranskripteApi.PruefeFehler(await _api.WaehleAsync(slug, null, An), 401, "anmeldung.erforderlich");
            BoardTranskripteApi.PruefeFehler(await _api.SetzeZurueckAsync(slug, null), 401, "anmeldung.erforderlich");
            BoardTranskripteApi.PruefeFehler(await _api.WaehleAsync(slug, null, gross), 401, "anmeldung.erforderlich");
        }

        var keyReferenz = await _api.WaehleAsync("gibt-es-nicht", null, An, autorisierung: keyMi);
        BoardTranskripteApi.PruefeFehler(keyReferenz, 403, "anmeldung.sitzung-erforderlich");
        foreach (var key in new[] { keyMi, keySa })
        {
            foreach (var slug in new[] { Slug, Geheim, Altprojekt, Weg, "gibt-es-nicht" })
            {
                foreach (var rumpf in new[] { An, gross, "{" })
                {
                    var antwort = await _api.WaehleAsync(slug, null, rumpf, autorisierung: key);
                    Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((keyReferenz.Status, keyReferenz.Inhalt)), $"PUT {slug}: ein Key erfährt nichts über Board und Körper");
                }

                var loeschen = await _api.SetzeZurueckAsync(slug, null, autorisierung: key);
                Assert.That((loeschen.Status, loeschen.Inhalt), Is.EqualTo((keyReferenz.Status, keyReferenz.Inhalt)), $"DELETE {slug}");
            }
        }

        var keyUndCookie = await _api.WaehleAsync(Slug, Mi, An, autorisierung: keyMi);
        Assert.That((keyUndCookie.Status, keyUndCookie.Inhalt), Is.EqualTo((keyReferenz.Status, keyReferenz.Inhalt)), "Key und Cookie");
        Assert.That(await _api.SetzeZurueckAsync(Slug, Mi, autorisierung: keyMi), Has.Property("Status").EqualTo(403));

        var unbekannt = await _api.WaehleAsync("gibt-es-nicht", Mi, An);
        BoardTranskripteApi.PruefeFehler(unbekannt, 404, "board.nicht-gefunden");
        var unbekanntLoeschen = await _api.SetzeZurueckAsync("gibt-es-nicht", Mi);
        BoardTranskripteApi.PruefeFehler(unbekanntLoeschen, 404, "board.nicht-gefunden");
        foreach (var rumpf in new[] { An, "{", "{}", gross })
        {
            foreach (var (wer, slug) in new[] { ("ab", Slug), ("ab", Geheim), ("tk", Geheim), ("jb", Geheim), ("ra", Geheim), ("mi", Altprojekt), ("sa", Altprojekt), ("mi", Weg), ("sa", Weg) })
            {
                var cookie = vergabe.Cookie(wer);
                var put = await _api.WaehleAsync(slug, cookie, rumpf);
                Assert.That((put.Status, put.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), $"PUT {slug} als {wer}: wie ein unbekanntes Board");
            }
        }

        foreach (var (wer, slug) in new[] { ("ab", Slug), ("tk", Geheim), ("ra", Geheim), ("mi", Altprojekt), ("sa", Altprojekt), ("mi", Weg), ("sa", Weg) })
        {
            var delete = await _api.SetzeZurueckAsync(slug, vergabe.Cookie(wer));
            Assert.That((delete.Status, delete.Inhalt), Is.EqualTo((unbekanntLoeschen.Status, unbekanntLoeschen.Inhalt)), $"DELETE {slug} als {wer}");
            var lesen = await _api.LiesAsync(slug, vergabe.Cookie(wer));
            Assert.That(lesen.Status, Is.EqualTo(404), $"GET {slug} als {wer}");
        }

        var erstes = await _api.WaehleAsync(Slug, vergabe.Cookie("tk"), An);
        BoardTranskripteApi.PruefeFehler(erstes, 403, "recht.fehlt");
        foreach (var wer in new[] { "tk", "jb" })
        {
            foreach (var rumpf in new[] { An, "{", "{}", gross })
            {
                var put = await _api.WaehleAsync(Slug, vergabe.Cookie(wer), rumpf);
                Assert.That((put.Status, put.Inhalt), Is.EqualTo((erstes.Status, erstes.Inhalt)), $"{wer}: das Recht kommt vor dem Körper");
            }

            foreach (var typ in new[] { "text/plain", "multipart/form-data" })
            {
                var put = await _api.WaehleAsync(Slug, vergabe.Cookie(wer), gross, typ);
                Assert.That((put.Status, put.Inhalt), Is.EqualTo((erstes.Status, erstes.Inhalt)), $"{wer}: das Recht kommt vor dem Typ");
            }

            var loeschen = await _api.SetzeZurueckAsync(Slug, vergabe.Cookie(wer));
            BoardTranskripteApi.PruefeFehler(loeschen, 403, "recht.fehlt");
            var mitKoerper = await _api.SetzeZurueckAsync(Slug, vergabe.Cookie(wer), gross);
            Assert.That((mitKoerper.Status, mitKoerper.Inhalt), Is.EqualTo((loeschen.Status, loeschen.Inhalt)), $"{wer}: DELETE mit Körper setzt nicht zurück");
        }

        BoardTranskripteApi.PruefeFehler(await _api.WaehleAsync(Slug, Mi, An, herkunft: "https://boese.example"), 403, "herkunft.unzulaessig");
        BoardTranskripteApi.PruefeFehler(await _api.SetzeZurueckAsync(Slug, Mi, herkunft: "https://boese.example"), 403, "herkunft.unzulaessig");
        BoardTranskripteApi.PruefeFehler(await _api.WaehleAsync(Slug, Mi, An, herkunft: "null"), 403, "herkunft.unzulaessig");
        foreach (var typ in new[] { "text/plain", "application/x-www-form-urlencoded", "multipart/form-data", "application/merge-patch+json", "application/json-patch+json", "application/vnd.api+json" })
        {
            BoardTranskripteApi.PruefeFehler(await _api.WaehleAsync(Slug, Mi, An, typ), 415, "anfrage.kein-json");
            BoardTranskripteApi.PruefeFehler(await _api.WaehleAsync(Slug, Mi, gross, typ), 415, "anfrage.kein-json");
        }

        BoardTranskripteApi.PruefeFehler(await _api.WaehleAsync(Slug, Mi, An.PadRight(1025)), 413, "anfrage.zu-gross");
        BoardTranskripteApi.PruefeFehler(await _api.WaehleAsync(Slug, Mi, An.PadRight(1025), gestueckelt: true), 413, "anfrage.zu-gross");
        BoardTranskripteApi.PruefeFehler(await _api.WaehleAsync(Slug, Mi, new string(' ', 20000) + An), 413, "anfrage.zu-gross");
        BoardTranskripteApi.PruefeFehler(await _api.WaehleAsync(Slug, Mi, "{" + gross, "application/json"), 413, "anfrage.zu-gross");
        BoardTranskripteApi.PruefeFehler(await _api.WaehleAsync(Slug, Mi, "{", "text/plain"), 415, "anfrage.kein-json");
        BoardTranskripteApi.PruefeFehler(await _api.WaehleAsync(Slug, Mi, "{"), 400, "anfrage.ungueltig");

        Assert.That(await ZeilenAsync(), Is.EqualTo(vorher), "keine Abweisung schreibt: Zeilen, Zeile des Boards, Vorgabe und Verlauf bleiben gleich");
        Assert.That(await LiesAsync("jb"), Is.EqualTo("aus/board/an"), "der Stand ist wie vorher");

        Assert.That(await _api.WaehleAsync(Slug, Mi, An.PadRight(1024)) is { Status: 200 }, "genau 1024 Byte gelten");
        Assert.That(await LiesAsync("jb"), Is.EqualTo("an/board/an"));
        Assert.That(BoardTranskripteApi.LiesStand(await _api.WaehleAsync(Slug, Mi, Aus, "application/json; charset=utf-8")), Is.EqualTo("aus/board/an"));
    }

    // Matrix B: nur ein JSON-Boolean im einzigen Feld wählt; jede andere Form ist 400, nie ein Zurücksetzen, nie 500, ohne Echo, die Zeile bleibt.
    public async Task DannWaehltNurEinBooleanUndKeineFormSetztZurueckAsync()
    {
        await WaehleAsync("mi", false);
        var vorher = await ZeilenAsync();
        var formen = new[]
        {
            "", "{}", """{"erfassen":null}""", "null", "[]", "\"x\"", "5", "x", "{", """{"erfassen":true,}""", "// c",
            """{"erfassen":"true"}""", """{"erfassen":"false"}""", """{"erfassen":"vorgabe"}""", """{"erfassen":"an"}""", """{"erfassen":"aus"}""", """{"erfassen":1}""", """{"erfassen":0}""",
            """{"erfassen":-0}""", """{"erfassen":1.0}""", """{"erfassen":0.0}""", """{"erfassen":1e0}""", """{"erfassen":[true]}""", """{"wert":true}""", """{"erfassen":{"erfassen":true}}""",
            """{"erfassen":""}""", """{"erfassen":"null"}""", """{"erfassen":"TRUE"}""", """{"erfassen":True}""", """{"erfassen":NaN}""",
            """{"quelle":"board"}""", """{"erfassen":true,"vorgabe":false}""", """{"erfassen":true,"quelle":"vorgabe"}""", """{"erfassen":true,"foo":1}""", """{"Erfassen":true}""", """{"ERFASSEN":true}""",
            """{"erfassen ":true}""", """{"erfassen":true,"boardId":7}""", """{"__proto__":true}""",
            """{"erfassen":true,"erfassen":false}""", """{"erfassen":false,"erfassen":true}""", """{"erfassen":true,"erfassen":true}""", """{"erfassen":false,"erfassen":false}""",
            """{"erfassen":true,"erfassen":false}""", """{"erfassen":null,"erfassen":true}""", "\"erfassen\"", "true", "false",
            new string('[', 500) + new string(']', 500), """{"erfassen":true,"x":{"x":{"x":{"x":{"x":{"x":1}}}}}}""", "{" + string.Join(",", Enumerable.Range(0, 100).Select(zahl => $"\"{zahl}\":1")) + "}"
        };
        foreach (var rumpf in formen)
        {
            var antwort = await _api.WaehleAsync(Slug, Mi, rumpf);
            BoardTranskripteApi.PruefeFehler(antwort, 400, "anfrage.ungueltig");
            Assert.That(antwort.Inhalt, Does.Not.Contain("vorgabe").And.Not.Contain("TRUE"), $"ohne Echo: {rumpf}");
        }

        foreach (var kodierung in new[] { new byte[] { 0xEF, 0xBB, 0xBF }.Concat("""{"erfassen":true}"""u8.ToArray()).ToArray(), System.Text.Encoding.Unicode.GetBytes(An),
                     new byte[] { 0x7B, 0xC3, 0x28, 0x7D }, "{\"erfassen\u0000\":true}"u8.ToArray() })
        {
            var antwort = await vergabe.SendeAsync(new Apianfrage(HttpMethod.Put, BoardTranskripteApi.Pfad(Slug), Inhaltstyp: BoardTranskripteApi.Json, Cookie: Mi, Inhaltsbytes: kodierung));
            Assert.That(antwort.Status, Is.EqualTo(400), antwort.Inhalt);
        }

        Assert.That(await ZeilenAsync(), Is.EqualTo(vorher), "keine Form setzt etwas zurück oder dreht den Wert: die Zeile bleibt");
        Assert.That(await LiesAsync("jb"), Is.EqualTo("aus/board/an"));

        foreach (var abfrage in new[] { "?erfassen=false", "?erfassen=true", "?quelle=board" })
        {
            var ohneKoerper = await _api.SendeMitMethodeAsync(HttpMethod.Put, Slug, Mi, "", abfrage);
            Assert.That(ohneKoerper.Status, Is.EqualTo(400), "die Abfrage wird nie gelesen: ohne Körper ist es 400");
            Assert.That(BoardTranskripteApi.LiesStand(await _api.SendeMitMethodeAsync(HttpMethod.Put, Slug, Mi, An, abfrage)), Is.EqualTo("an/board/an"), "der Körper allein entscheidet");
            await _api.WaehleAsync(Slug, Mi, false);
        }

        var delete = await _api.SendeMitMethodeAsync(HttpMethod.Delete, Slug, Mi, null, "?erfassen=true");
        Assert.That(BoardTranskripteApi.LiesStand(delete), Is.EqualTo("an/vorgabe/an"), "DELETE ignoriert die Abfrage und setzt zurück");
        await WaehleAsync("mi", false);
        foreach (var rumpf in new[] { Aus, An.PadRight(1024), "  " + An + "\n", "{ \"erfassen\" :\ttrue }" })
        {
            Assert.That((await _api.WaehleAsync(Slug, Mi, rumpf)).Status, Is.EqualTo(200), $"gültige Randform: {rumpf}");
        }
    }

    // Matrix C: Grenze 1 KiB über Länge und chunked, DELETE liest nie einen Körper und der Körper ändert den Wert nie, tröpfelnde Körper halten keine Sperre.
    public async Task DannGeltenDieGrenzeUndDeleteLiestKeinenKoerperAsync()
    {
        await WaehleAsync("mi", false);
        var vorher = await ZeilenAsync();
        foreach (var gestueckelt in new[] { false, true })
        {
            Assert.That((await _api.WaehleAsync(Slug, Mi, An.PadRight(1025), gestueckelt: gestueckelt)).Status, Is.EqualTo(413), $"1025 Byte, gestückelt: {gestueckelt}");
            Assert.That((await _api.WaehleAsync(Slug, Mi, An.PadRight(1024 * 1024), gestueckelt: gestueckelt)).Status, Is.EqualTo(413), $"1 MiB, gestückelt: {gestueckelt}");
        }

        Assert.That(await ZeilenAsync(), Is.EqualTo(vorher));

        foreach (var (rumpf, typ) in new[] { (An, "application/json"), (Aus, "application/json"), ("x", "text/plain"), (new string('x', 1024 * 1024), "application/json"), (An, "application/x-www-form-urlencoded") })
        {
            await WaehleAsync("mi", false);
            var antwort = await _api.SetzeZurueckAsync(Slug, Mi, rumpf, typ);
            Assert.That(BoardTranskripteApi.LiesStand(antwort), Is.EqualTo("an/vorgabe/an"), $"DELETE mit Körper ({typ}, {rumpf.Length} Byte): wie ohne Körper, der Körper setzt nie");
            Assert.That(await LiesAsync("jb"), Is.EqualTo("an/vorgabe/an"));
        }

        await WaehleAsync("mi", false);
        var gestueckeltDelete = await _api.SetzeZurueckAsync(Slug, Mi, An, gestueckelt: true);
        Assert.That(BoardTranskripteApi.LiesStand(gestueckeltDelete), Is.EqualTo("an/vorgabe/an"));

        // C1: ein tröpfelnder Administrator hält weder die Boardzeile noch die Wertzeile — ein zweiter Administrator kommt ohne Wartezeit durch.
        var pfad = BoardTranskripteApi.Pfad(Slug);
        var troepfler = vergabe.Instanz.SendeOffenenChunkAsync(pfad, Mi, "{\"erfassen\":", "PUT");
        await Task.Delay(300);
        var zeit = System.Diagnostics.Stopwatch.StartNew();
        Assert.That(await WaehleAsync("ra", false), Is.EqualTo("aus/board/an"));
        Assert.That(await SetzeZurueckAsync("ra"), Is.EqualTo("an/vorgabe/an"));
        var titel = await vergabe.SendeAsync(new Apianfrage(HttpMethod.Put, $"/api/boards/{Slug}/titel", """{"titel":"Entwicklung"}""", BoardTranskripteApi.Json, Cookie: vergabe.Cookie("ra")));
        Assert.That(titel.Status, Is.AnyOf(200, 204), titel.Inhalt);
        Assert.That(zeit.Elapsed, Is.LessThan(TimeSpan.FromSeconds(4)), "ohne Wartezeit: der Tröpfler hält keine Sperre");
        Assert.That(troepfler.IsCompleted, Is.False, "Positivkontrolle: der Tröpfler wartet noch auf seinen Körper");
        try
        {
            await troepfler;
        }
        catch (Exception fehler) when (fehler is OperationCanceledException or IOException)
        {
        }

        Assert.That(await Skalar("SELECT COUNT(*) FROM dbo.BoardTranskriptwert"), Is.EqualTo("1"), "der Tröpfler hat nichts geschrieben (nur Geheim trägt eine Zeile)");
    }

    // Matrix A8–A10, A13: eine andere Methode, eine Überschreibung oder ein umgebogener Pfad hat nie eine Wirkung; DELETE auf einen Punktsegment-Pfad löscht nie das Board.
    public async Task DannHatNurPutUndDeleteAnDerAdresseWirkungAsync()
    {
        await WaehleAsync("mi", false);
        var vorher = await ZeilenAsync();
        foreach (var methode in new[] { HttpMethod.Post, HttpMethod.Patch, HttpMethod.Head, HttpMethod.Options })
        {
            var antwort = await _api.SendeMitMethodeAsync(methode, Slug, Mi, methode == HttpMethod.Head || methode == HttpMethod.Options ? null : Aus);
            Assert.That(antwort.Status, Is.AnyOf(404, 405), $"{methode}");
        }

        foreach (var zusatz in new[] { new KeyValuePair<string, string>("X-HTTP-Method-Override", "PUT"), new KeyValuePair<string, string>("X-HTTP-Method-Override", "DELETE"), new KeyValuePair<string, string>("X-Method-Override", "DELETE") })
        {
            var antwort = await _api.SendeMitMethodeAsync(HttpMethod.Post, Slug, Mi, An, null, [zusatz]);
            Assert.That(antwort.Status, Is.AnyOf(404, 405), $"POST mit {zusatz.Key}: {zusatz.Value}");
        }

        Assert.That((await _api.SendeMitMethodeAsync(HttpMethod.Post, Slug, Mi, An, "?_method=DELETE")).Status, Is.AnyOf(404, 405));
        Assert.That((await _api.SendeMitMethodeAsync(HttpMethod.Put, Slug, Mi, null)).Status, Is.AnyOf(400, 415), "ein PUT ohne Körper ist kein DELETE");
        var boardweg = await vergabe.SendeAsync(new Apianfrage(HttpMethod.Put, $"/api/boards/{Slug}/titel", Aus, BoardTranskripteApi.Json, Cookie: Mi));
        Assert.That(boardweg.Status, Is.EqualTo(400), "der Titelweg nimmt kein „erfassen“ an");

        Assert.That((await _api.WaehleAsync(Slug, Mi, """{"titel":"x"}""")).Status, Is.EqualTo(400), "der Wert wählt keinen Titel");
        foreach (var pfad in new[] { "/..", "/%2e%2e", "/%2E%2E", "/.%2e", "/%252e%252e", "/..%2f.." })
        {
            foreach (var methode in new[] { HttpMethod.Put, HttpMethod.Delete })
            {
                var antwort = await _api.SendeRohenPfadAsync(methode, BoardTranskripteApi.Pfad(Slug) + pfad, Mi, methode == HttpMethod.Put ? An : null);
                Assert.That(antwort.Status, Is.AnyOf(400, 404, 405), $"{methode} …/transkripte{pfad}");
                Assert.That(await Skalar("SELECT COUNT(*) FROM dbo.Board WHERE Slug = 'entwicklung' AND GeloeschtAm IS NULL"), Is.EqualTo("1"), $"{methode} …/transkripte{pfad} löscht das Board nie");
            }
        }

        Assert.That(await ZeilenAsync(), Is.EqualTo(vorher), "keine falsche Methode und kein umgebogener Pfad ändert etwas");
    }

    // US-2 und Matrix H: die Kopie trägt den über den Weg gesetzten Wert; ohne eigenen Wert folgt sie der Vorgabe; nur der Wert der eigenen Vorlage.
    public async Task DannTraegtDieKopieDenWertDerVorlageAsync()
    {
        await WaehleAsync("mi", false);
        var boards = new BoardApi(vergabe.Instanz);
        var kopie = await boards.SendeKopieAsync(Slug, """{"titel":"Kopie Aus"}""", Mi);
        Assert.That(kopie.Status, Is.EqualTo(201), kopie.Inhalt);
        var kopieSlug = JsonDocument.Parse(kopie.Inhalt).RootElement.GetProperty("slug").GetString()!;
        Assert.That(await LiesAsync("mi", kopieSlug), Is.EqualTo("aus/board/an"), "Kopie trägt den Transkriptwert");
        Assert.That(await SetzeZurueckAsync("mi", kopieSlug), Is.EqualTo("an/vorgabe/an"));
        Assert.That(await LiesAsync("mi"), Is.EqualTo("aus/board/an"), "die Vorlage bleibt");
        Assert.That(await WaehleAsync("mi", true, kopieSlug), Is.EqualTo("an/board/an"));
        Assert.That(await LiesAsync("mi"), Is.EqualTo("aus/board/an"), "ein Wert der Kopie ändert die Vorlage nicht");

        await SetzeZurueckAsync("mi");
        var ohneWert = await boards.SendeKopieAsync(Slug, """{"titel":"Kopie Ohne"}""", Mi);
        var ohneSlug = JsonDocument.Parse(ohneWert.Inhalt).RootElement.GetProperty("slug").GetString()!;
        Assert.That(await Skalar($"SELECT COUNT(*) FROM dbo.BoardTranskriptwert WHERE BoardId = (SELECT Id FROM dbo.Board WHERE Slug = '{ohneSlug}')"), Is.EqualTo("0"), "ohne eigenen Wert ergibt eine Kopie ohne eigenen Wert");
        await StelleVorgabeAsync(false);
        Assert.That(await LiesAsync("mi", ohneSlug), Is.EqualTo("aus/vorgabe/aus"), "die Kopie ohne Wert folgt dem späteren Wechsel der Vorgabe");
        Assert.That(await LiesAsync("mi", Geheim), Is.EqualTo("aus/board/aus"), "die Zeile eines anderen Boards bleibt bei sich");
        Assert.That(await Skalar($"SELECT COUNT(*) FROM dbo.BoardTranskriptwert WHERE BoardId = (SELECT Id FROM dbo.Board WHERE Slug = '{kopieSlug}')"), Is.EqualTo("1"), "nur der Wert der eigenen Vorlage wurde kopiert");
    }

    // J1–J5: jede wirksame Wahl weckt genau einmal ohne Inhalt, Unverändertes, Abweisungen und der Wechsel der Vorgabe wecken nicht, der Verlauf hat je Wahl einen Eintrag.
    public async Task DannWecktJedeWirksameWahlGenauEinmalOhneInhaltAsync()
    {
        await vergabe.LiesStromAsync("jb", async liesJb =>
        {
            var vorher = await Skalar("SELECT ISNULL(MAX(Nr), 0) FROM dbo.BoardEreignis");
            await WaehleAsync("mi", false);
            var erster = await liesJb();
            Assert.That(erster?.Art, Is.EqualTo("board.transkripte-geaendert"));
            using var daten = JsonDocument.Parse(erster!.Daten);
            Assert.That(daten.RootElement.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "id", "art", "board", "zeit" }));
            Assert.That(daten.RootElement.GetProperty("board").GetString(), Is.EqualTo(Slug), "Positivkontrolle: Art und Board stehen im Rahmen");
            Assert.That(erster.Daten, Does.Not.Contain("aus").And.Not.Contain("vorgabe").And.Not.Contain("erfassen"));
            Assert.That(daten.RootElement.GetProperty("id").GetInt64(), Is.GreaterThan(long.Parse(vorher)));

            await WaehleAsync("mi", false);
            await WaehleAsync("ra", false);
            await StelleVorgabeAsync(false);
            await StelleVorgabeAsync(true);
            BoardTranskripteApi.PruefeFehler(await _api.WaehleAsync(Slug, vergabe.Cookie("tk"), An), 403, "recht.fehlt");
            BoardTranskripteApi.PruefeFehler(await _api.WaehleAsync(Slug, Mi, "{"), 400, "anfrage.ungueltig");
            await SetzeZurueckAsync("mi");
            var zweiter = await liesJb();
            Assert.That(zweiter?.Art, Is.EqualTo("board.transkripte-geaendert"));
            using var zweiteDaten = JsonDocument.Parse(zweiter!.Daten);
            var nummern = (await Skalar("SELECT STRING_AGG(Nr, ',') WITHIN GROUP (ORDER BY Nr) FROM dbo.BoardEreignis WHERE Art = 'board.transkripte-gesetzt' AND BoardId = (SELECT Id FROM dbo.Board WHERE Slug = 'entwicklung')")).Split(',');
            Assert.That(nummern, Has.Length.EqualTo(2), "genau zwei Einträge im Verlauf, Unverändertes, Abweisungen und die Vorgabe schrieben keinen");
            Assert.That(zweiteDaten.RootElement.GetProperty("id").GetInt64(), Is.EqualTo(long.Parse(nummern[1])), "der zweite Weckruf ist der der zweiten Wahl: dazwischen kam keiner");
            Assert.That(await VerlaufAsync(), Is.EqualTo("\"vorgabe\">\"aus\";\"aus\">\"vorgabe\""));
        });
    }

    public async Task DannMeldetDieBeschreibungDieWegeMitIhrerZugangsgrenzeAsync()
    {
        var wege = await new BeschreibungApi(vergabe.Instanz).WeglisteAsync();
        var grenzen = wege.EnumerateArray().Where(weg => weg.GetProperty("pfad").GetString() == BoardTranskripteApi.Pfad("{slug}").Replace("%7Bslug%7D", "{slug}", StringComparison.Ordinal))
            .ToDictionary(weg => weg.GetProperty("methode").GetString()!, weg => weg.GetProperty("zugangsgrenze").GetString());
        Assert.That(grenzen, Is.EqualTo(new Dictionary<string, string?> { ["GET"] = "auch-key", ["PUT"] = "sitzung", ["DELETE"] = "sitzung" }), "nicht anonym und nicht mit Key; nur GET liest mit Key");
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

    private async Task<string> Skalar(string sql)
    {
        await using var verbindung = new Microsoft.Data.SqlClient.SqlConnection(vergabe.Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        var wert = await befehl.ExecuteScalarAsync();
        return wert is DBNull or null ? string.Empty : Convert.ToString(wert, System.Globalization.CultureInfo.InvariantCulture)!;
    }

    public ValueTask DisposeAsync() => vergabe.DisposeAsync();
}
