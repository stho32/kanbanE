using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Ziehen;

// Angriffsmatrix I0038 (L2: das echte Programm), Teil 2 zu ZiehenApiTests: Reihenfolge Sicht → Recht → Kopf → Spalte für Sitzung und Key (A2, A3, A5–A7), Kopfvarianten roh und
// über HTTP/2 (A8, A9), Wer und Besitz (C4–C6, C8), Zeit von außen (B14), Superadmin, Passwortpflicht und Herkunft (I1–I3), Antwortköpfe (F6, F10). Jede abgewiesene Zeile prüft den
// Zustand der Datenbank vorher und nachher, die Positivkontrolle läuft im selben Lauf.
[TestFixture]
[Category("Akzeptanz")]
public sealed class ZiehenAngriffsmatrixApiTests
{
    private const string Gueltig = "lauf-7";

    [Test]
    public async Task A2_A3_A6_Sicht_vor_Recht_vor_Kopf_vor_Spalte_und_unsichtbar_gleich_unbekannt_gleich_geloescht_fuer_Sitzung_und_Key()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.LegeBoardMitStufeVonMiAnAsync("Eingeladen", 1);
        await fall.Keys.LegeBoardMitStufeVonMiAnAsync("Altakte", 2);
        await fall.LiesTextAsync("UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Slug = N'altakte'; SELECT 0");
        var wege = new (string Name, AlsAgent.Zugweg Weg)[] { ("Key", fall.ZugMitKey()), ("Sitzung", await fall.ZugMitSitzungAsync()) };
        var vorher = await fall.ZugzustandAsync();

        foreach (var (name, weg) in wege)
        {
            AlsAgent.PruefeAbgewiesen(await weg("eingeladen", AlsAgent.GueltigerKoerper, null), 403, "recht.fehlt", $"A2 {name} ohne Kopf: nie 400 instanz.fehlt");
            AlsAgent.PruefeAbgewiesen(await weg("eingeladen", AlsAgent.GueltigerKoerper, null, Gueltig), 403, "recht.fehlt", $"A2 {name} mit Kopf");
            AlsAgent.PruefeAbgewiesen(await weg("eingeladen", AlsAgent.GueltigerKoerper, null, "lauf 7"), 400, "instanz.ungueltig", $"A2 {name}: die Form des Kopfes hängt nur am Kopf");
            AlsAgent.PruefeAbgewiesen(await weg("eingeladen", AlsAgent.KoerperMit("Gibt es nicht"), null), 403, "recht.fehlt", $"A6 {name}: Recht vor Spalte");
            AlsAgent.PruefeAbgewiesen(await weg(fall.Keys.FremdesBoard.Slug, AlsAgent.KoerperMit("Gibt es nicht"), null), 404, "board.nicht-gefunden", $"A6 {name}: Sicht vor Spalte");
            AlsAgent.PruefeAbgewiesen(await weg(fall.Keys.Entwicklung.Slug, AlsAgent.KoerperMit("Gibt es nicht"), null), 400, "instanz.fehlt", $"A6 {name}: Kopf vor Spalte");

            var abdruecke = new List<string>();
            foreach (var slug in new[] { fall.Keys.FremdesBoard.Slug, "gibtesnicht", "altakte" })
            {
                abdruecke.Add(AlsAgent.Abdruck(await weg(slug, AlsAgent.GueltigerKoerper, null)));
                abdruecke.Add(AlsAgent.Abdruck(await weg(slug, AlsAgent.GueltigerKoerper, null, Gueltig)));
            }

            Assert.That(abdruecke.Distinct().ToList(), Has.Count.EqualTo(1), $"A3 {name}: unsichtbar, unbekannt und gelöscht ×  ohne und mit Kopf antworten byte-gleich");
            Assert.That(abdruecke[0], Does.StartWith("404|{\"fehler\":\"board.nicht-gefunden\"}|"));
        }

        Assert.That(await fall.ZugzustandAsync(), Is.EqualTo(vorher), "keine Abweisung schreibt");
        Assert.That((await wege[0].Weg(fall.Keys.Entwicklung.Slug, AlsAgent.GueltigerKoerper, null, Gueltig)).Status, Is.EqualTo(200), "Positivkontrolle");
    }

    [Test]
    public async Task A5_A7_Die_Form_von_Koerper_und_Kopf_haengt_nie_vom_Board_ab_und_Koerperfehler_gehen_Kopffehlern_vor()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var wege = new (string Name, AlsAgent.Zugweg Weg)[] { ("Key", fall.ZugMitKey()), ("Sitzung", await fall.ZugMitSitzungAsync()) };
        var boards = new[] { fall.Keys.Entwicklung.Slug, fall.Keys.FremdesBoard.Slug, "gibtesnicht" };
        var vorher = await fall.ZugzustandAsync();
        var gross = AlsAgent.GueltigerKoerper.PadRight(16385);
        var koerper = new (string Name, string Inhalt, string? Typ, int Status, string Code)[]
        {
            ("kein JSON", AlsAgent.GueltigerKoerper, "text/plain", 415, "anfrage.kein-json"),
            ("16385 Byte", gross, null, 413, "anfrage.zu-gross"),
            ("[]", "[]", null, 400, "anfrage.ungueltig"),
            ("null", "null", null, 400, "anfrage.ungueltig"),
            ("Text", "\"text\"", null, 400, "anfrage.ungueltig"),
            ("von fehlt", "{}", null, 400, "spalte.ungueltig"),
            ("von Zahl", """{"von":1}""", null, 400, "spalte.ungueltig"),
            ("von Array", """{"von":["Zu erledigen"]}""", null, 400, "spalte.ungueltig"),
            ("von null", """{"von":null}""", null, 400, "spalte.ungueltig"),
            ("von Objekt", """{"von":{}}""", null, 400, "spalte.ungueltig"),
            ("von true", """{"von":true}""", null, 400, "spalte.ungueltig")
        };

        foreach (var (name, weg) in wege)
        {
            foreach (var (art, inhalt, typ, status, code) in koerper)
            {
                foreach (var kopf in new[] { Array.Empty<string>(), ["lauf 7"], [Gueltig] })
                {
                    var antworten = new List<Apiantwort>();
                    foreach (var slug in boards)
                    {
                        antworten.Add(await weg(slug, inhalt, typ, kopf));
                    }

                    Assert.That(antworten.Select(AlsAgent.Abdruck).Distinct().ToList(), Has.Count.EqualTo(1), $"A5 {name} {art} Kopf {string.Join(",", kopf)}: dieselbe Antwort für sichtbar, unsichtbar, unbekannt");
                    AlsAgent.PruefeAbgewiesen(antworten[0], status, code, $"A5/A7 {name} {art} Kopf {string.Join(",", kopf)}: der Körper kommt vor dem Kopf");
                }
            }

            var gueltigerKoerper = new List<string>();
            foreach (var slug in boards)
            {
                gueltigerKoerper.Add(AlsAgent.Abdruck(await weg(slug, AlsAgent.GueltigerKoerper, null, "lauf 7")));
            }

            Assert.That(gueltigerKoerper.Distinct().ToList(), Has.Count.EqualTo(1), $"A5 {name}: ein ungültiger Kopf ist für jedes Board 400 instanz.ungueltig");
            Assert.That(gueltigerKoerper[0], Does.StartWith("400|{\"fehler\":\"instanz.ungueltig\"}|"));
        }

        Assert.That(await fall.ZugzustandAsync(), Is.EqualTo(vorher), "keine Abweisung schreibt");
        Assert.That((await wege[0].Weg(boards[0], AlsAgent.GueltigerKoerper, null, Gueltig)).Status, Is.EqualTo(200), "Positivkontrolle");
    }

    [Test]
    public async Task A8_Kopfvarianten_roh_ueber_HTTP_1_1_und_ueber_HTTP_2_sind_nie_200_und_nie_500_und_der_Kopf_wird_nie_gefaltet()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var vorher = await fall.ZugzustandAsync();
        var roh = new (string Name, string[] Zeilen)[]
        {
            ("leer", ["X-KanbanE-Instanz: "]), ("65 Zeichen", [$"X-KanbanE-Instanz: {new string('a', 65)}"]), ("9000 Zeichen", [$"X-KanbanE-Instanz: {new string('a', 9000)}"]),
            ("zweimal gleich", ["X-KanbanE-Instanz: lauf-7", "X-KanbanE-Instanz: lauf-7"]), ("erste leer", ["X-KanbanE-Instanz: ", "X-KanbanE-Instanz: lauf-7"]),
            ("Komma", ["X-KanbanE-Instanz: lauf-7, lauf-8"]), ("Leerraum", ["X-KanbanE-Instanz: lauf 7"]), ("Tab", ["X-KanbanE-Instanz: lauf\t7"]),
            ("Prozent", ["X-KanbanE-Instanz: lauf%2D7"]), ("Plus", ["X-KanbanE-Instanz: lauf+7"]), ("Doppelpunkt", ["X-KanbanE-Instanz: lauf:7"]),
            ("kyrillisches а", ["X-KanbanE-Instanz: lаuf-7"]), ("Vollbreitenziffer", ["X-KanbanE-Instanz: lauf-７"]), ("langes s", ["X-KanbanE-Instanz: ſauf-7"]),
            ("Umlaut", ["X-KanbanE-Instanz: läuft"]), ("Nullbreit", ["X-KanbanE-Instanz: lauf-7​"])
        };

        foreach (var (name, zeilen) in roh)
        {
            var (status, inhalt) = await fall.RohZieheAsync(zeilen, AlsAgent.GueltigerKoerper);

            Assert.That(status, Is.EqualTo(400), $"A8 HTTP/1.1 {name}: {inhalt}");
            Assert.That(inhalt, Is.EqualTo("{\"fehler\":\"instanz.ungueltig\"}"), $"A8 HTTP/1.1 {name}");
        }

        // Nicht-ASCII geht über HTTP/2 mit HttpClient nicht hinaus (der Client lehnt es ab); die Unicode-Zeilen deckt die Probe über HTTP/1.1 ab.
        var ueberHttp2 = new[] { "", new string('a', 65), "lauf 7", "lauf%2D7", "lauf+7", "lauf:7", "lauf-7, lauf-8" };
        foreach (var wert in ueberHttp2)
        {
            var antwort = await fall.Keys.RufeAsync("POST", fall.ZiehPfad, fall.Factory, inhalt: AlsAgent.GueltigerKoerper, zusatzkoepfe: AlsAgent.Koepfe("entw", wert), http2: true);

            Assert.That(antwort.Status, Is.EqualTo(400), $"A8 HTTP/2 „{wert}“: {antwort.Inhalt}");
            Assert.That(antwort.Inhalt, Is.EqualTo("{\"fehler\":\"instanz.ungueltig\"}"), $"A8 HTTP/2 „{wert}“");
        }

        Assert.That(await fall.ZugzustandAsync(), Is.EqualTo(vorher));
        var kontrolle = await fall.Keys.RufeAsync("POST", fall.ZiehPfad, fall.Factory, inhalt: AlsAgent.GueltigerKoerper, zusatzkoepfe: AlsAgent.Koepfe("entw", Gueltig), http2: true);
        Assert.That(kontrolle.Status, Is.EqualTo(200), "Positivkontrolle über HTTP/2: " + kontrolle.Inhalt);
    }

    [Test]
    public async Task A9_Die_Kennung_kommt_nur_aus_dem_Kopf_Query_Cookie_Koerper_und_aehnliche_Koepfe_zaehlen_nicht()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var vorher = await fall.ZugzustandAsync();
        var kopfIstNichtDerRichtige = new[] { "X-KanbanE-Instance: lauf-7", "X-KanbanE-Instanz-: lauf-7", "Instanz: lauf-7", "X-Instanz: lauf-7" };

        foreach (var kopf in kopfIstNichtDerRichtige)
        {
            var (status, inhalt) = await fall.RohZieheAsync([kopf], AlsAgent.GueltigerKoerper);
            Assert.That((status, inhalt), Is.EqualTo((400, "{\"fehler\":\"instanz.fehlt\"}")), kopf);
        }

        var mitQuery = await fall.Keys.RufeAsync("POST", fall.ZiehPfad + "?instanz=lauf-7", fall.Factory, inhalt: AlsAgent.GueltigerKoerper, zusatzkoepfe: AlsAgent.Koepfe("entw"));
        AlsAgent.PruefeAbgewiesen(mitQuery, 400, "instanz.fehlt", "Query");
        var mitCookie = await fall.RohZieheAsync(["Cookie: instanz=lauf-7"], AlsAgent.GueltigerKoerper);
        Assert.That(mitCookie, Is.EqualTo((400, "{\"fehler\":\"instanz.fehlt\"}")), "Cookie");
        var imKoerper = await fall.Keys.RufeAsync("POST", fall.ZiehPfad, fall.Factory, inhalt: """{"von":"Zu erledigen","instanz":"lauf-7"}""", zusatzkoepfe: AlsAgent.Koepfe("entw"));
        AlsAgent.PruefeAbgewiesen(imKoerper, 400, "instanz.fehlt", "Körperfeld instanz wird nie gelesen");

        Assert.That(await fall.ZugzustandAsync(), Is.EqualTo(vorher), "nichts reserviert");
        Assert.That((await fall.ZieheVonAsync(fall.Factory, "entw", AlsAgent.ErsteSpalte, Gueltig)).Status, Is.EqualTo(200), "Positivkontrolle");
    }

    [Test]
    public async Task B14_E7_Zeit_Person_und_Board_von_aussen_haben_keine_Wirkung_und_zeitpunkt_im_Koerper_ist_400()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var karte = await fall.NeueAufgabeAsync();
        var vorher = await fall.ZugzustandAsync();

        var imKoerper = await fall.ZieheAsync(fall.Factory, "entw", """{"von":"Zu erledigen","zeitpunkt":"2026-01-01T00:00:00Z"}""", Gueltig);
        AlsAgent.PruefeAbgewiesen(imKoerper, 400, "anfrage.ungueltig", "B14 zeitpunkt im Körper");
        Assert.That(await fall.ZugzustandAsync(), Is.EqualTo(vorher));

        var zukunft = DateTimeOffset.UtcNow.AddDays(3).ToString("R");
        var antwort = await fall.RohZieheAsync([$"Date: {zukunft}", "X-KanbanE-Zeit: 2026-01-01T00:00:00Z", "X-KanbanE-Instanz: lauf-7", "X-KanbanE-Person: rev", "X-KanbanE-Board: personal"], AlsAgent.GueltigerKoerper,
            fall.ZiehPfad + "?zeitpunkt=2026-01-01T00:00:00Z&jetzt=2026-01-01&wer=rev&board=personal");
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);

        var beginn = DateTimeOffset.Parse(JsonDocument.Parse(antwort.Inhalt).RootElement.GetProperty("reservierung").GetProperty("beginn").GetString()!, System.Globalization.CultureInfo.InvariantCulture);
        Assert.That(beginn, Is.EqualTo(DateTimeOffset.UtcNow).Within(TimeSpan.FromMinutes(5)), "der Beginn ist die Uhr des Servers");
        var historieZeit = await fall.LiesTextAsync($"SELECT MAX(DATEDIFF(MINUTE, Zeitpunkt, SYSDATETIMEOFFSET())) FROM dbo.AufgabeEreignis WHERE AufgabeId = '{karte}' AND Art = N'aufgabe.reserviert'");
        Assert.That(int.Parse(historieZeit, System.Globalization.CultureInfo.InvariantCulture), Is.LessThan(5), "die Historie trägt die Uhr des Servers");
        Assert.That(await fall.LiesTextAsync($"SELECT p.Kuerzel FROM dbo.AufgabeZustaendige z JOIN dbo.Person p ON p.Id = z.PersonId WHERE z.AufgabeId = '{karte}'"), Is.EqualTo("entw"), "die Person kommt nur aus dem Wer-Kopf");
    }

    [Test]
    public async Task C4_Ein_anderer_Agent_als_Wer_aendert_Sicht_und_Recht_nicht_und_die_Historie_nennt_den_Benutzer_des_Keys()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var karte = await fall.NeueAufgabeAsync();
        var vorher = await fall.ZugzustandAsync();

        foreach (var wer in new[] { "entw", "alt", "pk" })
        {
            AlsAgent.PruefeAbgewiesen(await fall.ZieheAufPfadAsync($"/api/boards/{fall.Keys.FremdesBoard.Slug}/ziehen", fall.Factory, wer, AlsAgent.GueltigerKoerper, Gueltig), 404, "board.nicht-gefunden",
                $"C4 Wer {wer}: Sicht des Key-Eigentümers");
        }

        Assert.That(await fall.ZugzustandAsync(), Is.EqualTo(vorher));
        var antwort = await fall.ZieheVonAsync(fall.Factory, "pk", AlsAgent.ErsteSpalte, Gueltig);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        var miId = await fall.BenutzerIdAsync("mi");
        var aufgabe = AlsAgent.AufgabeAus(antwort);
        Assert.That(await fall.LiesTextAsync($"SELECT p.Kuerzel FROM dbo.AufgabeZustaendige z JOIN dbo.Person p ON p.Id = z.PersonId WHERE z.AufgabeId = '{aufgabe}'"), Is.EqualTo("pk"));
        Assert.That(await fall.LiesTextAsync($"""
            SELECT CONCAT(e.BenutzerId, '|', p.Kuerzel)
              FROM dbo.AufgabeEreignis e
              JOIN dbo.Person p ON p.Id = e.PersonId
             WHERE e.AufgabeId = '{aufgabe}' AND e.Art = N'aufgabe.zustaendige'
            """), Is.EqualTo($"{miId}|pk"), "die Historie trägt den Benutzer des Keys (mi) und die handelnde Person (pk)");
        Assert.That(karte, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public async Task C5_Wer_ist_der_Anmeldeweg_Menschen_stillgelegte_und_ungueltige_Personen_sind_fuer_jedes_Board_gleich_abgewiesen_wie_am_Bestand()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var vorher = await fall.ZugzustandAsync();
        var koepfe = new (string Name, string[] Zeilen)[]
        {
            ("Mensch jb", ["X-KanbanE-Wer: jb"]), ("Mensch sa", ["X-KanbanE-Wer: sa"]), ("Mensch lb ohne Benutzer", ["X-KanbanE-Wer: lb"]), ("stillgelegt zz", ["X-KanbanE-Wer: zz"]),
            ("ENTW", ["X-KanbanE-Wer: ENTW"]), ("leer", ["X-KanbanE-Wer: "]), ("doppelt", ["X-KanbanE-Wer: entw", "X-KanbanE-Wer: alt"])
        };

        foreach (var (name, zeilen) in koepfe)
        {
            var orakel = await fall.Keys.Instanz.SendeRohMitMethodeAsync("GET", "/api/wer", [$"Authorization: {fall.Factory}", .. zeilen], null);
            Assert.That(orakel.Status, Is.Not.EqualTo(200), $"{name}: der Anmeldeweg weist selbst ab (Positivkontrolle)");
            var abdruecke = new List<(int, string)>();
            foreach (var slug in new[] { fall.Keys.Entwicklung.Slug, fall.Keys.FremdesBoard.Slug, "gibtesnicht" })
            {
                List<string> zeilenOhneStandardWer = [$"Authorization: {fall.Factory}", "Content-Type: application/json", "X-KanbanE-Instanz: lauf-7", .. zeilen];
                var antwort = await fall.Keys.Instanz.SendeRohMitMethodeAsync("POST", $"/api/boards/{slug}/ziehen", zeilenOhneStandardWer, AlsAgent.GueltigerKoerper, kopfAlsUtf8: true);
                abdruecke.Add((antwort.Status, System.Text.Encoding.UTF8.GetString(antwort.Koerper)));
            }

            Assert.That(abdruecke.Distinct().ToList(), Has.Count.EqualTo(1), $"{name}: für jedes Board dieselbe Antwort");
            Assert.That(abdruecke[0].Item1, Is.EqualTo(orakel.Status), $"{name}: wie der Anmeldeweg");
            Assert.That(abdruecke[0].Item1, Is.AnyOf(400, 403), name);
        }

        Assert.That(await fall.ZugzustandAsync(), Is.EqualTo(vorher), "nie zuständig, nie reserviert, nie bewegt");
    }

    [Test]
    public async Task C6_Ein_Mensch_mit_Sitzung_ist_selbst_zustaendig_und_kein_Key_mit_gleicher_Kennung_uebernimmt_seine_Karte()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var sitzung = await fall.ZugMitSitzungAsync();
        await fall.NeueAufgabeAsync();
        var karte = AlsAgent.AufgabeAus(await sitzung(fall.Keys.Entwicklung.Slug, AlsAgent.GueltigerKoerper, null, Gueltig));
        var zeile = await fall.LiesTextAsync($"SELECT CONCAT(BenutzerId, '|', PersonId, '|', Instanz, '|', Beginn) FROM dbo.AufgabeReservierung WHERE AufgabeId = '{karte}'");
        Assert.That(await fall.LiesTextAsync($"SELECT p.Kuerzel FROM dbo.AufgabeZustaendige z JOIN dbo.Person p ON p.Id = z.PersonId WHERE z.AufgabeId = '{karte}'"), Is.EqualTo("mi"));

        var anderer = await fall.ZieheVonAsync(fall.Keys.Admin, "pk", "In Arbeit", Gueltig);
        var wiederSitzung = await sitzung(fall.Keys.Entwicklung.Slug, AlsAgent.KoerperMit("In Arbeit"), null, Gueltig);

        Assert.That(anderer.Status, Is.EqualTo(204), "C6: (admin, lauf-7) ist nicht (mi, lauf-7)");
        Assert.That(wiederSitzung.Status, Is.EqualTo(200), "die eigene Karte der Sitzung wird verlängert");
        Assert.That(AlsAgent.AufgabeAus(wiederSitzung), Is.EqualTo(karte));
        Assert.That(await fall.LiesTextAsync($"SELECT CONCAT(BenutzerId, '|', PersonId, '|', Instanz) FROM dbo.AufgabeReservierung WHERE AufgabeId = '{karte}'"), Is.EqualTo(string.Join('|', zeile.Split('|').Take(3))));
        Assert.That(await fall.LiesTextAsync($"SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE AufgabeId = '{karte}' AND Art = N'aufgabe.reserviert'"), Is.EqualTo("1"), "verlängert, kein neuer Eintrag");

        var mitWer = await fall.Keys.RufeAsync("POST", fall.ZiehPfad, cookie: await fall.SitzungVonMiAsync(), inhalt: AlsAgent.GueltigerKoerper, zusatzkoepfe: AlsAgent.Koepfe("entw", "lauf-8"));
        Assert.That(mitWer.Status, Is.EqualTo(200), mitWer.Inhalt);
        Assert.That(await fall.LiesTextAsync($"SELECT p.Kuerzel FROM dbo.AufgabeZustaendige z JOIN dbo.Person p ON p.Id = z.PersonId WHERE z.AufgabeId = '{AlsAgent.AufgabeAus(mitWer)}'"), Is.EqualTo("mi"),
            "die Sitzung ignoriert den Wer-Kopf: die Person ist der Benutzer selbst");
    }

    [Test]
    public async Task C8_Nach_dem_Widerruf_des_Keys_ist_der_Zug_401_das_Schloss_bleibt_und_ein_Mensch_loest_es()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var karte = AlsAgent.AufgabeAus(await fall.ZieheVonAsync(fall.Factory, "entw", AlsAgent.ErsteSpalte, Gueltig));
        var zeile = await fall.LiesTextAsync($"SELECT CONCAT(BenutzerId, '|', PersonId, '|', Instanz, '|', Beginn) FROM dbo.AufgabeReservierung WHERE AufgabeId = '{karte}'");
        var mi = await fall.SitzungVonMiAsync();
        var keyId = await fall.LiesTextAsync("SELECT TOP 1 KeyId FROM dbo.ApiKey WHERE Name = N'factory'");

        var widerruf = await new ApiKeyApi(fall.Keys.Instanz).WiderrufeAsync(keyId, cookie: mi);
        Assert.That(widerruf.Status, Is.EqualTo(204), widerruf.Inhalt);
        var nachWiderruf = await fall.ZieheVonAsync(fall.Factory, "entw", AlsAgent.ErsteSpalte, Gueltig);

        AlsAgent.PruefeAbgewiesen(nachWiderruf, 401, "anmeldung.erforderlich", "C8 alter Key");
        Assert.That(await fall.LiesTextAsync($"SELECT CONCAT(BenutzerId, '|', PersonId, '|', Instanz, '|', Beginn) FROM dbo.AufgabeReservierung WHERE AufgabeId = '{karte}'"), Is.EqualTo(zeile),
            "das Schloss bleibt bis zum Ablauf");
        Assert.That((await fall.GibFreiAlsMenschAsync(karte, mi)).Status, Is.EqualTo(204), "ein Mensch mit bearbeiten löst es");
        Assert.That(await fall.ZeilenAsync(karte), Is.Zero);
    }

    [Test]
    public async Task I1_Der_Superadmin_zieht_ohne_Recht_per_Durchgriff_aber_nie_ohne_Kopf_und_nie_auf_geloeschten_Boards()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.LegeBoardMitStufeVonMiAnAsync("Altakte", 2);
        await fall.LiesTextAsync("UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Slug = N'altakte'; SELECT 0");
        var saId = await fall.LiesTextAsync("SELECT TOP 1 Id FROM dbo.Benutzer WHERE IstSuperadmin = 1");
        var saKuerzel = await fall.LiesTextAsync("SELECT TOP 1 p.Kuerzel FROM dbo.Benutzer b JOIN dbo.Person p ON p.Id = b.PersonId WHERE b.IstSuperadmin = 1");
        var rechteVorher = await fall.LiesTextAsync($"SELECT COUNT(*) FROM dbo.BoardRecht WHERE BenutzerId = {saId}");
        var mitKey = (string slug, string? koerper, params string[] instanzen) =>
            fall.Keys.RufeAsync("POST", $"/api/boards/{slug}/ziehen", fall.Keys.Admin, inhalt: koerper, zusatzkoepfe: AlsAgent.Koepfe(null, instanzen));
        var mitSitzung = (string slug, string? koerper, params string[] instanzen) =>
            fall.Keys.RufeAsync("POST", $"/api/boards/{slug}/ziehen", cookie: fall.Keys.Superadmin, inhalt: koerper, zusatzkoepfe: AlsAgent.Koepfe(null, instanzen));

        AlsAgent.PruefeAbgewiesen(await mitKey(fall.Keys.Entwicklung.Slug, AlsAgent.GueltigerKoerper), 400, "instanz.fehlt", "I1 Key: der Durchgriff umgeht die Kopfpflicht nicht");
        AlsAgent.PruefeAbgewiesen(await mitSitzung(fall.Keys.Entwicklung.Slug, AlsAgent.GueltigerKoerper), 400, "instanz.fehlt", "I1 Sitzung");
        AlsAgent.PruefeAbgewiesen(await mitKey("altakte", AlsAgent.GueltigerKoerper, "lauf-1"), 404, "board.nicht-gefunden", "A11 gelöscht");
        var ersterZug = await mitKey(fall.Keys.Entwicklung.Slug, AlsAgent.GueltigerKoerper, "lauf-1");
        var zweiterZug = await mitSitzung(fall.Keys.Entwicklung.Slug, AlsAgent.GueltigerKoerper, "lauf-2");

        Assert.That(ersterZug.Status, Is.EqualTo(200), ersterZug.Inhalt);
        Assert.That(zweiterZug.Status, Is.AnyOf(200, 204), zweiterZug.Inhalt);
        Assert.That(JsonDocument.Parse(ersterZug.Inhalt).RootElement.GetProperty("reservierung").GetProperty("person").GetProperty("kuerzel").GetString(), Is.EqualTo(saKuerzel));
        Assert.That(await fall.LiesTextAsync($"SELECT COUNT(*) FROM dbo.BoardRecht WHERE BenutzerId = {saId}"), Is.EqualTo(rechteVorher), "der Zug legt keine Rechtezeile an");
    }

    [Test]
    public async Task I2_I3_Passwortpflicht_sperrt_den_Weg_fuer_jedes_Board_gleich_und_eine_fremde_Herkunft_mit_Sitzung_zieht_nichts()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var vorher = await fall.ZugzustandAsync();
        var abdruecke = new List<string>();
        foreach (var slug in new[] { fall.Keys.Entwicklung.Slug, fall.Keys.FremdesBoard.Slug, "gibtesnicht" })
        {
            abdruecke.Add(AlsAgent.Abdruck(await fall.Keys.RufeAsync("POST", $"/api/boards/{slug}/ziehen", fall.Keys.Pflicht, inhalt: AlsAgent.GueltigerKoerper, zusatzkoepfe: AlsAgent.Koepfe(null, Gueltig))));
        }

        Assert.That(abdruecke.Distinct().ToList(), Has.Count.EqualTo(1), "I2: für jedes Board dieselbe Antwort");
        Assert.That(abdruecke[0], Does.StartWith("403|{\"fehler\":\"passwort.wechsel-erforderlich\"}|"));
        var mi = await fall.SitzungVonMiAsync();
        var fremd = await fall.Keys.RufeAsync("POST", fall.ZiehPfad, cookie: mi, inhalt: AlsAgent.GueltigerKoerper, herkunft: "https://evil.example", zusatzkoepfe: AlsAgent.Koepfe(null, Gueltig));
        Assert.That(fremd.Status, Is.EqualTo(403), fremd.Inhalt);
        Assert.That(fremd.Inhalt, Does.Contain("herkunft.unzulaessig"));
        Assert.That(await fall.ZugzustandAsync(), Is.EqualTo(vorher), "I3 nichts gezogen");

        var ohneHerkunft = await fall.Keys.RufeAsync("POST", fall.ZiehPfad, cookie: mi, inhalt: AlsAgent.GueltigerKoerper, zusatzkoepfe: AlsAgent.Koepfe(null, Gueltig));
        var eigeneHerkunft = await fall.Keys.RufeAsync("POST", fall.ZiehPfad, cookie: mi, inhalt: AlsAgent.GueltigerKoerper, herkunft: fall.Keys.Instanz.Adresse.TrimEnd('/'),
            zusatzkoepfe: AlsAgent.Koepfe(null, Gueltig));
        Assert.That(ohneHerkunft.Status, Is.AnyOf(200, 204), "ohne Origin normal: " + ohneHerkunft.Inhalt);
        Assert.That(eigeneHerkunft.Status, Is.AnyOf(200, 204), "eigener Origin normal: " + eigeneHerkunft.Inhalt);
    }

    [Test]
    public async Task F6_F10_Antworten_ohne_Echo_mit_genau_den_erlaubten_Feldern_und_den_Koepfen_des_Bestands()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.NeueAufgabeAsync();
        var gezogen = await fall.ZieheVonAsync(fall.Factory, "entw", AlsAgent.ErsteSpalte, Gueltig);
        Assert.That(gezogen.Status, Is.EqualTo(200), gezogen.Inhalt);
        using var dokument = JsonDocument.Parse(gezogen.Inhalt);
        var wurzel = dokument.RootElement;
        Assert.That(wurzel.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "aufgabe", "von", "nach", "reservierung" }));
        Assert.That(wurzel.GetProperty("von").EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "id", "name" }));
        Assert.That(wurzel.GetProperty("nach").EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "id", "name" }));
        Assert.That(wurzel.GetProperty("reservierung").EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "person", "instanz", "beginn", "laeuftAb" }));
        Assert.That(wurzel.GetProperty("reservierung").GetProperty("person").EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "kuerzel", "name" }));
        Assert.That(gezogen.Inhalt, Does.Not.Contain("factory").And.Not.Contain("anmeldename").And.Not.Contain("benutzerId").And.Not.Contain("personId").And.Not.Contain("Personal"));

        var leer = await fall.ZieheVonAsync(fall.Factory, "entw", "In Arbeit", "lauf-9");
        var abweisung = await fall.ZieheVonAsync(fall.Factory, "entw", "Gibt es nicht", Gueltig);
        var unbekannt = await fall.ZieheAufPfadAsync("/api/boards/gibtesnicht/ziehen", fall.Factory, "entw", AlsAgent.GueltigerKoerper, Gueltig);

        Assert.That(leer.Status, Is.EqualTo(204));
        Assert.That(leer.Koerperbytes.Length, Is.Zero, "204 hat keinen Körper");
        Assert.That(leer.Kopfzeilen.Any(zeile => zeile.StartsWith("content-type", StringComparison.OrdinalIgnoreCase)), Is.False, "und keinen Inhaltstyp: kein Hinweis, warum nichts frei ist");
        Assert.That(abweisung.Inhalt, Is.EqualTo("{\"fehler\":\"spalte.ungueltig\"}"), "kein Echo des Spaltennamens");
        foreach (var antwort in new[] { gezogen, leer, abweisung, unbekannt })
        {
            Assert.That(antwort.Kopfzeilen.Any(zeile => zeile.StartsWith("x-content-type-options", StringComparison.OrdinalIgnoreCase) && zeile.Contains("nosniff")), Is.True, $"{antwort.Status}: nosniff");
            Assert.That(antwort.Kopfzeilen.Any(zeile => zeile.StartsWith("cache-control", StringComparison.OrdinalIgnoreCase) && zeile.Contains("no-store")), Is.True, $"{antwort.Status}: no-store");
        }

        foreach (var antwort in new[] { gezogen, abweisung, unbekannt })
        {
            Assert.That(antwort.Kopfzeilen.Any(zeile => zeile.StartsWith("content-type: application/json; charset=utf-8", StringComparison.OrdinalIgnoreCase)), Is.True, $"{antwort.Status}: Inhaltstyp");
        }
    }
}
