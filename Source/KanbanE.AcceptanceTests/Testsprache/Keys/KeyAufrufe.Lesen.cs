using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

internal sealed partial class KeyAufrufe
{
    private const string FremdeKarte = "00000000-0000-4000-8000-000000000031";

    public static IReadOnlyList<string> Lesewege(Ziel ziel) =>
    [
        "/api/boards", $"/api/boards/{ziel.Slug}", $"/api/boards/{ziel.Slug}/spalten/{ziel.Spalte}/karten", $"/api/boards/{ziel.Slug}/info",
        $"/api/aufgaben/{ziel.Aufgabe}", $"/api/aufgaben/{ziel.Aufgabe}/kommentare"
    ];

    // K1, A1: jeder der 6 Lesewege antwortet mit dem Key wie mit der Sitzung von mi — auf „Entwicklung“ und auf „Personal“.
    public async Task DannLiestDerKeyWieDieSitzungVonMiAsync()
    {
        var mi = await MiAsync();
        var vorher = await ZustandAsync();
        foreach (var pfad in Lesewege(Entwicklung))
        {
            var mitKey = await RufeAsync("GET", pfad, Factory);
            var mitSitzung = await RufeAsync("GET", pfad, cookie: mi);
            Assert.That(mitSitzung.Status, Is.EqualTo(200), pfad + " " + mitSitzung.Inhalt);
            PruefeGleich(mitKey, mitSitzung, pfad);
            Assert.That(mitKey.GesetzteCookies, Is.Empty, pfad);
        }

        var titel = (await SichtbareBoardsAsync(Factory, null)).Select(board => board.Titel).ToArray();
        Assert.That(titel, Is.EqualTo(new[] { "Entwicklung" }), "K1: genau das Board, das mi sieht");
        Assert.That((await RufeAsync("POST", "/api/boards/entwicklung/benutzt", cookie: mi)).Status, Is.EqualTo(204));
        var ohneSuche = await RufeAsync("GET", "/api/boards", Factory);
        PruefeGleich(ohneSuche, await RufeAsync("GET", "/api/boards", cookie: mi), "die zuletzt benutzten Boards");
        Assert.That(ohneSuche.Inhalt, Does.Contain("Entwicklung").And.Not.Contain("Personal"));
        foreach (var pfad in Lesewege(FremdesBoard).Skip(1))
        {
            var mitKey = await RufeAsync("GET", pfad, Factory);
            var mitSitzung = await RufeAsync("GET", pfad, cookie: mi);
            Assert.That(mitSitzung.Status, Is.EqualTo(404), pfad);
            PruefeGleich(mitKey, mitSitzung, pfad);
        }

        var erfunden = await RufeAsync("GET", "/api/boards/gibt-es-nicht", Factory);
        var fremd = await RufeAsync("GET", "/api/boards/personal", Factory);
        Assert.That(fremd.Inhalt, Is.EqualTo(erfunden.Inhalt), "A1: „fremd“ und „unbekannt“ sind dieselben Bytes");
        var fremdeAufgabe = await RufeAsync("GET", $"/api/aufgaben/{FremdesBoard.Aufgabe}", Factory);
        var erfundeneAufgabe = await RufeAsync("GET", $"/api/aufgaben/{FremdeKarte}", Factory);
        Assert.That(fremdeAufgabe.Inhalt, Is.EqualTo(erfundeneAufgabe.Inhalt));
        Assert.That(await ZustandAsync(), Is.EqualTo(vorher), "Lesen ändert nichts und legt keine Sitzung an");
    }

    // K4: der Key des Superadmin sieht alle Boards (Rechte des Eigentümers, nicht weniger), liest die Personenliste aber nie mit dem Feld „anmeldung“.
    public async Task DannSiehtDerKeyDesSuperadminWieDerSuperadminAsync()
    {
        var mitKey = (await SichtbareBoardsAsync(Admin, null)).Select(board => board.Titel).Order().ToArray();
        var mitSitzung = (await SichtbareBoardsAsync(null, Superadmin)).Select(board => board.Titel).Order().ToArray();
        Assert.That(mitKey, Is.EqualTo(new[] { "Entwicklung", "Personal" }));
        Assert.That(mitKey, Is.EqualTo(mitSitzung));
        var personen = await RufeAsync("GET", "/api/personen", Admin);
        var suche = await RufeAsync("GET", "/api/personen-suche?q=mi", Admin);
        Assert.That(personen.Status, Is.EqualTo(200));
        Assert.That(personen.Inhalt, Does.Not.Contain("anmeldung").IgnoreCase, "A8: Anmeldenamen sind Zugangsdaten, nur mit Sitzung");
        Assert.That(suche.Inhalt, Does.Not.Contain("anmeldung").IgnoreCase);
        var mitSitzungListe = await RufeAsync("GET", "/api/personen", cookie: Superadmin);
        Assert.That(mitSitzungListe.Inhalt, Does.Contain("anmeldung"), "Positivkontrolle: mit Sitzung steht das Feld da");
        var benutzer = await RufeAsync("GET", "/api/benutzer", Admin);
        ApiKeyApi.PruefeAbgewiesen(benutzer, 403, Sitzungskopf);
    }

    // B8: kein Mischen von Cookie und Key.
    public async Task DannMischtKeinCookieDenKeyAsync()
    {
        var mi = await MiAsync();
        var sa = Superadmin;
        var rechteVonMi = await RufeAsync("GET", "/api/boards/personal", Factory, sa);
        Assert.That((rechteVonMi.Status, Fehlercode(rechteVonMi)), Is.EqualTo((404, "board.nicht-gefunden")), "B8c: Rechte von mi, nicht die des stärkeren Cookies");
        var listeMitMischung = (await SichtbareBoardsAsync(Factory, sa)).Select(board => board.Titel).ToArray();
        Assert.That(listeMitMischung, Is.EqualTo(new[] { "Entwicklung" }));
        var kaputterKey = Factory[..^1] + (Factory[^1] == 'A' ? "B" : "A");
        var ohneRueckfall = await RufeAsync("GET", "/api/boards", kaputterKey, mi);
        Assert.That(ohneRueckfall.Status, Is.EqualTo(401), "B8d: falscher Key fällt nie aufs Cookie zurück");
        var leer = await Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/boards", Cookie: mi, Autorisierung: ""));
        Assert.That(leer.Status, Is.EqualTo(401), "B8e: leere Authorization zählt als Ausweis ohne Wert");
        var vorher = await ZustandAsync();
        var sitzungsweg = await RufeAsync("GET", "/api/boards/entwicklung/rechte", Factory, sa);
        ApiKeyApi.PruefeAbgewiesen(sitzungsweg, 403, Sitzungskopf);
        var selbstBefoerderung = await RufeAsync("PUT", "/api/boards/entwicklung/rechte/mi", Factory, sa, "{\"stufe\":\"administrator\"}");
        ApiKeyApi.PruefeAbgewiesen(selbstBefoerderung, 403, "recht.fehlt");
        Assert.That(await ZustandAsync(), Is.EqualTo(vorher), "Das Cookie des Superadmin gibt mi keine höheren Rechte");
    }

    // K4, A6, K12: ein Entzug wirkt beim nächsten Aufruf, die Rückgabe auch; ein Stufenwechsel schlägt auf das Schreiben durch.
    public async Task DannWirktEinEntzugBeimNaechstenAufrufAsync()
    {
        var mi = await MiAsync();
        var pfad = "/api/boards/entwicklung";
        Assert.That((await RufeAsync("GET", pfad, Factory)).Status, Is.EqualTo(200));
        await EntzieheMiDasRechtAufEntwicklungAsync();
        var mitKey = await RufeAsync("GET", pfad, Factory);
        var mitSitzung = await RufeAsync("GET", pfad, cookie: mi);
        Assert.That((mitKey.Status, Fehlercode(mitKey)), Is.EqualTo((404, "board.nicht-gefunden")));
        PruefeGleich(mitKey, mitSitzung, "nach dem Entzug");
        Assert.That(await SichtbareBoardsAsync(Factory, null), Is.Empty);
        await GibMiDasRechtAufEntwicklungZurueckAsync();
        Assert.That((await RufeAsync("GET", pfad, Factory)).Status, Is.EqualTo(200), "die Rückgabe wirkt beim nächsten Aufruf");
        Assert.That((await RufeAsync("GET", pfad, Admin)).Status, Is.EqualTo(200));
    }

    // K8, Abnahme #28: ein Agent ohne Vorwissen liest nur GET /api/endpunkte und ruft damit GET /api/wer; Kopfzeile, Form und Weg stammen aus „ausweis“.
    public async Task DannRuftEinAgentOhneVorwissenNachDerBeschreibungWerAufAsync()
    {
        var beschreibung = await RufeAsync("GET", "/api/endpunkte");
        Assert.That(beschreibung.Status, Is.EqualTo(200));
        using var dokument = JsonDocument.Parse(beschreibung.Inhalt);
        var ausweis = dokument.RootElement.GetProperty("ausweis");
        var kopf = ausweis.GetProperty("kopf").GetString()!;
        var form = ausweis.GetProperty("form").GetString()!;
        var beispiel = ausweis.GetProperty("beispiel").GetString()!.Split(' ');
        var wert = form.Replace("kbe_<43 Zeichen>", Schluessel(Factory), StringComparison.Ordinal);
        var antwort = await RufeAsync(beispiel[0], beispiel[1], zusatzkoepfe: [new KeyValuePair<string, string>(kopf, wert)]);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var wer = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(wer.RootElement.GetProperty("anmeldename").GetString(), Is.EqualTo("mi"));
        Assert.That(wer.RootElement.GetProperty("zugang").GetString(), Is.EqualTo("key"));
    }

    // K2, C1, C2: jeder der 6 Lesewege antwortet auf jeden falschen Ausweis gleich — 401, Körper, Kopfzeilen, Schema.
    public async Task DannAntwortetJederLesewegAufFalscheAusweiseGleichAsync()
    {
        var faelle = await FalscheAusweiseAsync();
        foreach (var pfad in Lesewege(Entwicklung))
        {
            var referenz = await RufeAsync("GET", pfad);
            PruefeAusweis401(referenz, pfad + " ohne Ausweis");
            foreach (var (bearer, cookie) in faelle)
            {
                var antwort = await RufeAsync("GET", pfad, bearer, cookie);
                PruefeAusweis401(antwort, $"{pfad} mit {bearer} / {cookie}");
                PruefeGleich(antwort, referenz, $"{pfad} mit {bearer} / {cookie}");
            }
        }
    }

    // Alle Weisen, falsch oder gar nicht auszuweisen: je (Kopf `Authorization`, Cookie).
    public async Task<(string? Bearer, string? Cookie)[]> FalscheAusweiseAsync()
    {
        var gueltig = Schluessel(Factory);
        var kaputt = gueltig[..^1] + (gueltig[^1] == 'A' ? "B" : "A");
        var mi = await MiAsync();
        var sitzungswert = mi[(mi.IndexOf('=') + 1)..];
        var erfunden = $"Bearer {kaputt}";
        return
        [
            (null, null), ("Basic " + gueltig, null), ("Bearer abc", null), (erfunden, null), (erfunden, "__Host-kanbanE-sitzung=abgelaufen"),
            ($"Bearer {gueltig[..^1]}", null), ($"Bearer {gueltig}x", null), ($"Bearer {"KBE_" + gueltig[4..]}", null), ($"Bearer {gueltig[4..]}", null),
            ("Bearer", null), ("Bearer ", null), ($"Bearer  {gueltig}", null), ($"Bearer\t{gueltig}", null), ($"Bearer {sitzungswert}", null),
            ($"Token {gueltig}", null), (erfunden, mi)
        ];
    }

    // K16: Schema ohne Rücksicht auf Groß-/Kleinschreibung; zwei Leerzeichen oder Tabulator sind keine gültige Form.
    public async Task DannGiltDasSchemaOhneRuecksichtAufGrossUndKleinAsync()
    {
        var gueltig = Schluessel(Factory);
        var referenz = await RufeAsync("GET", "/api/boards", Factory);
        Assert.That(referenz.Status, Is.EqualTo(200));
        foreach (var schema in new[] { "bearer", "BEARER", "BeArEr" })
        {
            PruefeGleich(await RufeAsync("GET", "/api/boards", $"{schema} {gueltig}"), referenz, schema);
        }

        foreach (var kopf in new[] { $"Bearer  {gueltig}", $"Bearer\t{gueltig}" })
        {
            PruefeAusweis401(await RufeAsync("GET", "/api/boards", kopf), kopf);
        }

        var unbekannt = await RufeAsync("GET", "/api/boards", "Bearer kbe_" + new string('A', 43));
        PruefeAusweis401(unbekannt, "unbekannter Key passender Form");
        Assert.That(unbekannt.Kopfzeilen.Single(zeile => zeile.StartsWith("www-authenticate", StringComparison.Ordinal)), Does.Not.Contain("error"));
    }

    // C9: ein Key unter Passwortpflicht ist an allen neuen Lesewegen 403 passwort.wechsel-erforderlich; der Zustand bleibt.
    public async Task DannGiltDiePasswortpflichtAuchFuerKeysAsync()
    {
        var wer = await RufeAsync("GET", "/api/wer", Pflicht);
        Assert.That(wer.Status, Is.EqualTo(200), "der Weg „wer bin ich“ bleibt unter der Pflicht frei");
        Assert.That(wer.Inhalt, Does.Contain("\"mussPasswortAendern\":true"));
        var vorher = await ZustandAsync();
        foreach (var pfad in Lesewege(Entwicklung))
        {
            var antwort = await RufeAsync("GET", pfad, Pflicht);
            ApiKeyApi.PruefeAbgewiesen(antwort, 403, "passwort.wechsel-erforderlich");
        }

        Assert.That(await ZustandAsync(), Is.EqualTo(vorher));
    }

    // K2: ohne Ausweis antwortet jeder Weg, der nicht anonym ist, 401 mit Körper und Kopf; die sieben immer anonymen Wege antworten nie 401. Das
    // Abmelden (DELETE /api/sitzung) gehört dazu — es prüft einen mitgesandten Ausweis aber wie einen Sitzungsweg —, die Einrichtung ist nur solange
    // sie offen ist anonym und nach der Einrichtung ein Weg mit Ausweis (401).
    public async Task DannAntwortenOhneAusweisNurDieAnonymenWegeNichtMit401Async()
    {
        var wege = Wege();
        var anonym = wege.Where(weg => weg.Text("anonym") == "immer").Select(weg => $"{weg.Text("methode")} {weg.Text("pfad")}");
        Assert.That(anonym, Is.EquivalentTo(new[]
        {
            "GET /api/openapi.json", "GET /api/endpunkte", "GET /api", "GET /api/instanz", "POST /api/sitzung", "GET /api/zertifikat",
            "DELETE /api/sitzung"
        }));
        foreach (var weg in wege.Where(weg => weg.Text("methode") != "*"))
        {
            var pfad = FalscheMethode.Beispielpfad(weg.Text("pfad")!);
            var antwort = await RufeAsync(weg.Text("methode")!, pfad);
            var istAnonym = weg.Text("anonym") == "immer";
            if (istAnonym)
            {
                var istAusweisfehler = antwort.Status == 401 && Fehlercode(antwort) == "anmeldung.erforderlich";
                Assert.That(istAusweisfehler, Is.False, $"{weg.Text("methode")} {pfad}: anonym");
                continue;
            }

            PruefeAusweis401(antwort, $"{weg.Text("methode")} {pfad}");
        }
    }

    // B10, C11: die Abweisung kommt vor dem Lesen des Körpers; ohne Ausweis nie 413/415.
    public async Task DannWeistEinFalscherAusweisVorDemKoerperAbAsync()
    {
        var gross = new string('a', 20 * 1024);
        var kaputt = Factory[..^1] + (Factory[^1] == 'A' ? "B" : "A");
        foreach (var (methode, pfad) in new[] { ("POST", "/api/boards"), ("POST", "/api/aufgaben"), ("POST", "/api/personen") })
        {
            PruefeAusweis401(await RufeAsync(methode, pfad, kaputt, inhalt: gross, typ: "text/plain"), $"{methode} {pfad} zu groß und falscher Typ");
            PruefeAusweis401(await RufeAsync(methode, pfad, inhalt: "{", typ: Json), $"{methode} {pfad} kaputt");
        }
    }

    // C6: ein Key gilt nur im Kopf; Abfrage, Cookie, andere Köpfe und Körper sind kein Ausweis, und die Abfrage ist neben dem Kopf ohne Wirkung.
    public async Task DannGiltDerKeyNurImKopfAsync()
    {
        var gueltig = Schluessel(Factory);
        var referenz = await RufeAsync("GET", "/api/boards");
        foreach (var pfad in new[] { $"/api/boards?key={gueltig}", $"/api/boards?access_token={gueltig}", $"/api/boards?api_key={gueltig}" })
        {
            PruefeGleich(await RufeAsync("GET", pfad), referenz, pfad);
        }

        PruefeGleich(await RufeAsync("GET", "/api/boards", cookie: $"__Host-kanbanE-sitzung={gueltig}"), referenz, "Cookie");
        var zusatz = new List<KeyValuePair<string, string>> { new("X-Api-Key", gueltig) };
        PruefeGleich(await RufeAsync("GET", "/api/boards", zusatzkoepfe: zusatz), referenz, "X-Api-Key");
        var fremderKey = Schluessel(Admin);
        var kopfGewinnt = await SichtbareBoardsAsync(Factory, null);
        var mitFremderAbfrage = await RufeAsync("GET", $"/api/boards?proSeite=100&key={fremderKey}", Factory);
        Assert.That(mitFremderAbfrage.Status, Is.EqualTo(200));
        Assert.That(mitFremderAbfrage.Inhalt, Does.Not.Contain("Personal"), "die Abfrage ist kein zweiter Ausweis");
        Assert.That(kopfGewinnt.Select(board => board.Titel).ToArray(), Is.EqualTo(new[] { "Entwicklung" }));
    }

    // C4, D4: zwei Authorization-Zeilen sind nie ein Ausweis; ein Browser bekommt für den Key keinen CORS-Zugang.
    public async Task DannBleibenZweiAusweiseUndFremdeOriginsOhneWirkungAsync()
    {
        var kaputt = Factory[..^1] + (Factory[^1] == 'A' ? "B" : "A");
        foreach (var (erster, zweiter) in new[] { (Factory, Factory), (Factory, kaputt), (kaputt, Factory), (Factory, Admin) })
        {
            var roh = await Instanz.SendeRohMitMethodeAsync("GET", "/api/boards", [$"Authorization: {erster}", $"Authorization: {zweiter}"], null);
            Assert.That(roh.Status, Is.EqualTo(401));
            Assert.That(System.Text.Encoding.UTF8.GetString(roh.Koerper), Is.EqualTo(Ausweis401));
            Assert.That(roh.Kopfzeilen, Does.Contain(Herausforderung.ToLowerInvariant().Replace("kanbane", "kanbane")), "Kopfzeilen kommen kleingeschrieben");
        }

        var herkunft = "https://boese.example";
        var vorab = await RufeAsync("OPTIONS", "/api/boards", herkunft: herkunft,
            zusatzkoepfe: [new KeyValuePair<string, string>("Access-Control-Request-Headers", "authorization")]);
        var mitKey = await RufeAsync("GET", "/api/boards", Factory, herkunft: herkunft);
        Assert.That(vorab.Kopfzeilen.Concat(mitKey.Kopfzeilen), Has.None.StartWith("access-control-"));
        Assert.That(mitKey.Status, Is.EqualTo(200));
    }

    public static void PruefeAusweis401(Apiantwort antwort, string wofuer)
    {
        Assert.That(antwort.Status, Is.EqualTo(401), wofuer + " " + antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo(Ausweis401), wofuer);
        Assert.That(antwort.Kopfzeilen.Where(zeile => zeile.StartsWith("www-authenticate", StringComparison.Ordinal)), Is.EqualTo(new[] { Herausforderung }), wofuer);
        Assert.That(antwort.GesetzteCookies, Is.Empty, wofuer);
    }

    public static void PruefeGleich(Apiantwort antwort, Apiantwort referenz, string wofuer)
    {
        Assert.That(antwort.Status, Is.EqualTo(referenz.Status), wofuer + " " + antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo(referenz.Inhalt), wofuer);
        Assert.That(Kopfzeilenohnedatum(antwort), Is.EqualTo(Kopfzeilenohnedatum(referenz)), wofuer);
    }

    private static IEnumerable<string> Kopfzeilenohnedatum(Apiantwort antwort) =>
        antwort.Kopfzeilen.Where(zeile => !zeile.StartsWith("date:", StringComparison.Ordinal) && !zeile.StartsWith("x-", StringComparison.Ordinal));
}
