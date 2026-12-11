using System.Collections.Immutable;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// R00093 K5 bis K7, Angriffsmatrix-I0233 Zeilen K1 bis K5, Z1 bis Z11, S1 bis S7, W5, P1, R4: die Anmeldung steht als Feld `anmeldung` nur in der Liste
// des Superadmin mit Sitzung; für jeden anderen Zugang fehlt der Schlüssel samt Wert, und der Anmeldename trifft in der Suche nichts.
[TestFixture]
[Category("Akzeptanz")]
public class AnmeldungInDerListeApiTests
{
    private static readonly ImmutableArray<string> AlleSechs = ["al", "entw", "jb", "mi", "pk", "sa"];

    [Test]
    public async Task Wenn_der_superadmin_mit_sitzung_liest_dann_tragen_genau_die_vier_zeilen_mit_benutzer_die_anmeldung()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();

        var antwort = await verzeichnis.WennDerSuperadminDieListeLiestAsync();

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(Anmeldeangaben.Kuerzel(antwort), Is.EquivalentTo(AlleSechs));
        var erwartet = new Dictionary<string, (string Name, string Zustand, bool IstSuperadmin)>
        {
            ["sa"] = ("superadmin", "aktiv", true), ["mi"] = ("mi", "aktiv", false), ["jb"] = ("jbauer", "muss-passwort-aendern", false),
            ["al"] = ("alind", "geloescht", false)
        };
        foreach (var (kuerzel, soll) in erwartet)
        {
            var eintrag = Anmeldeangaben.Eintrag(antwort, kuerzel);
            Assert.That(eintrag.ContainsKey("anmeldung"), Is.True, kuerzel);
            var anmeldung = eintrag["anmeldung"];
            // I0237 (Matrix Z9): nur die gelöschte Person trägt zusätzlich `verwaisteBoards` — hier leer, weil ihr Löschen kein Board verwaist hat; alle anderen bleiben bei vier.
            var erwarteteSchluessel = new List<string> { "anmeldename", "zustand", "angelegtAm", "istSuperadmin" };
            if (kuerzel == "al")
            {
                erwarteteSchluessel.Add("verwaisteBoards");
                Assert.That(anmeldung.GetProperty("verwaisteBoards").GetRawText(), Is.EqualTo("[]"), "leer, nicht fehlend und nicht null");
            }

            Assert.That(anmeldung.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(erwarteteSchluessel), kuerzel);
            Assert.That((anmeldung.GetProperty("anmeldename").GetString(), anmeldung.GetProperty("zustand").GetString(), anmeldung.GetProperty("istSuperadmin").GetBoolean()),
                Is.EqualTo(soll), kuerzel);
            Assert.That(anmeldung.GetProperty("angelegtAm").GetDateTimeOffset(), Is.GreaterThan(DateTimeOffset.UtcNow.AddHours(-1)), kuerzel);
        }

        foreach (var kuerzel in new[] { "pk", "entw" })
        {
            Assert.That(Anmeldeangaben.Eintrag(antwort, kuerzel).ContainsKey("anmeldung"), Is.False, kuerzel + ": ohne Benutzer fehlt der Schlüssel, er ist nicht null");
        }

        Assert.That(Anmeldeangaben.Lecks(antwort), Is.Not.Empty, "Positivkontrolle: die Abtastung findet die Anmeldung beim Superadmin");
    }

    // Matrix Z4 bis Z6, Z11 und Z1/Z3 in einer Tabelle: jeder Zugang außer dem Superadmin mit Sitzung × jedes Feld (Schlüssel und Wert, rekursiv).
    [Test]
    public async Task Wenn_ein_anderer_zugang_als_der_superadmin_mit_sitzung_liest_dann_fehlt_jede_anmeldeangabe_in_jeder_zeile()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var (keyVonMi, keyDesSuperadmins) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();
        var oeffentlich = await verzeichnis.WennMiDieListeLiestAsync();

        var zugaenge = new List<(string Zugang, Apiantwort Antwort)>
        {
            ("mi mit Sitzung", oeffentlich),
            ("mi mit Key", await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi)),
            ("Key des Superadmin", await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins)),
            ("Sitzung des Superadmin und Key von mi im selben Aufruf", await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, "", verzeichnis.CookieDesSuperadmins)),
            ("Sitzung des Superadmin und Key des Superadmin im selben Aufruf",
                await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins, "", verzeichnis.CookieDesSuperadmins))
        };

        foreach (var (zugang, antwort) in zugaenge)
        {
            Assert.That(antwort.Status, Is.EqualTo(200), zugang + ": " + antwort.Inhalt);
            Assert.That(Anmeldeangaben.Kuerzel(antwort), Is.EquivalentTo(AlleSechs), zugang);
            Assert.That(Anmeldeangaben.Lecks(antwort), Is.Empty, zugang);
            Assert.That(antwort.Inhalt, Is.EqualTo(oeffentlich.Inhalt), zugang + ": derselbe Rumpf, byte-gleich");
        }

        var ohneAusweis = await verzeichnis.WennMitCookieDieListeGelesenWirdAsync(null);
        var kaputtesCookie = await verzeichnis.WennMitCookieDieListeGelesenWirdAsync("__Host-kanbanE-sitzung=kaputt");
        var falscherBearerMitSitzung = await verzeichnis.WennMitKeyDieListeGelesenWirdAsync("Bearer kaputt", "", verzeichnis.CookieDesSuperadmins);
        foreach (var antwort in new[] { ohneAusweis, kaputtesCookie, falscherBearerMitSitzung })
        {
            Assert.That(antwort.Status, Is.EqualTo(401), antwort.Inhalt);
            Assert.That(Anmeldeangaben.Lecks(antwort), Is.Empty);
        }
    }

    // Matrix S1 bis S3: für jeden anderen als den Superadmin mit Sitzung ist die Suche nach einem Anmeldenamen byte-gleich zu einer Suche ohne Treffer.
    [TestCase("?q=jbauer", "?q=qqqqqq")]
    [TestCase("?q=alind", "?q=qqqqq")]
    [TestCase("?q=jbauer&seite=2", "?q=qqqqqq&seite=2")]
    [TestCase("?q=jbauer&proSeite=1", "?q=qqqqqq&proSeite=1")]
    [TestCase("?q=alind&filter=stillgelegte", "?q=qqqqq&filter=stillgelegte")]
    [TestCase("?q=jbau", "?q=qqqq")]
    [TestCase("?q=JBAUER", "?q=QQQQQQ")]
    [TestCase("?q=%EF%BC%AA%EF%BC%A2%EF%BC%A1%EF%BC%B5%EF%BC%A5%EF%BC%B2", "?q=qqqqqq")]
    [TestCase("?q=jbauer%20", "?q=qqqqqq")]
    public async Task Wenn_nach_dem_anmeldenamen_gesucht_wird_dann_ist_die_antwort_ausser_fuer_den_superadmin_mit_sitzung_byte_gleich_zu_keinem_treffer(string anmeldename, string ohneTreffer)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var (keyVonMi, keyDesSuperadmins) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();

        foreach (var (zugang, gesucht, leer) in new (string, Apiantwort, Apiantwort)[]
        {
            ("mi mit Sitzung", await verzeichnis.WennMiDieListeLiestAsync(anmeldename), await verzeichnis.WennMiDieListeLiestAsync(ohneTreffer)),
            ("mi mit Key", await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, anmeldename), await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, ohneTreffer)),
            ("Key des Superadmin", await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins, anmeldename),
                await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins, ohneTreffer))
        })
        {
            Assert.That(gesucht.Status, Is.EqualTo(200), zugang + ": " + gesucht.Inhalt);
            Assert.That(gesucht.Inhalt, Is.EqualTo(leer.Inhalt), zugang);
            Assert.That(gesucht.Kopfzeilen.Where(kopf => !kopf.StartsWith("date:", StringComparison.OrdinalIgnoreCase)),
                Is.EqualTo(leer.Kopfzeilen.Where(kopf => !kopf.StartsWith("date:", StringComparison.OrdinalIgnoreCase))), zugang + ": auch die Köpfe");
        }
    }

    [Test]
    public async Task Wenn_der_superadmin_mit_sitzung_nach_dem_anmeldenamen_sucht_dann_findet_er_die_person_und_sieht_warum()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();

        foreach (var (suchtext, kuerzel, anmeldename) in new[]
        {
            ("jbauer", "jb", "jbauer"), ("JBAUER", "jb", "jbauer"), ("ｊｂａｕｅｒ", "jb", "jbauer"), ("alind", "al", "alind"), ("ALIND", "al", "alind"), ("jbau", "jb", "jbauer")
        })
        {
            var antwort = await verzeichnis.WennDerSuperadminDieListeLiestAsync("?q=" + Uri.EscapeDataString(suchtext));
            Assert.That(antwort.Status, Is.EqualTo(200), suchtext + ": " + antwort.Inhalt);
            Assert.That(Anmeldeangaben.Kuerzel(antwort), Is.EqualTo(new[] { kuerzel }), suchtext);
            Assert.That(PersonenApi.Zahl(antwort, "gesamt"), Is.EqualTo(1), suchtext);
            Assert.That(Anmeldeangaben.Eintrag(antwort, kuerzel)["anmeldung"].GetProperty("anmeldename").GetString(), Is.EqualTo(anmeldename), suchtext);
        }

        foreach (var platzhalter in new[] { "%", "_", "[" })
        {
            var antwort = await verzeichnis.WennDerSuperadminDieListeLiestAsync("?q=" + Uri.EscapeDataString(platzhalter));
            Assert.That(PersonenApi.Zahl(antwort, "gesamt"), Is.Zero, platzhalter + " ist ein gewöhnliches Zeichen, kein Platzhalter");
        }

        var nachDemNamen = await verzeichnis.WennDerSuperadminDieListeLiestAsync("?q=bauer");
        Assert.That(Anmeldeangaben.Kuerzel(nachDemNamen), Is.EqualTo(new[] { "jb" }), "der Name bleibt für den Superadmin auffindbar");
    }

    // Matrix K4 und S2: die Suche über den Namen und das Kürzel bleibt für alle; nur ein Treffer im Anmeldenamen verschwindet.
    [Test]
    public async Task Wenn_nach_name_oder_kuerzel_gesucht_wird_dann_finden_alle_zugaenge_dieselbe_person()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var (keyVonMi, keyDesSuperadmins) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();

        foreach (var abfrage in new[] { "?q=bauer", "?q=jb" })
        {
            var antworten = new[]
            {
                await verzeichnis.WennMiDieListeLiestAsync(abfrage), await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, abfrage),
                await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins, abfrage), await verzeichnis.WennDerSuperadminDieListeLiestAsync(abfrage)
            };
            Assert.That(antworten.Select(antwort => Anmeldeangaben.Kuerzel(antwort).Single()), Is.All.EqualTo("jb"), abfrage);
            Assert.That(antworten.Select(antwort => PersonenApi.Zahl(antwort, "gesamt")), Is.All.EqualTo(1), abfrage);
        }
    }

    // Matrix S7 (Entscheidung E2): beide Auswahlwege kennen den Anmeldenamen nie, auch nicht für den Superadmin mit Sitzung.
    [TestCase("jbauer")]
    [TestCase("alind")]
    public async Task Wenn_die_auswahlsuche_nach_dem_anmeldenamen_sucht_dann_findet_sie_ihn_fuer_keinen_zugang(string anmeldename)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var (keyVonMi, keyDesSuperadmins) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();
        var abfrage = "?q=" + anmeldename;

        var antworten = new List<Apiantwort>
        {
            await verzeichnis.WennMiSuchtAsync(abfrage), await verzeichnis.WennDerSuperadminSuchtAsync(abfrage),
            await verzeichnis.WennMitKeyGesuchtWirdAsync(keyVonMi, abfrage), await verzeichnis.WennMitKeyGesuchtWirdAsync(keyDesSuperadmins, abfrage)
        };
        antworten.Add(await verzeichnis.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/benutzer-suche" + abfrage, Cookie: verzeichnis.CookieDesSuperadmins)));
        antworten.Add(await verzeichnis.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/benutzer-suche" + abfrage, Autorisierung: keyDesSuperadmins)));

        foreach (var antwort in antworten)
        {
            Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
            Assert.That(PersonenApi.Treffer(antwort), Is.Empty, antwort.Inhalt);
        }
    }

    // Matrix W5 und R4/V3: die Antwort wird nie zwischengespeichert, und das Lesen kostet je Zugang feste, von der Seitengröße unabhängige Abfragen.
    [Test]
    public async Task Wenn_gelesen_wird_dann_gilt_no_store_und_der_superadmin_kostet_vier_alle_anderen_zwei_abfragen_je_seitengroesse()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var (keyVonMi, keyDesSuperadmins) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();
        var seitengroessen = new[] { 1, 40, 100 };

        var antworten = new List<Apiantwort>();
        foreach (var proSeite in seitengroessen)
        {
            var abfrage = "?proSeite=" + proSeite;
            antworten.Add(await verzeichnis.WennDerSuperadminDieListeLiestAsync(abfrage));
            antworten.Add(await verzeichnis.WennMiDieListeLiestAsync(abfrage));
            antworten.Add(await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, abfrage));
            antworten.Add(await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins, abfrage));
        }

        foreach (var antwort in antworten)
        {
            Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("cache-control: no-store"));
            Assert.That(antwort.Kopfzeilen, Has.None.StartWith("etag:"));
            Assert.That(antwort.Kopfzeilen, Has.None.StartWith("last-modified:"));
        }

        var protokoll = await verzeichnis.ProtokollNachAsync("personen.gelesen", antworten.Count);
        var gelesen = protokoll.Where(zeile => zeile.Ereignis == "personen.gelesen").ToList();
        Assert.That(gelesen, Has.Count.EqualTo(antworten.Count));
        var erwartet = new List<string>();
        foreach (var _ in seitengroessen)
        {
            erwartet.AddRange(["4", "2", "2", "2"]);
        }

        // I0237: die Seite trägt `al`, einen Gelöschten — dessen verwaiste Boards kosten die vierte Abfrage; ohne Gelöschte auf der Seite sind es 3 (Integrationstest).
        Assert.That(gelesen.Select(zeile => zeile.Text("abfragen")), Is.EqualTo(erwartet), "Superadmin mit Sitzung 4 (Seite, Zahl, Anmeldungen, Boards), alle anderen 2");
    }

    // Matrix P1: weder Suchtext noch Anmeldename noch ein Zustand der Anmeldung stehen im Protokoll.
    [Test]
    public async Task Wenn_der_superadmin_nach_dem_anmeldenamen_sucht_dann_steht_er_nicht_im_protokoll_der_liste()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();

        var antwort = await verzeichnis.WennDerSuperadminDieListeLiestAsync("?q=jbauer");
        var protokoll = await verzeichnis.ProtokollNachAsync("personen.gelesen", 1);

        Assert.That(PersonenApi.Zahl(antwort, "gesamt"), Is.EqualTo(1));
        var zeile = protokoll.Single(eintrag => eintrag.Ereignis == "personen.gelesen");
        Assert.That(zeile.Roh, Does.Not.Contain("jbauer").And.Not.Contain("alind").And.Not.Contain("muss-passwort").And.Not.Contain("q="));
        Assert.That((zeile.Text("eintraege"), zeile.Text("abfragen"), zeile.Text("zugang")), Is.EqualTo(("1", "3", "sitzung")), "eine Seite ohne Gelöschte kostet keine Abfrage der Boards");
    }

    [Test]
    public async Task Wenn_mi_nach_dem_anmeldenamen_sucht_dann_zaehlt_das_protokoll_null_eintraege_und_zwei_abfragen_gleich_wie_bei_keinem_treffer()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();

        await verzeichnis.WennMiDieListeLiestAsync("?q=jbauer");
        await verzeichnis.WennMiDieListeLiestAsync("?q=qqqqqq");
        var protokoll = await verzeichnis.ProtokollNachAsync("personen.gelesen", 2);

        var gelesen = protokoll.Where(zeile => zeile.Ereignis == "personen.gelesen").ToList();
        var gemessen = gelesen.Select(zeile => (zeile.Text("eintraege"), zeile.Text("abfragen"), zeile.Text("zeilen"))).ToList();
        Assert.That(gemessen[0], Is.EqualTo(gemessen[1]), "Anmeldename gesucht und Suchtext ohne Treffer sehen im Protokoll gleich aus");
        Assert.That((gemessen[0].Item1, gemessen[0].Item2), Is.EqualTo(("0", "2")));
    }

    [Test]
    public async Task Wenn_die_beschreibung_gelesen_wird_dann_sagt_sie_dass_die_anmeldung_nur_der_superadmin_mit_sitzung_sieht()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();

        var antwort = await verzeichnis.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/openapi.json", Cookie: verzeichnis.CookieVonMi, Accept: "application/json"));

        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var lesen = dokument.RootElement.GetProperty("paths").GetProperty(PersonenApi.Listenweg).GetProperty("get").ToString();
        Assert.That(lesen, Does.Contain("anmeldung").And.Contain("Superadmin").And.Contain("Sitzung"));
    }

    // Matrix W1 bis W4, W7: Schreibweise des Pfads, Punktsegmente, Methoden und Köpfe ändern den Zuschnitt nie; er folgt allein dem Zugang.
    [Test]
    public async Task Wenn_pfad_methode_oder_kopf_variiert_dann_bekommt_kein_anderer_zugang_als_der_superadmin_mit_sitzung_je_eine_anmeldeangabe()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var (keyVonMi, keyDesSuperadmins) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();
        var zugaenge = new[] { ("mi mit Sitzung", "Cookie: " + verzeichnis.CookieVonMi), ("mi mit Key", "Authorization: " + keyVonMi),
            ("Key des Superadmin", "Authorization: " + keyDesSuperadmins) };
        string[] ziele = ["/API/PERSONEN", "/api/personen/", "/api/personen?", "/api/personen%3Fq=x", "/api//personen", "/api/personen/../benutzer",
            "/api/personen/%2e%2e/benutzer", "/api/personen/..%2fbenutzer", "/api/personen/./../benutzer-suche?q=jbauer", "/api/personen?q=jbauer&q=alind"];
        string[][] kopfvarianten = [["Accept: text/csv"], ["Accept: application/xml"], ["Accept: text/html"], ["Accept-Encoding: gzip, br"], ["Range: bytes=0-10"],
            ["If-None-Match: *"], ["X-Forwarded-User: sa"], ["X-KanbanE-Wer: sa"], ["X-HTTP-Method-Override: GET"]];

        var lecks = new List<string>();
        foreach (var (zugang, ausweis) in zugaenge)
        {
            foreach (var ziel in ziele)
            {
                var antwort = await verzeichnis.Instanz.SendeRohMitMethodeAsync("GET", ziel, [ausweis], null);
                lecks.AddRange(Anmeldeangaben.Lecks(System.Text.Encoding.UTF8.GetString(antwort.Koerper)).Select(leck => $"{zugang} GET {ziel}: {leck}"));
                var hatPunktsegment = System.Text.RegularExpressions.Regex.IsMatch(ziel.Split('?')[0], @"/(\.|%2[eE]){1,2}(/|$)");
                if (hatPunktsegment)
                {
                    Assert.That((antwort.Status, System.Text.Encoding.UTF8.GetString(antwort.Koerper)), Is.EqualTo((400, "{\"fehler\":\"pfad.ungueltig\"}")), $"{zugang} {ziel}");
                }

                var istVerwaltungsweg = ziel.EndsWith("/benutzer", StringComparison.Ordinal);
                if (istVerwaltungsweg)
                {
                    Assert.That(antwort.Status, Is.Not.EqualTo(200), $"{zugang} {ziel}: der Verwaltungsweg bleibt zu");
                }
            }

            foreach (var kopf in kopfvarianten)
            {
                var antwort = await verzeichnis.Instanz.SendeRohMitMethodeAsync("GET", "/api/personen", [ausweis, .. kopf], null);
                lecks.AddRange(Anmeldeangaben.Lecks(System.Text.Encoding.UTF8.GetString(antwort.Koerper)).Select(leck => $"{zugang} GET {kopf[0]}: {leck}"));
                Assert.That(antwort.Status, Is.Not.EqualTo(304), $"{zugang} {kopf[0]}");
            }

            foreach (var methode in new[] { "HEAD", "OPTIONS", "POST", "PUT", "PATCH", "DELETE" })
            {
                var antwort = await verzeichnis.Instanz.SendeRohMitMethodeAsync(methode, "/api/personen", [ausweis, "X-HTTP-Method-Override: GET", "Content-Type: application/json"],
                    "{}");
                lecks.AddRange(Anmeldeangaben.Lecks(System.Text.Encoding.UTF8.GetString(antwort.Koerper)).Select(leck => $"{zugang} {methode}: {leck}"));
            }
        }

        Assert.That(lecks, Is.Empty);
        var verwaltung = await verzeichnis.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/benutzer", Cookie: verzeichnis.CookieDesSuperadmins));
        Assert.That(verwaltung.Status, Is.EqualTo(200), "Positivkontrolle: der Superadmin mit Sitzung erreicht die Verwaltung");
        Assert.That(Anmeldeangaben.Lecks(verwaltung), Is.Not.Empty, "Positivkontrolle: die Abtastung sieht die Anmeldenamen der Verwaltung");
    }

    // Matrix Z7: unter der Passwortpflicht liest niemand die Liste, auch nicht deren öffentlichen Teil; es gibt nichts zu sehen und nichts zu zählen.
    [Test]
    public async Task Wenn_ein_benutzer_unter_der_passwortpflicht_liest_dann_403_ohne_feld()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var cookieVonJb = await KanbanE.AcceptanceTests.Testsprache.Benutzer.EingerichteteInstanz.MeldeAnAsync(verzeichnis.Instanz, "jbauer",
            KanbanE.AcceptanceTests.Testsprache.Benutzer.BenutzerAnlegen.PasswortVonJb);

        var antwort = await verzeichnis.WennMitCookieDieListeGelesenWirdAsync(cookieVonJb, "?q=jbauer");

        Assert.That(antwort.Status, Is.EqualTo(403), antwort.Inhalt);
        Assert.That(PersonenApi.Fehlercode(antwort), Is.EqualTo("passwort.wechsel-erforderlich"));
        Assert.That(Anmeldeangaben.Lecks(antwort), Is.Empty);
    }
}
