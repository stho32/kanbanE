using KanbanE.AcceptanceTests.Testsprache.Benutzerverwaltung;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzerverwaltung;

[TestFixture]
[Category("Akzeptanz")]
public class BenutzerAuflistenApiTests
{
    [Test]
    public async Task Wenn_der_superadmin_45_benutzer_zu_40_liest_dann_zwei_seiten_nach_name_mit_genau_fuenf_feldern_und_zustand()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        var jb = await verwaltung.WennDerSuperadminJbAnlegtAsync();
        await verwaltung.GegebenNummerierteBenutzerAsync("Nutzer", "n", 42);

        var seite1 = await verwaltung.WennDerSuperadminDieListeLiestAsync("?proSeite=40");
        var seite2 = await verwaltung.WennDerSuperadminDieListeLiestAsync("?proSeite=40&seite=2");
        var seite3 = await verwaltung.WennDerSuperadminDieListeLiestAsync("?proSeite=40&seite=3");

        Assert.That(jb.Status, Is.EqualTo(201), jb.Inhalt);
        Assert.That((seite1.Status, seite2.Status, seite3.Status), Is.EqualTo((200, 200, 200)), seite1.Inhalt);
        Assert.That(BenutzerverwaltungApi.Feldnamen(seite1), Is.EqualTo(new[] { "eintraege", "seite", "proSeite", "gesamt" }));
        Assert.That((BenutzerverwaltungApi.Zahl(seite1, "seite"), BenutzerverwaltungApi.Zahl(seite1, "proSeite"), BenutzerverwaltungApi.Zahl(seite1, "gesamt")),
            Is.EqualTo((1, 40, 45)));
        var namen1 = BenutzerverwaltungApi.Eintraege(seite1).Select(eintrag => eintrag["name"]).ToList();
        var namen2 = BenutzerverwaltungApi.Eintraege(seite2).Select(eintrag => eintrag["name"]).ToList();
        var nutzer = Enumerable.Range(1, 42).Select(nummer => $"Nutzer {nummer:00}").ToList();
        Assert.That(namen1, Is.EqualTo(new[] { "Jonas Bauer", "mi" }.Concat(nutzer.Take(38))));
        Assert.That(namen2, Is.EqualTo(nutzer.Skip(38).Append("Superadmin")));
        Assert.That(BenutzerverwaltungApi.Eintraege(seite3), Is.Empty);
        Assert.That(BenutzerverwaltungApi.Zahl(seite3, "gesamt"), Is.EqualTo(45));
        string[] eintragsfelder = ["kuerzel", "name", "anmeldename", "zustand", "angelegtAm", "istSuperadmin"];
        var alle = BenutzerverwaltungApi.Eintraege(seite1).Concat(BenutzerverwaltungApi.Eintraege(seite2)).ToList();
        Assert.That(alle, Has.Count.EqualTo(45), "Positivkontrolle: alle 45 Einträge gesehen");
        Assert.That(alle.Where(eintrag => !eintrag.Keys.Order().SequenceEqual(eintragsfelder.Order())), Is.Empty, "jeder Eintrag hat genau die sechs Felder");
        Assert.That(alle.Where(eintrag => eintrag["istSuperadmin"] == "True").Select(eintrag => eintrag["kuerzel"]), Is.EqualTo(new[] { "sa" }), "genau ein Superadmin");
        Assert.That(alle.Single(eintrag => eintrag["kuerzel"] == "jb")["zustand"], Is.EqualTo("muss-passwort-aendern"));
        Assert.That(alle.Single(eintrag => eintrag["kuerzel"] == "sa")["zustand"], Is.EqualTo("aktiv"));
        Assert.That(alle.Single(eintrag => eintrag["kuerzel"] == "sa")["anmeldename"], Is.EqualTo("superadmin"));
        Assert.That(seite1.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store"));
        Assert.That(seite1.Kopfzeilen, Has.None.StartWith("etag:"));
    }

    [Test]
    public async Task Wenn_ohne_gueltige_sitzung_gelesen_wird_dann_401_mit_gleichem_rumpf_in_allen_varianten()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        var abgemeldet = await verwaltung.MeldeMiAbUndHoleAltesCookieAsync();
        string?[] cookies = [null, "", "__Host-kanbanE-sitzung=", "__Host-kanbanE-sitzung=kaputt%%", abgemeldet,
            "__Host-kanbanE-sitzung=" + new string('a', 43)];

        var antworten = new List<Apiantwort>();
        foreach (var cookie in cookies)
        {
            antworten.Add(await verwaltung.WennMitCookieDieListeGelesenWirdAsync(cookie));
        }

        Assert.That(antworten.Select(antwort => (antwort.Status, antwort.Inhalt)).Distinct(),
            Is.EqualTo(new[] { (401, "{\"fehler\":\"anmeldung.erforderlich\"}") }));
        var mitSuperadmin = await verwaltung.WennDerSuperadminDieListeLiestAsync();
        Assert.That(mitSuperadmin.Status, Is.EqualTo(200), "Positivkontrolle: mit Sitzung des Superadmins liest die Liste");
    }

    [Test]
    public async Task Wenn_mi_die_liste_in_jeder_form_liest_dann_403_recht_fehlt_vor_der_form_mit_gleichem_rumpf_und_einer_protokollzeile_je_abweisung()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        string[] abfragen = ["", "?q=a", "?seite=2", "?proSeite=100", "?seite=0", "?proSeite=101", "?q=" + new string('a', 65), "?q=%00",
            "?seite=abc", "?q=a&q=b", "?benutzer=sa", "?admin=true", "?istSuperadmin=true"];

        var antworten = new List<Apiantwort>();
        foreach (var abfrage in abfragen)
        {
            antworten.Add(await verwaltung.WennMiDieListeLiestAsync(abfrage));
        }

        antworten.Add(await verwaltung.WennMiDieListeLiestAsync("", [new("X-Forwarded-User", "sa")]));
        antworten.Add(await verwaltung.WennMiDieListeLiestAsync("", [new("X-Superadmin", "1")]));
        antworten.Add(await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Get, BenutzerverwaltungApi.Listenweg, "{\"istSuperadmin\":true}",
            "application/json", verwaltung.CookieVonMi)));
        var protokoll = await verwaltung.ProtokollNachAbweisungenAsync(antworten.Count);

        Assert.That(antworten.Select(antwort => (antwort.Status, antwort.Inhalt)).Distinct(), Is.EqualTo(new[] { (403, "{\"fehler\":\"recht.fehlt\"}") }));
        var abweisungen = protokoll.Where(zeile => zeile.Ereignis == "benutzer.verwaltung-abgewiesen").Select(zeile => zeile.Text("grund")).ToList();
        Assert.That(abweisungen, Is.EqualTo(Enumerable.Repeat("kein-recht", antworten.Count)));
    }

    [Test]
    public async Task Wenn_der_superadmin_eine_ungueltige_form_sendet_dann_400_mit_dem_code_und_nur_dem_code_im_rumpf_und_die_grenzen_gelten()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        var ungueltig = new (string Abfrage, string Code)[]
        {
            ("?seite=0", "lesen.seite-ungueltig"), ("?seite=-1", "lesen.seite-ungueltig"), ("?seite=1.5", "lesen.seite-ungueltig"),
            ("?seite=1e1", "lesen.seite-ungueltig"), ("?seite=abc", "lesen.seite-ungueltig"), ("?seite=", "lesen.seite-ungueltig"),
            ("?seite=%201", "lesen.seite-ungueltig"), ("?seite=%EF%BC%92", "lesen.seite-ungueltig"),
            ("?seite=99999999999999999999", "lesen.seite-ungueltig"), ("?seite=2147483648", "lesen.seite-ungueltig"),
            ("?seite=1&seite=2", "lesen.seite-ungueltig"),
            ("?proSeite=0", "lesen.pro-seite-ungueltig"), ("?proSeite=-1", "lesen.pro-seite-ungueltig"), ("?proSeite=101", "lesen.pro-seite-ungueltig"),
            ("?proSeite=abc", "lesen.pro-seite-ungueltig"), ("?proSeite=", "lesen.pro-seite-ungueltig"),
            ("?q=" + new string('a', 65), "lesen.suche-ungueltig"), ("?q=a%00b", "lesen.suche-ungueltig"), ("?q=a%1Bb", "lesen.suche-ungueltig"),
            ("?q=a&q=b", "lesen.suche-ungueltig"), ("?q=a&Q=b", "lesen.suche-ungueltig"),
            ("?q=" + new string('a', 65) + "&seite=0&proSeite=101", "lesen.suche-ungueltig")
        };
        var gueltig = new[] { "?q=" + new string('a', 64), "?proSeite=100", "?proSeite=1", "?q=", "?q=%20bauer%20", "?seite=2147483647&proSeite=100" };

        var abweisungen = new List<(Apiantwort Antwort, string Code)>();
        foreach (var (abfrage, code) in ungueltig)
        {
            abweisungen.Add((await verwaltung.WennDerSuperadminDieListeLiestAsync(abfrage), code));
        }

        var erfolge = new List<Apiantwort>();
        foreach (var abfrage in gueltig)
        {
            erfolge.Add(await verwaltung.WennDerSuperadminDieListeLiestAsync(abfrage));
        }

        var protokoll = await verwaltung.ProtokollNachAbweisungenAsync(ungueltig.Length);

        foreach (var (antwort, code) in abweisungen)
        {
            Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((400, $"{{\"fehler\":\"{code}\"}}")));
        }

        Assert.That(erfolge.Select(antwort => antwort.Status), Is.All.EqualTo(200));
        Assert.That(BenutzerverwaltungApi.Eintraege(erfolge[^1]), Is.Empty, "die Seite int.MaxValue ist leer, nie ein Überlauf");
        var gruende = protokoll.Where(zeile => zeile.Ereignis == "benutzer.verwaltung-abgewiesen").Select(zeile => zeile.Text("grund")).ToList();
        Assert.That(gruende, Is.EqualTo(Enumerable.Repeat("ungueltig", ungueltig.Length)));
    }

    [Test]
    public async Task Wenn_der_superadmin_die_Leseform_prueft_dann_gelten_Suchvorrang_und_kanonische_Zahlen()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();

        var seite = await verwaltung.WennDerSuperadminDieListeLiestAsync("?seite=01");
        var proSeite = await verwaltung.WennDerSuperadminDieListeLiestAsync("?proSeite=040");
        var suche = await verwaltung.WennDerSuperadminDieListeLiestAsync("?q=a%07b&seite=0");
        var gueltig = await verwaltung.WennDerSuperadminDieListeLiestAsync("?seite=1&proSeite=40");

        using (Assert.EnterMultipleScope())
        {
            Assert.That((seite.Status, seite.Inhalt), Is.EqualTo((400, """{"fehler":"lesen.seite-ungueltig"}""")));
            Assert.That((proSeite.Status, proSeite.Inhalt), Is.EqualTo((400, """{"fehler":"lesen.pro-seite-ungueltig"}""")));
            Assert.That((suche.Status, suche.Inhalt), Is.EqualTo((400, """{"fehler":"lesen.suche-ungueltig"}""")));
            Assert.That(gueltig.Status, Is.EqualTo(200), gueltig.Inhalt);
        }
    }

    [Test]
    public async Task Wenn_ein_key_die_liste_liest_dann_ist_sie_ein_sitzungsweg_auch_beim_superadmin_und_ein_falscher_key_gewinnt_gegen_das_cookie()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        var (keyVonMi, keyDesSuperadmins) = await verwaltung.GegebenKeysVonMiUndDemSuperadminAsync();

        var mitKeyVonMi = await verwaltung.WennMitKeyDieListeGelesenWirdAsync(keyVonMi);
        var mitKeyDesSuperadmins = await verwaltung.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins);
        var cookieUndFalscherKey = await verwaltung.WennMitKeyDieListeGelesenWirdAsync(
            Testsprache.Benutzerverwaltung.Benutzerverwaltung.ErfundenerKey(keyDesSuperadmins), verwaltung.CookieDesSuperadmins);
        var positivkontrolle = await verwaltung.WennDerSuperadminDieListeLiestAsync();

        foreach (var antwort in new[] { mitKeyVonMi, mitKeyDesSuperadmins })
        {
            Assert.That((antwort.Status, BenutzerverwaltungApi.Fehlercode(antwort)), Is.EqualTo((403, "anmeldung.sitzung-erforderlich")), antwort.Inhalt);
            Assert.That(antwort.Inhalt, Does.Not.Contain("eintraege"));
        }

        Assert.That((cookieUndFalscherKey.Status, BenutzerverwaltungApi.Fehlercode(cookieUndFalscherKey)), Is.EqualTo((401, "anmeldung.erforderlich")));
        Assert.That(positivkontrolle.Status, Is.EqualTo(200), "Positivkontrolle: dieselbe Liste liest der Superadmin mit der Sitzung");
        var protokoll = await verwaltung.ProtokollNachAbweisungenAsync(0);
        Assert.That(protokoll.Count(zeile => zeile.Ereignis == "benutzer.aufgelistet"), Is.EqualTo(1), "nur das Lesen mit der Sitzung hat die Liste gelesen");
    }

    [Test]
    public async Task Wenn_eine_andere_methode_oder_ein_anderer_pfad_benutzt_wird_dann_nie_die_liste()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        var methoden = new List<Apiantwort>();
        foreach (var methode in new[] { HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete })
        {
            methoden.Add(await verwaltung.SendeAsync(new Apianfrage(methode, BenutzerverwaltungApi.Listenweg, Cookie: verwaltung.CookieDesSuperadmins)));
            methoden.Add(await verwaltung.SendeAsync(new Apianfrage(methode, BenutzerverwaltungApi.Listenweg, Cookie: verwaltung.CookieVonMi)));
        }

        var kopfAlsMi = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Head, BenutzerverwaltungApi.Listenweg, Cookie: verwaltung.CookieVonMi));
        var ueberschrieben = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Post, BenutzerverwaltungApi.Listenweg + "?_method=GET", "{}",
            "application/json", verwaltung.CookieDesSuperadmins, Zusatzkoepfe: [new("X-HTTP-Method-Override", "GET"), new("X-Method-Override", "GET")]));
        string[] pfade = ["/api/benutzer/", "//api/benutzer", "/API/BENUTZER", "/api/benutzer/.", "/api/benutzer%2F", "/api/benutzer;x",
            "/api/benutzer.json", "/api/benutzer?", "/api/Benutzer/%2e"];
        var pfadantworten = new List<Apiantwort>();
        foreach (var pfad in pfade)
        {
            pfadantworten.Add(await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Get, pfad, Cookie: verwaltung.CookieVonMi)));
            pfadantworten.Add(await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Get, pfad)));
        }

        var punktantworten = pfadantworten.Where((_, nummer) => pfade[nummer / 2] is "/api/benutzer/." or "/api/Benutzer/%2e").ToArray();
        Assert.That(punktantworten, Has.Length.EqualTo(4), "Positivkontrolle: zwei Punktziele, je mit und ohne Anmeldung");
        Assert.That(punktantworten.Select(antwort => (antwort.Status, antwort.Inhalt)), Is.All.EqualTo((400, "{\"fehler\":\"pfad.ungueltig\"}")), "ein Punktsegment erreicht nie die Liste");
        Assert.That(methoden.Select(antwort => antwort.Status), Is.All.AnyOf(404, 405));
        Assert.That(methoden.Where(antwort => antwort.Inhalt.Contains("anmeldename", StringComparison.Ordinal)), Is.Empty);
        Assert.That(kopfAlsMi.Status, Is.AnyOf(403, 404, 405));
        Assert.That(ueberschrieben.Status, Is.EqualTo(400), "das Überschreiben der Methode ist ohne Wirkung: es bleibt ein Anlegen");
        var jsonErfolge = pfadantworten.Where(antwort => antwort.Status is >= 200 and < 300
            && antwort.Kopfzeilen.Any(kopf => kopf.StartsWith("content-type: application/json", StringComparison.Ordinal)));
        Assert.That(jsonErfolge, Is.Empty, "eine Pfadvariante liefert nie eine JSON-Antwort mit Erfolg (die Startseite als HTML ist kein Datenweg)");
        Assert.That(pfadantworten.Where(antwort => antwort.Inhalt.Contains("eintraege", StringComparison.Ordinal)), Is.Empty);
        var mitRecht = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Get, "/API/BENUTZER", Cookie: verwaltung.CookieDesSuperadmins));
        Assert.That(mitRecht.Inhalt, Does.Contain("eintraege"), "Positivkontrolle: dieselbe Pfadvariante liefert dem Superadmin die Liste");
    }

    [Test]
    public async Task Wenn_eine_fremde_seite_die_liste_oder_die_suche_liest_dann_erlaubt_kein_kopf_das_lesen_und_callback_ist_ohne_wirkung()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        var fremd = new Apianfrage(HttpMethod.Get, BenutzerverwaltungApi.Listenweg + "?callback=f", Cookie: verwaltung.CookieDesSuperadmins,
            Herkunft: "https://boese.example", AbrufStelle: "cross-site");
        var fremdeSuche = fremd with { Pfad = BenutzerverwaltungApi.Suchweg + "?q=j&callback=f" };
        var vorab = new Apianfrage(HttpMethod.Options, BenutzerverwaltungApi.Listenweg, Herkunft: "https://boese.example",
            Zusatzkoepfe: [new("Access-Control-Request-Method", "GET")]);
        var eigene = new Apianfrage(HttpMethod.Get, BenutzerverwaltungApi.Listenweg + "?callback=f", Cookie: verwaltung.CookieDesSuperadmins);

        var antworten = new[] { await verwaltung.SendeAsync(fremd), await verwaltung.SendeAsync(fremdeSuche), await verwaltung.SendeAsync(vorab) };
        var eigeneAntwort = await verwaltung.SendeAsync(eigene);

        Assert.That(antworten.SelectMany(antwort => antwort.Kopfzeilen), Has.None.StartWith("access-control-"));
        Assert.That(eigeneAntwort.Status, Is.EqualTo(200), "Positivkontrolle");
        Assert.That(eigeneAntwort.Inhalt, Does.StartWith("{"));
        Assert.That(eigeneAntwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"));
        Assert.That(eigeneAntwort.Kopfzeilen, Has.Some.EqualTo("x-content-type-options: nosniff"));
    }

    [Test]
    public async Task Wenn_eine_marke_als_suchtext_oder_anmeldename_unterwegs_ist_dann_steht_sie_in_keiner_protokollzeile()
    {
        const string marke = "Marke-Suche-188";
        const string loginmarke = "marke-login-188";
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.GegebenDieBenutzerAsync(new Verzeichniseintrag("ml", "Marlene Login", loginmarke));
        var zuLang = marke + new string('x', 65 - marke.Length);

        var antworten = new[]
        {
            await verwaltung.WennDerSuperadminDieListeLiestAsync("?q=" + marke), await verwaltung.WennDerSuperadminDieListeLiestAsync("?q=" + zuLang),
            await verwaltung.WennMiDieListeLiestAsync("?q=" + marke), await verwaltung.WennMiSuchtAsync("?q=" + marke),
            await verwaltung.WennMiSuchtAsync("?q=" + zuLang), await verwaltung.WennDerSuperadminDieListeLiestAsync(""),
            await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/benutzer/" + marke, Cookie: verwaltung.CookieVonMi))
        };
        await verwaltung.ProtokollNachAbweisungenAsync(3);

        Assert.That(verwaltung.GesendeteAnfragen.Count(anfrage => anfrage.Pfad.Contains(marke, StringComparison.Ordinal)), Is.EqualTo(6),
            "Positivkontrolle: die Marke steht in den gesendeten Aufrufen");
        Assert.That(antworten[5].Inhalt, Does.Contain(loginmarke), "Positivkontrolle: der Anmeldename steht in der Liste");
        var protokoll = verwaltung.Konsolenausgabe().Concat(verwaltung.RoheDateizeilen())
            .Select(zeile => zeile.Replace("suche", "", StringComparison.Ordinal)).ToList();
        Assert.That(protokoll, Has.Some.Contains("benutzer.verwaltung-abgewiesen"), "Positivkontrolle: das Protokoll wurde gelesen");
        var teile = Enumerable.Range(0, marke.Length - 3).Select(anfang => marke.Substring(anfang, 4)).ToList();
        Assert.That(protokoll.Where(zeile => teile.Any(teil => zeile.Contains(teil, StringComparison.Ordinal))), Is.Empty);
        Assert.That(protokoll.Where(zeile => zeile.Contains(loginmarke, StringComparison.Ordinal) || zeile.Contains("q=", StringComparison.Ordinal)), Is.Empty);
        Assert.That(antworten.Where(antwort => antwort.Status >= 400 && antwort.Inhalt.Contains(marke, StringComparison.Ordinal)), Is.Empty);
    }
}
