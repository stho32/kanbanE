using KanbanE.AcceptanceTests.Testsprache.Api;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

// Testsprache „Anwendungen eines Boards“ (R00132, ADR-0083, Angriffsmatrix I0078): Gegeben „Entwicklung“ von mi (Administratorin), tk bearbeitet, jb eingeladen, ab ohne Recht, sa Superadmin
// ohne eigenes Recht; im Register stehen kanbanD (kd) und gitreviewA (gw). Alles über die Wege der Anwendung; Bestände über die Testumgebung.
internal sealed class Boardanwendungen(Rechtevergabe vergabe) : IAsyncDisposable
{
    private const string Slug = Rechtevergabe.Board;
    private readonly AnwendungsbindungApi _api = new(vergabe.Instanz);

    public static async Task<Boardanwendungen> GegebenEntwicklungAsync()
    {
        var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        try
        {
            await vergabe.GegebenHatAsync("tk", "bearbeiten");
            await vergabe.GegebenHatAsync("jb", "eingeladen");
            var welt = new Boardanwendungen(vergabe);
            Assert.That((await welt._api.RegistriereAsync("kd", "kanbanD", vergabe.Cookie("sa"))).Status, Is.EqualTo(201));
            Assert.That((await welt._api.RegistriereAsync("gw", "gitreviewA", vergabe.Cookie("sa"))).Status, Is.EqualTo(201));
            return welt;
        }
        catch
        {
            await vergabe.DisposeAsync();
            throw;
        }
    }

    public string Mi => vergabe.Cookie("mi");

    // Kriterium von F0089/F0090: Mi bindet kanbanD, das Board nennt sie nach Kürzel (auch mit Key, für jeden, der das Board sieht), ein zweites Binden ändert nichts, Lösen entfernt sie.
    public async Task DannBindetUndLoestDieAdministratorinUndDasBoardNenntDieAnwendungenAsync()
    {
        var key = await vergabe.KeyVonAsync("mi");
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(await _api.LiesBoardAsync(Slug, Mi)), Is.Empty, "ein Board ohne Bindung nennt eine leere Liste");

        var gw = await _api.BindeAsync(Slug, "gw", Mi);
        var kd = await _api.BindeAsync(Slug, "kd", Mi);
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(gw), Is.EqualTo(new[] { "gw=gitreviewA" }));
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(kd), Is.EqualTo(new[] { "gw=gitreviewA", "kd=kanbanD" }), "nach Kürzel, binär");
        Assert.That(kd.Inhalt, Is.EqualTo("""{"anwendungen":[{"kuerzel":"gw","name":"gitreviewA"},{"kuerzel":"kd","name":"kanbanD"}]}"""), "genau zwei Felder je Eintrag");

        var vorherZeilen = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var nochmal = await _api.BindeAsync(Slug, "kd", Mi);
        Assert.That((nochmal.Status, nochmal.Inhalt), Is.EqualTo((200, kd.Inhalt)), "ein zweites Binden ist keine Änderung");
        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorherZeilen), "nichts geschrieben");

        foreach (var antwort in new[] { await _api.LiesBoardAsync(Slug, Mi), await _api.LiesBoardAsync(Slug, vergabe.Cookie("tk")), await _api.LiesBoardAsync(Slug, vergabe.Cookie("jb")),
                     await _api.LiesBoardAsync(Slug, null, key), await _api.LiesBoardAsync(Slug, vergabe.Cookie("sa")) })
        {
            Assert.That(AnwendungsbindungApi.LiesAnwendungen(antwort), Is.EqualTo(new[] { "gw=gitreviewA", "kd=kanbanD" }), "alle, die das Board sehen, lesen dasselbe — auch mit Key");
        }

        var geloest = await _api.LoeseAsync(Slug, "kd", Mi);
        Assert.That((geloest.Status, geloest.Inhalt), Is.EqualTo((204, "")));
        var vorherNochmal = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        Assert.That((await _api.LoeseAsync(Slug, "kd", Mi)).Status, Is.EqualTo(204), "ein zweites Lösen ist keine Änderung");
        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorherNochmal));
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(await _api.LiesBoardAsync(Slug, Mi)), Is.EqualTo(new[] { "gw=gitreviewA" }));
    }

    // Matrix A–C: je Weg dieselben Abweisungen in derselben Reihenfolge, nach jeder keine geschriebene Zeile.
    public async Task DannWerdenBeideWegeNachAusweisKuerzelBoardRechtUndKoerperAbgewiesenAsync()
    {
        var key = await vergabe.KeyVonAsync("mi");
        var wege = new (string Name, Func<string, string, string?, string?, string?, string?, Task<Apiantwort>> Sende)[]
        {
            ("PUT", (slug, kuerzel, cookie, auth, herkunft, rumpf) => _api.BindeAsync(slug, kuerzel, cookie, auth, herkunft, rumpf)),
            ("DELETE", (slug, kuerzel, cookie, auth, herkunft, rumpf) => _api.LoeseAsync(slug, kuerzel, cookie, auth, herkunft, rumpf))
        };
        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);

        foreach (var (name, sende) in wege)
        {
            AnwendungsbindungApi.PruefeFehler(await sende(Slug, "kd", null, null, null, null), 401, "anmeldung.erforderlich", name);
            AnwendungsbindungApi.PruefeFehler(await sende(Slug, "kd", "kanbanE.sitzung=erfunden", null, null, null), 401, "anmeldung.erforderlich", name);
            var mitKey = await sende(Slug, "kd", null, key, null, null);
            AnwendungsbindungApi.PruefeFehler(mitKey, 403, "anmeldung.sitzung-erforderlich", name + " Key");
            foreach (var schlecht in new[] { "KD", "k-d", "kanbanDxy1", "%C3%A4", "1%2F2" })
            {
                var vorPfadUndBoard = await sende("gibt-es-nicht", schlecht, null, key, null, null);
                Assert.That((vorPfadUndBoard.Status, vorPfadUndBoard.Inhalt), Is.EqualTo((mitKey.Status, mitKey.Inhalt)), $"{name}: ein Key bekommt 403 vor Pfad und Board, auch bei „{schlecht}“");
            }

            var keyUndCookie = await sende(Slug, "kd", Mi, key, null, null);
            Assert.That((keyUndCookie.Status, keyUndCookie.Inhalt), Is.EqualTo((mitKey.Status, mitKey.Inhalt)), $"{name}: Key und Cookie");

            foreach (var schlecht in new[] { "KD", "Kd", "k-d", "kanbanDxy1", "k%C3%A4", "k%20d", "%E2%80%AEdk", "1234567890" })
            {
                AnwendungsbindungApi.PruefeFehler(await sende("gibt-es-nicht", schlecht, Mi, null, null, null), 400, "anwendung.kuerzel-ungueltig", $"{name} Kürzel „{schlecht}“ vor dem Board");
                AnwendungsbindungApi.PruefeFehler(await sende(Slug, schlecht, vergabe.Cookie("jb"), null, null, null), 400, "anwendung.kuerzel-ungueltig", $"{name} jb Kürzel „{schlecht}“ vor dem Recht");
            }

            var unbekannt = await sende("gibt-es-nicht", "kd", Mi, null, null, null);
            AnwendungsbindungApi.PruefeFehler(unbekannt, 404, "board.nicht-gefunden", name);
            foreach (var wer in new[] { "ab", "xa" })
            {
                var verborgen = await sende(Slug, "kd", vergabe.Cookie(wer), null, null, null);
                Assert.That((verborgen.Status, verborgen.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), $"{name}: {wer} sieht das Board nicht — byte-gleich zum unbekannten Board");
            }

            foreach (var wer in new[] { "tk", "jb" })
            {
                AnwendungsbindungApi.PruefeFehler(await sende(Slug, "kd", vergabe.Cookie(wer), null, null, null), 403, "recht.fehlt", $"{name} {wer}");
                AnwendungsbindungApi.PruefeFehler(await sende(Slug, "zz", vergabe.Cookie(wer), null, null, null), 403, "recht.fehlt", $"{name} {wer}: das Recht vor dem Register");
            }

            AnwendungsbindungApi.PruefeFehler(await sende(Slug, "kd", Mi, null, "https://boese.example", null), 403, "herkunft.unzulaessig", name);
            foreach (var rumpf in new[] { "{}", "x", "[]", " ", "{\"kuerzel\":\"kd\"}" })
            {
                AnwendungsbindungApi.PruefeFehler(await sende(Slug, "kd", Mi, null, null, rumpf), 400, "anfrage.ungueltig", $"{name} Körper „{rumpf}“");
                AnwendungsbindungApi.PruefeFehler(await sende(Slug, "zz", Mi, null, null, rumpf), 400, "anfrage.ungueltig", $"{name} Körper vor dem Register „{rumpf}“");
            }

            AnwendungsbindungApi.PruefeFehler(await sende(Slug, "zz", Mi, null, null, null), 400, "bindung.anwendung-unbekannt", name);
            AnwendungsbindungApi.PruefeFehler(await sende(Slug, "kd0", Mi, null, null, null), 400, "bindung.anwendung-unbekannt", name + " nicht registriertes, gültig geformtes Kürzel");
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile");
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(await _api.LiesBoardAsync(Slug, Mi)), Is.Empty);
    }

    // Matrix D, H: ein archiviertes Board ist verborgen (404 byte-gleich), seine Bindung hält die Anwendung (409 mit Zahl), das Zurückholen bringt sie unverändert wieder.
    public async Task DannHaeltDieBindungAktiverUndArchivierterBoardsDieAnwendungFestAsync()
    {
        Assert.That((await _api.BindeAsync(Slug, "kd", Mi)).Status, Is.EqualTo(200));
        var superadmin = vergabe.Cookie("sa");

        var einBoard = await _api.EntferneAnwendungAsync("kd", superadmin);
        Assert.That((einBoard.Status, einBoard.Inhalt), Is.EqualTo((409, """{"fehler":"anwendung.gebunden","boards":1,"archiviert":0}""")));

        await new BoardarchivApi(vergabe.Instanz, Mi).ArchiviereAsync(Slug, "Entwicklung");
        var archiviert = await _api.EntferneAnwendungAsync("kd", superadmin);
        Assert.That((archiviert.Status, archiviert.Inhalt), Is.EqualTo((409, """{"fehler":"anwendung.gebunden","boards":0,"archiviert":1}""")), "ein archiviertes Board hält die Bindung");
        var unbekannt = await _api.BindeAsync("gibt-es-nicht", "kd", Mi);
        var verborgen = await _api.BindeAsync(Slug, "kd", Mi);
        Assert.That((verborgen.Status, verborgen.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), "ein archiviertes Board ist für den Schreibweg verborgen");
        Assert.That((await _api.LoeseAsync(Slug, "kd", superadmin)).Status, Is.EqualTo(404), "auch für den Superadmin");

        await new BoardarchivApi(vergabe.Instanz, Mi).HoleZurueckAsync(Slug, "Entwicklung");
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(await _api.LiesBoardAsync(Slug, Mi)), Is.EqualTo(new[] { "kd=kanbanD" }), "das Zurückholen bringt die Bindung unverändert wieder");
        Assert.That((await _api.LoeseAsync(Slug, "kd", Mi)).Status, Is.EqualTo(204));
        var frei = await _api.EntferneAnwendungAsync("kd", superadmin);
        Assert.That(frei.Status, Is.EqualTo(204), "ohne Bindung lässt sich die Anwendung entfernen");
    }

    // Matrix B (Körper vor der Boardsperre): ein angekündigter, nie vollständiger Körper hält weder die Boardzeile noch die Anwendungszeile; andere Schreiber antworten sofort,
    // und das Binden endet als Abweisung ohne Bindung.
    public async Task DannHaeltEinGetroepfeltesBindenKeineSperreUndEndetOhneBindungAsync()
    {
        var superadmin = vergabe.Cookie("sa");
        Assert.That((await _api.RegistriereAsync("tr", "transcriptreviewA", superadmin)).Status, Is.EqualTo(201));
        var lieferung = Koerpertransport.MitInhaltslaenge($"/api/boards/{Slug}/anwendungen/kd", Mi, "{", 1_000_000, 1, "PUT");
        var langsam = vergabe.Instanz.LiefereKoerperAsync(lieferung);
        await Task.Delay(500);

        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var titel = await new BoardApi(vergabe.Instanz).SetzeTitelAsync(Slug, superadmin, """{"titel":"Entwicklung zwei"}""");
        var entfernt = await _api.EntferneAnwendungAsync("tr", superadmin);
        uhr.Stop();

        Assert.That(titel.Status, Is.EqualTo(200), titel.Inhalt);
        Assert.That(entfernt.Status, Is.EqualTo(204), entfernt.Inhalt);
        Assert.That(uhr.Elapsed, Is.LessThan(TimeSpan.FromSeconds(4)), "beide antworten, ohne auf das Binden zu warten");
        var ergebnis = await langsam;
        Assert.That(ergebnis.RohAntwort, Does.Match(@"^HTTP/1\.1 40[08] ").And.Contain("\"fehler\":\"anfrage."), "das getröpfelte Binden endet als Abweisung");
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(await _api.LiesBoardAsync(Slug, Mi)), Is.Empty, "es entstand keine Bindung");
    }

    // Matrix G: das Kürzel wechselt, die Bindung bleibt an der Anwendung; das alte Kürzel ist nicht registriert, das neue bindet dieselbe.
    public async Task DannFolgtDieBindungDemWechselDesKuerzelsAsync()
    {
        Assert.That((await _api.BindeAsync(Slug, "kd", Mi)).Status, Is.EqualTo(200));
        var wechsel = await vergabe.SendeAsync(new Apianfrage(HttpMethod.Put, "/api/anwendungen/kd/kuerzel", """{"neu":"kb","bestaetigt":true}""", "application/json", vergabe.Cookie("sa")));
        Assert.That(wechsel.Status, Is.EqualTo(200), wechsel.Inhalt);

        Assert.That(AnwendungsbindungApi.LiesAnwendungen(await _api.LiesBoardAsync(Slug, Mi)), Is.EqualTo(new[] { "kb=kanbanD" }), "das Board nennt das aktuelle Kürzel");
        AnwendungsbindungApi.PruefeFehler(await _api.BindeAsync(Slug, "kd", Mi), 400, "bindung.anwendung-unbekannt", "das abgelöste Kürzel ist nicht registriert");
        Assert.That((await _api.BindeAsync(Slug, "kb", Mi)).Status, Is.EqualTo(200), "dieselbe Anwendung, schon gebunden");
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(await _api.LiesBoardAsync(Slug, Mi)), Is.EqualTo(new[] { "kb=kanbanD" }));
    }

    // Matrix F: Name und Kürzel sind Fremdtext — nie im Protokoll, nie im Ereignis; das Ereignis nennt nur die Id.
    public async Task DannNenntDasEreignisNurDieIdUndKeinKuerzelAsync()
    {
        var gebunden = await _api.BindeAsync(Slug, "kd", Mi);
        Assert.That(gebunden.Status, Is.EqualTo(200), gebunden.Inhalt);
        var anwendungId = await Anwendungsbestand.AnwendungIdAsync(vergabe.Verbindung, "kd");
        Assert.That((await _api.LoeseAsync(Slug, "kd", Mi)).Status, Is.EqualTo(204));

        var ereignisse = await Bindungsbestand.EreignisseAsync(vergabe.Verbindung);
        Assert.That(ereignisse, Is.EqualTo($$"""board.anwendung-gebunden||{"anwendungId":{{anwendungId}}};board.anwendung-geloest|{"anwendungId":{{anwendungId}}}|"""));
        Assert.That(JsonDocument.Parse(gebunden.Inhalt).RootElement.GetProperty("anwendungen").GetArrayLength(), Is.EqualTo(1));
    }

    // Muss 1 der Nacharbeit: Binden und Lösen meinen die Anwendung, die der Mensch gesehen hat (Stand aus dem Register), nie die, die inzwischen unter demselben Kürzel steht.
    public async Task DannBindetUndLoestNurDieAngezeigteAnwendungAsync()
    {
        var superadmin = vergabe.Cookie("sa");
        Assert.That((await _api.RegistriereAsync("zz", "Zeiterfassung", superadmin)).Status, Is.EqualTo(201));
        var gesehen = AnwendungsbindungApi.StandVon(await _api.LiesRegisterAsync(Mi), "zz");
        Assert.That(gesehen, Is.Not.Null.And.Not.Empty, "das Register nennt je Anwendung einen Stand");
        Assert.That((await _api.EntferneAnwendungAsync("zz", superadmin)).Status, Is.EqualTo(204));
        Assert.That((await _api.RegistriereAsync("zz", "Zahlungszentrum", superadmin)).Status, Is.EqualTo(201));
        var jetzt = AnwendungsbindungApi.StandVon(await _api.LiesRegisterAsync(Mi), "zz");
        Assert.That(jetzt, Is.Not.EqualTo(gesehen), "unter demselben Kürzel steht eine andere Anwendung, also ein anderer Stand");

        var vorher = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        var binden = await _api.BindeAsync(Slug, "zz", Mi, stand: gesehen);
        AnwendungsbindungApi.PruefeFehler(binden, 409, "anwendung.ausgetauscht", "Binden mit dem Stand der gesehenen Anwendung");
        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(vorher), "die Abweisung schreibt nichts, auch kein Ereignis");
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(await _api.LiesBoardAsync(Slug, Mi)), Is.Empty, "das Board ist an keine Anwendung gebunden");

        foreach (var falsch in new[] { "\"anwendung-0\"", "x", "*", gesehen + gesehen, jetzt!.ToUpperInvariant() + "x" })
        {
            AnwendungsbindungApi.PruefeFehler(await _api.BindeAsync(Slug, "zz", Mi, stand: falsch), 409, "anwendung.ausgetauscht", $"Binden mit fremdem Stand „{falsch}“");
        }

        var richtig = await _api.BindeAsync(Slug, "zz", Mi, stand: jetzt);
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(richtig), Is.EqualTo(new[] { "zz=Zahlungszentrum" }), "mit dem heutigen Stand bindet es die heutige Anwendung");
        var nochmal = await _api.BindeAsync(Slug, "zz", Mi, stand: jetzt);
        Assert.That((nochmal.Status, nochmal.Inhalt), Is.EqualTo((richtig.Status, richtig.Inhalt)), "ein zweites Binden ist keine Änderung");

        var gebunden = await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung);
        AnwendungsbindungApi.PruefeFehler(await _api.LoeseAsync(Slug, "zz", Mi, stand: gesehen), 409, "anwendung.ausgetauscht", "Lösen mit dem Stand der gesehenen Anwendung");
        Assert.That(await Zeilenbestand.AllerTabellenAsync(vergabe.Verbindung), Is.EqualTo(gebunden), "das falsche Lösen schreibt nichts");
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(await _api.LiesBoardAsync(Slug, Mi)), Is.EqualTo(new[] { "zz=Zahlungszentrum" }), "die Bindung bleibt");
        Assert.That((await _api.LoeseAsync(Slug, "zz", Mi, stand: jetzt)).Status, Is.EqualTo(204), "mit dem heutigen Stand löst es");
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(await _api.LiesBoardAsync(Slug, Mi)), Is.Empty);

        Assert.That((await _api.BindeAsync(Slug, "zz", Mi)).Status, Is.EqualTo(200), "ohne Stand bindet der Aufrufer nicht an eine bestimmte Anwendung (Weg und Körper unverändert)");
    }

    // Der Stand ist an die Anwendung gebunden, nicht an ihr Kürzel oder ihren Namen; er geht nur an die Sitzung, nie an einen Key und nie in die Antwort des Boards.
    public async Task DannHaeltDerStandDieAnwendungUndGehtNurAnDieSitzungAsync()
    {
        var superadmin = vergabe.Cookie("sa");
        var key = await vergabe.KeyVonAsync("mi");
        var vorher = AnwendungsbindungApi.StandVon(await _api.LiesRegisterAsync(Mi), "kd");
        Assert.That(vorher, Is.Not.Null.And.Not.Empty, "die Sitzung liest je Anwendung einen Stand");
        var wechsel = await vergabe.SendeAsync(new Apianfrage(HttpMethod.Put, "/api/anwendungen/kd/kuerzel", """{"neu":"kb","bestaetigt":true}""", "application/json", superadmin));
        Assert.That(wechsel.Status, Is.EqualTo(200), wechsel.Inhalt);
        Assert.That(AnwendungsbindungApi.StandVon(await _api.LiesRegisterAsync(Mi), "kb"), Is.EqualTo(vorher), "dieselbe Anwendung unter neuem Kürzel hat denselben Stand");
        Assert.That((await _api.BindeAsync(Slug, "kb", Mi, stand: vorher)).Status, Is.EqualTo(200));

        Assert.That(AnwendungsbindungApi.StandVon(await _api.LiesRegisterAsync(null, key), "kb"), Is.Null, "ein Key liest das Register ohne Stand");
        var board = await _api.LiesBoardAsync(Slug, Mi);
        Assert.That(board.Inhalt, Does.Not.Contain("stand"), "das Board nennt genau Kürzel und Name");
    }

    public async Task LegeKarteAnAsync(string titel)
    {
        var antwort = await vergabe.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/aufgaben", JsonSerializer.Serialize(new { titel, board = Slug }), "application/json", Mi));
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
    }

    // Eine zweite Administratorin löst die gebundene Anwendung, entfernt sie, trägt unter demselben Kürzel eine andere ein und bindet diese, während ein Reiter noch die frühere zeigt.
    public async Task TauscheDieGebundeneAnwendungUnterDemselbenKuerzelAsync(string kuerzel, string neuerName)
    {
        Assert.That((await LoeseAsync(kuerzel)).Status, Is.EqualTo(204));
        Assert.That((await EntferneAnwendungAsync(kuerzel)).Status, Is.EqualTo(204));
        Assert.That((await RegistriereAsync(kuerzel, neuerName)).Status, Is.EqualTo(201));
        Assert.That((await BindeAsync(kuerzel)).Status, Is.EqualTo(200));
    }

    public Task<Apiantwort> BindeAsync(string kuerzel) => _api.BindeAsync(Slug, kuerzel, Mi);

    public Task<Apiantwort> LoeseAsync(string kuerzel) => _api.LoeseAsync(Slug, kuerzel, Mi);

    public Task<Apiantwort> LiesBoardAsync() => _api.LiesBoardAsync(Slug, Mi);

    public Task<Apiantwort> EntferneAnwendungAsync(string kuerzel) => _api.EntferneAnwendungAsync(kuerzel, vergabe.Cookie("sa"));

    public Task<Apiantwort> RegistriereAsync(string kuerzel, string name) => _api.RegistriereAsync(kuerzel, name, vergabe.Cookie("sa"));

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

    // Weitere Boards (Titel „Aktiv0“ … , „Alt0“ …), alle an dieselbe Anwendung gebunden; die „Alt“-Boards sind archiviert.
    public async Task GegebenBoardsGebundenAsync(string kuerzel, int aktive, int archivierte)
    {
        for (var nr = 0; nr < aktive + archivierte; nr++)
        {
            var titel = nr < aktive ? $"Aktiv{nr}" : $"Alt{nr - aktive}";
            await vergabe.LegeBoardAnAsync("mi", titel);
            var slug = titel.ToLowerInvariant();
            Assert.That((await _api.BindeAsync(slug, kuerzel, Mi)).Status, Is.EqualTo(200), titel);
            if (nr >= aktive)
            {
                await new BoardarchivApi(vergabe.Instanz, Mi).ArchiviereAsync(slug, titel);
            }
        }
    }

    // Mi bleibt nicht die letzte Administratorin: erst wird jb Administrator, dann sinkt mi auf „bearbeiten“.
    public async Task<Apiantwort> EntziehtMiDasRechtAsync()
    {
        Assert.That((await vergabe.WennGibtAsync("sa", "jb", "administrator")).Status, Is.EqualTo(200));
        return await vergabe.WennGibtAsync("sa", "mi", "bearbeiten");
    }

    public async Task ArchiviertEntwicklungAsync() => await new BoardarchivApi(vergabe.Instanz, Mi).ArchiviereAsync(Slug, "Entwicklung");

    public Task<Anmeldeseite> ImBrowserAsync(string kuerzel) => vergabe.MeldeImBrowserAnAsync(kuerzel);

    public ValueTask DisposeAsync() => vergabe.DisposeAsync();
}
