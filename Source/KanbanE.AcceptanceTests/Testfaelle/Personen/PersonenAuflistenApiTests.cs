using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

[TestFixture]
[Category("Akzeptanz")]
public class PersonenAuflistenApiTests
{
    private const string Ohne = "{\"fehler\":\"anmeldung.erforderlich\"}";

    [Test]
    public async Task Wenn_mi_die_45_personen_zu_40_liest_dann_zwei_seiten_nach_name_mit_genau_fuenf_feldern_und_mitBenutzer_nur_fuer_sa_und_mi()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.Gegeben45PersonenAsync();

        var seite1 = await verzeichnis.WennMiDieListeLiestAsync("?proSeite=40");
        var seite2 = await verzeichnis.WennMiDieListeLiestAsync("?proSeite=40&seite=2");
        var seite3 = await verzeichnis.WennMiDieListeLiestAsync("?proSeite=40&seite=3");
        var vorgabe = await verzeichnis.WennMiDieListeLiestAsync();
        var alsSuperadmin = await verzeichnis.WennDerSuperadminDieListeLiestAsync("?proSeite=40");

        Assert.That((seite1.Status, seite2.Status, seite3.Status), Is.EqualTo((200, 200, 200)), seite1.Inhalt);
        Assert.That(PersonenApi.Feldnamen(seite1), Is.EquivalentTo(new[] { "eintraege", "seite", "proSeite", "gesamt" }));
        Assert.That((PersonenApi.Zahl(seite1, "seite"), PersonenApi.Zahl(seite1, "proSeite"), PersonenApi.Zahl(seite1, "gesamt")),
            Is.EqualTo((1, 40, 45)));
        Assert.That(Namen(seite1), Is.EqualTo(new[] { "Architekt", "Entwickler", "Mira Imhof" }
            .Concat(Enumerable.Range(1, 37).Select(nummer => $"Person {nummer:00}"))));
        Assert.That(Namen(seite2), Is.EqualTo(new[] { "Person 38", "Person 39", "Person 40", "Planer", "Superadmin" }));
        Assert.That((PersonenApi.Eintraege(seite3).Count, PersonenApi.Zahl(seite3, "gesamt")), Is.EqualTo((0, 45)));
        Assert.That(vorgabe.Inhalt, Is.EqualTo(seite1.Inhalt), "Vorgabe ist Seite 1 mit 40 Einträgen");
        var alle = PersonenApi.Eintraege(seite1).Concat(PersonenApi.Eintraege(seite2)).ToList();
        Assert.That(alle, Has.Count.EqualTo(45), "Positivkontrolle: jede Person gesehen");
        Assert.That(alle.Where(eintrag => !eintrag.Keys.Order().SequenceEqual(new[] { "art", "kuerzel", "mitBenutzer", "name", "zustand" })), Is.Empty);
        Assert.That(alle.Select(eintrag => eintrag["mitBenutzer"].ValueKind).Distinct().Order(), Is.EqualTo(new[] { JsonValueKind.True, JsonValueKind.False }.Order()));
        Assert.That(alle.Where(eintrag => eintrag["mitBenutzer"].GetBoolean()).Select(Kuerzel).Order(), Is.EqualTo(new[] { "mi", "sa" }));
        Assert.That(alle.Count(eintrag => !eintrag["mitBenutzer"].GetBoolean()), Is.EqualTo(43));
        Assert.That(alle.Select(eintrag => eintrag["zustand"].GetString()).Distinct(), Is.EqualTo(new[] { "aktiv" }), "niemand ist stillgelegt");
        Assert.That(alle.Single(eintrag => Kuerzel(eintrag) == "entw")["art"].GetString(), Is.EqualTo("agent"));
        Assert.That(alle.Single(eintrag => Kuerzel(eintrag) == "p1")["art"].GetString(), Is.EqualTo("human"));
        Assert.That(seite1.Inhalt, Does.Not.Contain("anmeldename").And.Not.Contain("\"id\"").And.Not.Contain("superadmin\""));
        // Seit I0233 trägt die Antwort des Superadmin mit Sitzung zusätzlich `anmeldung` (R00093 K5); die Zeilen selbst sind für jede Rolle dieselben.
        Assert.That(Anmeldeangaben.OhneAnmeldung(alsSuperadmin), Is.EqualTo(seite1.Inhalt), "keine Rolle ändert die Zeilen");
        Assert.That(seite1.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store"));
        Assert.That(seite1.Kopfzeilen, Has.None.StartsWith("etag:").And.None.StartsWith("last-modified:").And.None.StartsWith("access-control-"));
    }

    [Test]
    public async Task Wenn_nach_art_und_suchtext_gefiltert_wird_dann_genau_die_passenden_personen_einmal_und_platzhalter_woertlich()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.Gegeben45PersonenAsync();
        await verzeichnis.GegebenDiePersonenAsync(new("pc", "50 % Rabatt", "human"), new("ul", "Anna_Berg", "human"),
            new("gh", "Gerda Hanse", "human", "geheim.login"));

        var agenten = await verzeichnis.WennMiDieListeLiestAsync("?art=agent&proSeite=100");
        var menschen = await verzeichnis.WennMiDieListeLiestAsync("?art=human&proSeite=100");
        var imhof = await verzeichnis.WennMiDieListeLiestAsync("?q=IMHOF");
        var plan = await verzeichnis.WennMiDieListeLiestAsync("?q=PLAN");
        var prozent = await verzeichnis.WennMiDieListeLiestAsync("?q=%25");
        var unterstrich = await verzeichnis.WennMiDieListeLiestAsync("?q=_");
        var getrimmt = await verzeichnis.WennMiDieListeLiestAsync("?q=%20imhof%20");
        var leerraum = await verzeichnis.WennMiDieListeLiestAsync("?q=%09&proSeite=100");
        var anmeldename = await verzeichnis.WennMiDieListeLiestAsync("?q=geheim");
        var anmeldenameGanz = await verzeichnis.WennMiDieListeLiestAsync("?q=geheim.login");
        var gerda = await verzeichnis.WennMiDieListeLiestAsync("?q=gerda");

        Assert.That((PersonenApi.Zahl(agenten, "gesamt"), Kuerzel(agenten).Order()), Is.EqualTo((3, new[] { "arch", "entw", "plan" })));
        Assert.That(PersonenApi.Zahl(menschen, "gesamt"), Is.EqualTo(45));
        Assert.That(PersonenApi.Eintraege(menschen).Select(eintrag => eintrag["art"].GetString()).Distinct(), Is.EqualTo(new[] { "human" }));
        Assert.That(Kuerzel(imhof), Is.EqualTo(new[] { "mi" }));
        Assert.That(Kuerzel(plan), Is.EqualTo(new[] { "plan" }), "Kürzel und Name treffen, die Person erscheint einmal");
        Assert.That((Kuerzel(prozent), Kuerzel(unterstrich)), Is.EqualTo((new[] { "pc" }, new[] { "ul" })));
        Assert.That(Kuerzel(getrimmt), Is.EqualTo(new[] { "mi" }));
        Assert.That(PersonenApi.Zahl(leerraum, "gesamt"), Is.EqualTo(48), "nur Leerraum heißt alle");
        Assert.That(new[] { anmeldename, anmeldenameGanz }.Select(antwort => PersonenApi.Zahl(antwort, "gesamt")), Is.All.Zero);
        Assert.That(Kuerzel(gerda), Is.EqualTo(new[] { "gh" }), "Positivkontrolle: Gerda ist über den Namen auffindbar");
        Assert.That(new[] { anmeldename, anmeldenameGanz, gerda, menschen }.Where(antwort => antwort.Inhalt.Contains("geheim", StringComparison.Ordinal)),
            Is.Empty);
    }

    [Test]
    public async Task Wenn_die_form_ungueltig_ist_dann_400_mit_dem_code_des_parameters_ohne_lesen_und_ohne_suchtext_im_protokoll()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        const string marke = "Marke-Suche-189";
        var emoji = "%F0%9F%98%80";
        (string Abfrage, string Code)[] ungueltig =
        [
            ("?q=" + new string('a', 65), "lesen.suche-ungueltig"), ("?q=" + string.Concat(Enumerable.Repeat(emoji, 33)), "lesen.suche-ungueltig"),
            ("?q=a%00b", "lesen.suche-ungueltig"), ("?q=%01", "lesen.suche-ungueltig"),
            ("?q=a%0Db", "lesen.suche-ungueltig"), ("?q=%1B", "lesen.suche-ungueltig"), ("?q=%7F", "lesen.suche-ungueltig"),
            ("?q=a%C2%85b", "lesen.suche-ungueltig"), ("?q=a&q=b", "lesen.suche-ungueltig"), ("?q=a&Q=b", "lesen.suche-ungueltig"),
            ("?q=a&q=", "lesen.suche-ungueltig"), ("?q=" + marke + new string('x', 60), "lesen.suche-ungueltig"),
            ("?art=Human", "lesen.art-ungueltig"), ("?art=AGENT", "lesen.art-ungueltig"), ("?art=%20agent", "lesen.art-ungueltig"),
            ("?art=", "lesen.art-ungueltig"), ("?art=agent,human", "lesen.art-ungueltig"), ("?art=human&art=agent", "lesen.art-ungueltig"),
            ("?art=agent%00", "lesen.art-ungueltig"), ("?art=%D0%B0gent", "lesen.art-ungueltig"), ("?art=all", "lesen.art-ungueltig"),
            ("?art=" + marke, "lesen.art-ungueltig"),
            ("?seite=0", "lesen.seite-ungueltig"), ("?seite=-1", "lesen.seite-ungueltig"),
            ("?seite=1.5", "lesen.seite-ungueltig"), ("?seite=1e1", "lesen.seite-ungueltig"), ("?seite=abc", "lesen.seite-ungueltig"),
            ("?seite=", "lesen.seite-ungueltig"), ("?seite=%201", "lesen.seite-ungueltig"), ("?seite=%2B1", "lesen.seite-ungueltig"),
            ("?seite=%EF%BC%92", "lesen.seite-ungueltig"),
            ("?seite=2147483648", "lesen.seite-ungueltig"), ("?seite=99999999999999999999", "lesen.seite-ungueltig"),
            ("?seite=1&seite=2", "lesen.seite-ungueltig"),
            ("?proSeite=0", "lesen.pro-seite-ungueltig"), ("?proSeite=101", "lesen.pro-seite-ungueltig"), ("?proSeite=abc", "lesen.pro-seite-ungueltig"),
            ("?proSeite=", "lesen.pro-seite-ungueltig"), ("?proSeite=5,6", "lesen.pro-seite-ungueltig"), ("?proSeite=5&proSeite=5", "lesen.pro-seite-ungueltig"),
            ("?seite=0&proSeite=101&art=x&q=" + new string('a', 65), "lesen.suche-ungueltig"),
            ("?proSeite=101&seite=0&art=x", "lesen.art-ungueltig"), ("?proSeite=101&seite=0", "lesen.seite-ungueltig")
        ];
        string[] gueltig = ["?seite=1000&proSeite=100", "?proSeite=1", "?q=" + new string('a', 64), "?q=" + string.Concat(Enumerable.Repeat(emoji, 32)),
            "?q=" + marke];

        var abweisungen = new List<(Apiantwort Antwort, string Code)>();
        foreach (var (abfrage, code) in ungueltig)
        {
            abweisungen.Add((await verzeichnis.WennMiDieListeLiestAsync(abfrage), code));
        }

        var erfolge = new List<Apiantwort>();
        foreach (var abfrage in gueltig)
        {
            erfolge.Add(await verzeichnis.WennMiDieListeLiestAsync(abfrage));
        }

        var protokoll = await verzeichnis.ProtokollNachAsync("personen.gelesen", gueltig.Length);
        Assert.That(abweisungen.Where(eintrag => (eintrag.Antwort.Status, eintrag.Antwort.Inhalt) != (400, $"{{\"fehler\":\"{eintrag.Code}\"}}"))
            .Select(eintrag => $"{eintrag.Code}: {eintrag.Antwort.Status} {eintrag.Antwort.Inhalt}"), Is.Empty);
        Assert.That(erfolge.Select(antwort => antwort.Status), Is.All.EqualTo(200));
        Assert.That((PersonenApi.Eintraege(erfolge[0]).Count, PersonenApi.Zahl(erfolge[0], "gesamt")), Is.EqualTo((0, 2)), "Seite hinter dem Ende");
        var gelesen = protokoll.Where(zeile => zeile.Ereignis == "personen.gelesen").ToList();
        Assert.That(gelesen, Has.Count.EqualTo(gueltig.Length), "jede Abweisung liest nichts, jedes Lesen schreibt eine Zeile");
        Assert.That(gelesen.Select(zeile => (zeile.Text("seite"), zeile.Text("proseite"), zeile.Text("art"))).First(),
            Is.EqualTo(("1000", "100", "-")));
        var gruende = protokoll.Where(zeile => zeile.Ereignis == "anfrage.abgewiesen").Select(zeile => zeile.Text("grund")).ToList();
        Assert.That(gruende, Is.EqualTo(ungueltig.Select(eintrag => eintrag.Code)));
        var roh = await verzeichnis.RoheProtokollzeilenNachDemBeendenAsync();
        bool EnthaeltMarke(string zeile) => zeile.Contains(marke, StringComparison.Ordinal) || zeile.Contains("Marke-", StringComparison.Ordinal);
        Assert.That(roh.Where(EnthaeltMarke), Is.Empty, "weder Suchtext noch Art stehen im Protokoll");
        Assert.That(verzeichnis.GesendeteAnfragen.Count(anfrage => anfrage.Pfad.Contains(marke, StringComparison.Ordinal)), Is.EqualTo(3),
            "Positivkontrolle: die Marke stand in den gesendeten Anfragen");
    }

    [Test]
    public async Task Wenn_Personen_nur_mit_Randleerraum_gesucht_werden_dann_liest_die_Liste_alle_und_die_Suche_weist_ab()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.Gegeben45PersonenAsync();
        var (keyVonMi, _) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();
        var alle = await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi);
        Assert.That(PersonenApi.Zahl(alle, "gesamt"), Is.EqualTo(45));

        foreach (var leer in new[] { "", "%09", "%0A", "%20%0A%20", "%0D", "%C2%85" })
        {
            var abfrage = $"?q={leer}";
            var liste = await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, abfrage);
            var suche = await verzeichnis.WennMitKeyGesuchtWirdAsync(keyVonMi, abfrage);
            Assert.That((liste.Status, liste.Inhalt), Is.EqualTo((200, alle.Inhalt)), abfrage);
            Assert.That((suche.Status, PersonenApi.Fehlercode(suche)), Is.EqualTo((400, "lesen.suche-ungueltig")), abfrage);
        }

        var imhof = await verzeichnis.WennDerSuperadminDieListeLiestAsync("?q=%09imhof%20");
        Assert.That(Kuerzel(imhof), Is.EqualTo(new[] { "mi" }));
    }

    [Test]
    public async Task Wenn_eine_spaete_Personenseite_gelesen_wird_dann_gilt_die_ganze_int_Spanne_mit_Key_und_Sitzung()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.Gegeben45PersonenAsync();
        var (keyVonMi, _) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();

        foreach (var seite in new[] { 1001, int.MaxValue })
        {
            var mitKey = await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, $"?seite={seite}");
            var mitSitzung = await verzeichnis.WennDerSuperadminDieListeLiestAsync($"?seite={seite}");
            foreach (var antwort in new[] { mitKey, mitSitzung })
            {
                Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
                Assert.That(PersonenApi.Eintraege(antwort), Is.Empty);
                Assert.That(PersonenApi.Zahl(antwort, "gesamt"), Is.EqualTo(45));
                Assert.That(PersonenApi.Zahl(antwort, "seite"), Is.EqualTo(seite));
            }
        }

        (string Abfrage, string Fehler)[] falscheFormen =
        [
            ("?seite=2147483648", "seite"),
            ("?seite=01", "seite"),
            ("?art=human&art=agent", "art"),
            ("?filter=agenten&filter=agenten", "filter"),
            ("?filter=agenten&art=agent", "filter")
        ];
        foreach (var (abfrage, fehler) in falscheFormen)
        {
            var mitKey = await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, abfrage);
            var mitSitzung = await verzeichnis.WennDerSuperadminDieListeLiestAsync(abfrage);
            foreach (var antwort in new[] { mitKey, mitSitzung })
            {
                Assert.That(antwort.Status, Is.EqualTo(400), abfrage);
                Assert.That(PersonenApi.Fehlercode(antwort), Is.EqualTo($"lesen.{fehler}-ungueltig"), abfrage);
            }
        }
    }

    [Test]
    public async Task Wenn_ohne_gueltigen_ausweis_gelesen_wird_dann_401_byte_gleich_vor_jeder_form_und_ohne_eintraege()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.Gegeben45PersonenAsync();
        var abgemeldet = await verzeichnis.MeldeMiAbUndHoleAltesCookieAsync();
        string?[] cookies = [null, "__Host-kanbanE-sitzung=", "__Host-kanbanE-sitzung=kaputt", abgemeldet];
        string[] abfragen = ["", "?art=agent", "?seite=0&proSeite=101&art=Human&q=" + new string('a', 65)];

        var antworten = new List<Apiantwort>();
        foreach (var cookie in cookies)
        {
            foreach (var abfrage in abfragen)
            {
                antworten.Add(await verzeichnis.WennMitCookieDieListeGelesenWirdAsync(cookie, abfrage));
                antworten.Add(await verzeichnis.WennMitCookieGesuchtWirdAsync(cookie, abfrage.Replace("?seite=0&", "?", StringComparison.Ordinal)));
            }
        }

        var protokoll = await verzeichnis.ProtokollNachAsync("anfrage.abgewiesen", antworten.Count);
        Assert.That(antworten.Select(antwort => (antwort.Status, antwort.Inhalt)).Distinct(), Is.EqualTo(new[] { (401, Ohne) }));
        Assert.That(protokoll.Where(zeile => zeile.Ereignis is "personen.gelesen" or "personen.gesucht"), Is.Empty, "ohne Ausweis wird nichts gelesen");
    }

    [Test]
    public async Task Wenn_ein_key_liest_dann_wie_die_sitzung_ein_falscher_key_faellt_nie_aufs_cookie_und_ein_key_legt_nie_an()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.Gegeben45PersonenAsync();
        await verzeichnis.GegebenDieKollegenAsync();
        var (keyVonMi, keyDesSuperadmins) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();
        var bestand = await verzeichnis.ZaehleBestandAsync();

        var listeMitSitzung = await verzeichnis.WennMiDieListeLiestAsync("?proSeite=100");
        var sucheMitSitzung = await verzeichnis.WennMiSuchtAsync("?q=j");
        var lesen = new[]
        {
            await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, "?proSeite=100"),
            await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins, "?proSeite=100")
        };
        var suchen = new[]
        {
            await verzeichnis.WennMitKeyGesuchtWirdAsync(keyVonMi, "?q=j"), await verzeichnis.WennMitKeyGesuchtWirdAsync(keyDesSuperadmins, "?q=j")
        };
        var erfunden = Personenverzeichnis.ErfundenerKey(keyVonMi);
        var falsch = new[]
        {
            await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(erfunden), await verzeichnis.WennMitKeyGesuchtWirdAsync(erfunden, "?q=j"),
            await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(erfunden, "", verzeichnis.CookieVonMi),
            await verzeichnis.WennMitKeyGesuchtWirdAsync(erfunden, "?q=j", verzeichnis.CookieDesSuperadmins),
            await verzeichnis.WennMitKeyDieListeGelesenWirdAsync("Bearer kbe_", "", verzeichnis.CookieVonMi),
            await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi + " x"), await verzeichnis.WennMitKeyDieListeGelesenWirdAsync("Basic bWk6eA==")
        };
        var anlegen = new[]
        {
            await verzeichnis.WennMitKeyAngelegtWirdAsync(keyVonMi, null), await verzeichnis.WennMitKeyAngelegtWirdAsync(keyDesSuperadmins, null),
            await verzeichnis.WennMitKeyAngelegtWirdAsync(keyVonMi, "__Host-kanbanE-sitzung=kaputt")
        };

        Assert.That(lesen.Select(antwort => (antwort.Status, antwort.Inhalt)), Is.All.EqualTo((200, listeMitSitzung.Inhalt)));
        Assert.That(suchen.Select(antwort => (antwort.Status, antwort.Inhalt)), Is.All.EqualTo((200, sucheMitSitzung.Inhalt)));
        Assert.That(lesen.Concat(suchen).SelectMany(antwort => antwort.GesetzteCookies), Is.Empty, "ein Key setzt kein Cookie");
        Assert.That(falsch.Select(antwort => (antwort.Status, antwort.Inhalt)).Distinct(), Is.EqualTo(new[] { (401, Ohne) }));
        Assert.That(anlegen.Select(antwort => (antwort.Status, PersonenApi.Fehlercode(antwort))).Distinct(),
            Is.EqualTo(new[] { (403, "anmeldung.sitzung-erforderlich") }));
        Assert.That(await verzeichnis.ZaehleBestandAsync(), Is.EqualTo(bestand), "Personen, Benutzer und Sitzungen bleiben gleich");
        var protokoll = await verzeichnis.ProtokollNachAsync("personen.gesucht", 3);
        Assert.That(protokoll.Where(zeile => zeile.Ereignis is "personen.gelesen" or "personen.gesucht").Select(zeile => zeile.Text("zugang")),
            Is.EquivalentTo(new[] { "sitzung", "sitzung", "key", "key", "key", "key" }));
    }

    [Test]
    public async Task Wenn_methoden_pfade_oder_fremde_herkunft_probiert_werden_dann_nie_eintraege_ohne_ausweis_und_kein_anderer_weg()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.Gegeben45PersonenAsync();
        await verzeichnis.GegebenDiePersonenAsync(new Verzeichnisperson("suche", "Sucheperson", "agent"));
        var mi = verzeichnis.CookieVonMi;
        var bestand = await verzeichnis.ZaehleBestandAsync();
        string[] wege = [PersonenApi.Listenweg, PersonenApi.Suchweg + "?q=a"];

        var methoden = new List<Apiantwort>();
        foreach (var weg in wege)
        {
            foreach (var methode in new[] { HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete })
            {
                methoden.Add(await verzeichnis.SendeAsync(new Apianfrage(methode, weg, Cookie: mi)));
                methoden.Add(await verzeichnis.SendeAsync(new Apianfrage(methode, weg)));
            }
        }

        methoden.Add(await verzeichnis.SendeAsync(new Apianfrage(HttpMethod.Post, PersonenApi.Suchweg + "?q=a", "{}", "application/json", mi)));
        var kopf = new[]
        {
            await verzeichnis.SendeAsync(new Apianfrage(HttpMethod.Head, PersonenApi.Listenweg, Cookie: mi)),
            await verzeichnis.SendeAsync(new Apianfrage(HttpMethod.Head, PersonenApi.Listenweg)),
            await verzeichnis.SendeAsync(new Apianfrage(HttpMethod.Head, PersonenApi.Suchweg + "?q=a"))
        };
        var ueberschrieben = await verzeichnis.SendeAsync(new Apianfrage(HttpMethod.Post, PersonenApi.Listenweg, "{}", "application/json", mi,
            Zusatzkoepfe: [new("X-HTTP-Method-Override", "GET"), new("X-Method-Override", "GET")]));
        string[] pfade = ["/api/personen/", "//api/personen", "/API/PERSONEN", "/api/personen/.", "/api/personen%2F", "/api/personen;x",
            "/api/personen.json", "/api/personen?", "/api/Personen-Suche?q=a", "/api/personen-suche/?q=a", "/%61pi/personen", "/api/./personen",
            "/api/../api/personen", "/api/personen-suche%00?q=a", "//api/personen-suche?q=a", "/api/personen/suche", "/api/personen/suche?q=x",
            "/api/personen/jb", "/api/personen?callback=f"];
        var ohneAusweis = new List<(string Pfad, Rohantwort Antwort)>();
        var mitAusweis = new List<(string Pfad, Rohantwort Antwort)>();
        foreach (var pfad in pfade)
        {
            ohneAusweis.Add((pfad, await verzeichnis.SendeRohAsync(pfad)));
            mitAusweis.Add((pfad, await verzeichnis.SendeRohAsync(pfad, "Cookie: " + mi)));
        }

        foreach (var (punktpfad, antwort) in ohneAusweis.Concat(mitAusweis).Where(eintrag => System.Text.RegularExpressions.Regex.IsMatch(eintrag.Pfad.Split('?')[0], @"/(\.|%2[eE]){1,2}(/|$)")))
        {
            Assert.That((antwort.Status, System.Text.Encoding.UTF8.GetString(antwort.Koerper)), Is.EqualTo((400, "{\"fehler\":\"pfad.ungueltig\"}")), punktpfad);
        }

        var fremd = await verzeichnis.SendeRohAsync(PersonenApi.Listenweg, "Cookie: " + verzeichnis.CookieDesSuperadmins, "Origin: https://boese.example",
            "Sec-Fetch-Site: cross-site");
        var suche = await verzeichnis.WennMiSuchtAsync("?q=suche");
        var echteListe = await verzeichnis.WennMiDieListeLiestAsync();

        Assert.That(methoden.Where(antwort => antwort.Status is >= 200 and < 300 || antwort.Inhalt.Contains("eintraege", StringComparison.Ordinal)
            || antwort.Inhalt.Contains("treffer", StringComparison.Ordinal)).Select(antwort => $"{antwort.Status} {antwort.Inhalt}"), Is.Empty);
        Assert.That(kopf.Where(antwort => antwort.Inhalt.Length != 0), Is.Empty, "HEAD liefert nie einen Rumpf");
        Assert.That(kopf[0].Status, Is.EqualTo(405), "HEAD mit Sitzung: die Liste kennt nur GET");
        Assert.That(kopf.Skip(1).Select(antwort => antwort.Status), Is.All.EqualTo(401), "HEAD ohne Ausweis: 401 vor 405");
        Assert.That(ueberschrieben.Status, Is.EqualTo(400), "POST mit Override ist das Anlegen, nie die Liste");
        Assert.That(ohneAusweis.Where(eintrag => eintrag.Antwort.Status is >= 200 and < 300 || Enthaelt(eintrag.Antwort, "\"eintraege\"")
            || Enthaelt(eintrag.Antwort, "\"treffer\"")).Select(eintrag => $"{eintrag.Pfad} → {eintrag.Antwort.Status}"), Is.Empty);
        Assert.That(mitAusweis.Where(eintrag => eintrag.Pfad.StartsWith("/api/personen/", StringComparison.Ordinal) && eintrag.Pfad.Length > 15)
            .Where(eintrag => Enthaelt(eintrag.Antwort, "\"eintraege\"") || Enthaelt(eintrag.Antwort, "\"treffer\""))
            .Select(eintrag => eintrag.Pfad), Is.Empty, "unter /api/personen/<kürzel> liegt weder Liste noch Suche");
        Assert.That(mitAusweis.Where(eintrag => eintrag.Antwort.Status is >= 200 and < 300 && Enthaelt(eintrag.Antwort, "\"eintraege\""))
            .Select(eintrag => Rumpf(eintrag.Antwort)).Distinct().Where(rumpf => rumpf != echteListe.Inhalt), Is.Empty,
            "Pfadvarianten liefern nie mehr als die Liste selbst");
        Assert.That(fremd.Kopfzeilen.Where(zeile => zeile.StartsWith("access-control-", StringComparison.OrdinalIgnoreCase)), Is.Empty);
        Assert.That(fremd.Kopfzeilen, Has.Some.StartsWith("x-content-type-options: nosniff").IgnoreCase);
        Assert.That(PersonenApi.Treffer(suche).Select(treffer => treffer["kuerzel"].GetString()), Is.EqualTo(new[] { "suche" }), "die Person suche ist auffindbar, nie 405");
        Assert.That(await verzeichnis.ZaehleBestandAsync(), Is.EqualTo(bestand));
    }

    private static bool Enthaelt(Rohantwort antwort, string text) => Rumpf(antwort).Contains(text, StringComparison.Ordinal);

    private static string Rumpf(Rohantwort antwort) => System.Text.Encoding.UTF8.GetString(antwort.Koerper);

    private static IEnumerable<string> Namen(Apiantwort antwort) => PersonenApi.Eintraege(antwort).Select(eintrag => eintrag["name"].GetString() ?? "");

    private static IEnumerable<string> Kuerzel(Apiantwort antwort) => PersonenApi.Eintraege(antwort).Select(Kuerzel);

    private static string Kuerzel(IReadOnlyDictionary<string, JsonElement> eintrag) => eintrag["kuerzel"].GetString() ?? "";
}
