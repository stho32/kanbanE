using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Benutzerverwaltung.Benutzerverwaltung;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzerverwaltung;

// R00037 Kriterien 1 bis 4 über den API-Treiber gegen das echte Programm (Matrix I1–I11, I13, I14, F7).
[TestFixture]
[Category("Akzeptanz")]
public class BenutzerLoeschenApiTests
{
    private const string Unbekannt = "{\"fehler\":\"anmeldung.erforderlich\"}";

    [Test]
    public async Task Wenn_der_Superadmin_tk_loescht_dann_enden_Sitzungen_Keys_und_Anmeldung_und_die_Keyzeilen_bleiben()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        var tk = await verwaltung.GegebenTkMitZweiSitzungenZweiKeysAltsystemUndEntwicklungAsync();
        var vorher = new[]
        {
            await verwaltung.FrageWerAsync(tk.ErsteSitzung), await verwaltung.FrageWerAsync(tk.ZweiteSitzung),
            await verwaltung.FrageWerAsync(null, tk.KeyFactory), await verwaltung.FrageWerAsync(null, tk.KeySkript)
        };

        var geloescht = await verwaltung.WennDerSuperadminLoeschtAsync(Tk);

        Assert.That(vorher.Select(antwort => antwort.Status), Is.All.EqualTo(200), "Positivkontrolle: vor dem Löschen gilt jeder Zugang");
        Assert.That(geloescht.Status, Is.EqualTo(200), geloescht.Inhalt);
        Assert.That(geloescht.Inhalt, Is.EqualTo("""{"kuerzel":"tk","verwaisteBoards":[{"slug":"altsystem","titel":"Altsystem"}]}"""));
        var cookies = new[] { await verwaltung.FrageWerAsync(tk.ErsteSitzung), await verwaltung.FrageWerAsync(tk.ZweiteSitzung) };
        var erfundenesCookie = await verwaltung.FrageWerAsync("__Host-kanbanE-sitzung=" + new string('a', 43));
        Assert.That(cookies.Select(antwort => (antwort.Status, antwort.Inhalt)), Is.All.EqualTo((erfundenesCookie.Status, erfundenesCookie.Inhalt)));
        Assert.That(erfundenesCookie.Status, Is.EqualTo(401));
        var keys = new[] { await verwaltung.FrageWerAsync(null, tk.KeyFactory), await verwaltung.FrageWerAsync(null, tk.KeySkript) };
        var erfundenerKey = await verwaltung.FrageWerAsync(null, ErfundenerKey(tk.KeyFactory));
        Assert.That(keys.Select(antwort => (antwort.Status, antwort.Inhalt)), Is.All.EqualTo((erfundenerKey.Status, erfundenerKey.Inhalt)));
        Assert.That(erfundenerKey.Status, Is.EqualTo(401));
        Assert.That((await verwaltung.ZahlDerKeyzeilenVonTkAsync(), await verwaltung.ZahlDerGueltigenKeysVonTkAsync()), Is.EqualTo((2, 0)),
            "beide Key-Zeilen bleiben, keine ist gültig");
        var richtig = await verwaltung.MeldeMitPasswortAnAsync(AnmeldenameVonTk, PasswortVonTk);
        var erfunden = await verwaltung.MeldeMitPasswortAnAsync("niemand-21", PasswortVonTk);
        Assert.That((richtig.Status, richtig.Inhalt, richtig.GesetzteCookies.Length), Is.EqualTo((erfunden.Status, erfunden.Inhalt, 0)));
        Assert.That(VergleichbareKoepfe(richtig), Is.EqualTo(VergleichbareKoepfe(erfunden)), "Kopfzeilen gleich bis auf Datum und Länge");
    }

    [Test]
    public async Task Wenn_tk_geloescht_wird_dann_endet_sein_offener_Strom_spaetestens_am_naechsten_Herzschlag()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        var tk = await verwaltung.GegebenTkMitZweiSitzungenZweiKeysAltsystemUndEntwicklungAsync();

        await verwaltung.DannEndetDerOffeneStromVonTkNachDemLoeschenAsync(tk.ErsteSitzung);
    }

    [Test]
    public async Task Wenn_tk_geloescht_ist_dann_hat_er_keine_Rechte_die_Spur_bleibt_und_der_Superadmin_verwaltet_Altsystem()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.GegebenTkMitZweiSitzungenZweiKeysAltsystemUndEntwicklungAsync();
        var personVorher = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Get, PersonenApi.Suchweg + "?q=tk", Cookie: verwaltung.CookieVonMi));

        await verwaltung.WennDerSuperadminLoeschtAsync(Tk);

        var rechte = await verwaltung.SendeAsync(RechteApi.Liste("entwicklung", verwaltung.CookieVonMi));
        Assert.That(RechteApi.Rechte(rechte).Select(recht => recht["kuerzel"]), Is.EqualTo(new[] { "mi" }));
        Assert.That((await verwaltung.ZahlDerEntzuegeAufAsync("altsystem"), await verwaltung.ZahlDerEntzuegeAufAsync("entwicklung")), Is.EqualTo((1, 1)));
        var info = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/boards/altsystem/info", Cookie: verwaltung.CookieDesSuperadmins,
            Accept: "application/json"));
        Assert.That(info.Status, Is.EqualTo(200), info.Inhalt);
        Assert.That(info.Inhalt, Does.Contain("\"kuerzel\":\"tk\"").And.Contain("\"name\":\"Tom Klein\""), "der letzte Änderer bleibt lesbar");
        var personNachher = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Get, PersonenApi.Suchweg + "?q=tk", Cookie: verwaltung.CookieVonMi));
        Assert.That(personVorher.Inhalt, Does.Contain("\"kuerzel\":\"tk\""), "Positivkontrolle: vor dem Löschen findet die Personensuche tk");
        Assert.That(personNachher.Inhalt, Does.Not.Contain("\"kuerzel\":\"tk\""));
        var personen = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Get, PersonenApi.Listenweg, Cookie: verwaltung.CookieVonMi));
        Assert.That(personen.Inhalt, Does.Contain("\"kuerzel\":\"tk\""), "die Personenliste führt tk weiter");
        var sa = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/boards/altsystem", Cookie: verwaltung.CookieDesSuperadmins));
        var mi = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/boards/altsystem", Cookie: verwaltung.CookieVonMi));
        Assert.That((sa.Status, mi.Status), Is.EqualTo((200, 404)));
    }

    [Test]
    public async Task Wenn_jemand_ohne_Recht_loescht_dann_greifen_die_Abweisungen_in_ihrer_Reihenfolge_und_nichts_aendert_sich()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.WennDerSuperadminJbAnlegtAsync();
        var (keyVonMi, keyDesSuperadmins) = await verwaltung.GegebenKeysVonMiUndDemSuperadminAsync();

        var ohneSitzung = await verwaltung.SendeAsync(BenutzerverwaltungApi.Loeschen("jb", null));
        var keySuperadmin = await verwaltung.SendeAsync(BenutzerverwaltungApi.Loeschen("jb", null, keyDesSuperadmins));
        var keyMitCookie = await verwaltung.SendeAsync(BenutzerverwaltungApi.Loeschen("jb", verwaltung.CookieDesSuperadmins, keyDesSuperadmins));
        var keyMi = await verwaltung.SendeAsync(BenutzerverwaltungApi.Loeschen("jb", null, keyVonMi));
        var miJb = await verwaltung.WennMiLoeschtAsync("jb");
        var miSich = await verwaltung.WennMiLoeschtAsync(Mi);
        var miUnbekannt = await verwaltung.WennMiLoeschtAsync("zz");
        var miSuperadmin = await verwaltung.WennMiLoeschtAsync("sa");
        var fremdeHerkunft = await verwaltung.SendeAsync(BenutzerverwaltungApi.Loeschen("jb", verwaltung.CookieDesSuperadmins,
            herkunft: "https://fremd.example"));

        Assert.That((ohneSitzung.Status, ohneSitzung.Inhalt), Is.EqualTo((401, Unbekannt)));
        foreach (var antwort in new[] { keySuperadmin, keyMitCookie, keyMi })
        {
            Assert.That((antwort.Status, BenutzerverwaltungApi.Fehlercode(antwort)), Is.EqualTo((403, "anmeldung.sitzung-erforderlich")));
        }

        foreach (var antwort in new[] { miJb, miSich, miUnbekannt, miSuperadmin })
        {
            Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((403, "{\"fehler\":\"recht.fehlt\"}")), "mi erfährt nichts über das Ziel");
        }

        Assert.That((fremdeHerkunft.Status, BenutzerverwaltungApi.Fehlercode(fremdeHerkunft)), Is.EqualTo((403, "herkunft.unzulaessig")));
        Assert.That(await verwaltung.ZahlAsync("SELECT COUNT(*) FROM dbo.Benutzer WHERE GeloeschtAm IS NOT NULL;"), Is.EqualTo(0));
        Assert.That((await verwaltung.WennDerSuperadminLoeschtAsync("jb")).Status, Is.EqualTo(200), "Positivkontrolle: der Superadmin löscht jb");
    }

    [Test]
    public async Task Wenn_der_Superadmin_sich_ein_unbekanntes_oder_ein_geloeschtes_Kuerzel_loescht_dann_404_oder_409_ohne_Aenderung()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.WennDerSuperadminJbAnlegtAsync();

        var superadmin = new[] { "sa", "SA", "%73a" };
        var superadminAntworten = new List<Apiantwort>();
        foreach (var pfad in superadmin)
        {
            superadminAntworten.Add(await verwaltung.WennDerSuperadminLoeschtAsync(pfad));
        }

        var unbekannte = new[] { "zz", "j%20b", "abcdefghi", "..%2Fsa", "jb;x" };
        var unbekannteAntworten = new List<Apiantwort>();
        foreach (var pfad in unbekannte)
        {
            unbekannteAntworten.Add(await verwaltung.WennDerSuperadminLoeschtAsync(pfad));
        }

        var nullzeichen = await verwaltung.WennDerSuperadminLoeschtAsync("jb%00");
        var erstes = await verwaltung.WennDerSuperadminLoeschtAsync("JB");
        var verlaufNachErstem = await verwaltung.ZahlAsync("SELECT COUNT(*) FROM dbo.BenutzerEreignis WHERE Art = 'benutzer.geloescht';");
        var zweites = await verwaltung.WennDerSuperadminLoeschtAsync("jb");

        Assert.That(superadminAntworten.Select(antwort => (antwort.Status, antwort.Inhalt)),
            Is.All.EqualTo((409, "{\"fehler\":\"benutzer.superadmin-nicht-loeschbar\"}")));
        Assert.That(unbekannteAntworten.Select(antwort => (antwort.Status, antwort.Inhalt)), Is.All.EqualTo((404, "{\"fehler\":\"benutzer.unbekannt\"}")),
            string.Join(" | ", unbekannteAntworten.Select(antwort => antwort.Status)));
        Assert.That(nullzeichen.Status, Is.EqualTo(400), "ein Nullzeichen im Pfad weist schon der Webserver ab, vor jedem Weg");
        Assert.That(erstes.Status, Is.EqualTo(200), erstes.Inhalt);
        Assert.That(erstes.Inhalt, Is.EqualTo("""{"kuerzel":"jb","verwaisteBoards":[]}"""));
        Assert.That((zweites.Status, zweites.Inhalt), Is.EqualTo((409, "{\"fehler\":\"benutzer.geloescht\"}")));
        Assert.That(await verwaltung.ZahlAsync("SELECT COUNT(*) FROM dbo.BenutzerEreignis WHERE Art = 'benutzer.geloescht';"),
            Is.EqualTo(verlaufNachErstem).And.EqualTo(1), "das zweite Löschen schreibt nichts");
        Assert.That(await verwaltung.ZahlAsync("SELECT COUNT(*) FROM dbo.Benutzer WHERE IstSuperadmin = 1 AND GeloeschtAm IS NULL;"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_Benutzer_suche_heisst_dann_trifft_nur_sein_Pfad_und_Methodentricks_und_Koerper_loeschen_nichts()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.WennDerSuperadminJbAnlegtAsync();
        var ohneSuche = await verwaltung.WennDerSuperadminLoeschtAsync("suche");
        var angelegt = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Post, BenutzerverwaltungApi.Listenweg,
            BenutzerAnlegen.AngabenAlsJson("suche-login", "suche", "Suche Person", "Startpasswort-2026"), "application/json",
            verwaltung.CookieDesSuperadmins));

        var getMitMethode = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/benutzer/jb?_method=DELETE",
            Cookie: verwaltung.CookieDesSuperadmins));
        var postMitUeberschreibung = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/benutzer/jb", "{}", "application/json",
            verwaltung.CookieDesSuperadmins, Zusatzkoepfe: [new("X-HTTP-Method-Override", "DELETE")]));
        var suche = await verwaltung.SendeAsync(BenutzerverwaltungApi.Suche("?q=jon", verwaltung.CookieDesSuperadmins));
        var mitKoerper = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Delete, "/api/benutzer/suche", """{"kuerzel":"jb"}""",
            "application/json", verwaltung.CookieDesSuperadmins));

        Assert.That(ohneSuche.Status, Is.EqualTo(404), "ohne Benutzer „suche“ ist der Pfad unbekannt, nie die Suche");
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        Assert.That(getMitMethode.Status, Is.Not.EqualTo(200));
        Assert.That(postMitUeberschreibung.Status, Is.Not.EqualTo(200));
        Assert.That(suche.Status, Is.EqualTo(200), "die Suche bleibt die Suche");
        Assert.That(mitKoerper.Inhalt, Is.EqualTo("""{"kuerzel":"suche","verwaisteBoards":[]}"""), "nur das Kürzel im Pfad zählt");
        Assert.That(await verwaltung.ZahlAsync("""
            SELECT COUNT(*)
              FROM dbo.Benutzer b
              JOIN dbo.Person   p ON p.Id = b.PersonId
             WHERE b.GeloeschtAm IS NOT NULL;
            """), Is.EqualTo(1), "nur „suche“ ist gelöscht, jb nicht");
    }

    [Test]
    public async Task Wenn_tk_geloescht_ist_dann_bleiben_Kuerzel_und_Anmeldename_vergeben_und_tk_ist_fuer_Suche_und_Rechte_unbekannt()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.GegebenTkMitZweiSitzungenZweiKeysAltsystemUndEntwicklungAsync();
        var sucheVorher = await verwaltung.WennMiSuchtAsync("?q=tk");
        await verwaltung.WennDerSuperadminLoeschtAsync(Tk);

        var gleichesKuerzel = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Post, BenutzerverwaltungApi.Listenweg,
            BenutzerAnlegen.AngabenAlsJson("anderer-tk", Tk, "Tim Kurz", "Startpasswort-2026"), "application/json", verwaltung.CookieDesSuperadmins));
        var gleicherAnmeldename = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Post, BenutzerverwaltungApi.Listenweg,
            BenutzerAnlegen.AngabenAlsJson(AnmeldenameVonTk, "tk2", "Tim Kurz", "Startpasswort-2026"), "application/json",
            verwaltung.CookieDesSuperadmins));
        var sucheNachher = await verwaltung.WennMiSuchtAsync("?q=tk");
        var sucheName = await verwaltung.WennMiSuchtAsync("?q=Tom");
        var rechtGeloescht = await verwaltung.SendeAsync(RechteApi.Setze("entwicklung", Tk, RechteApi.Stufe("bearbeiten"), verwaltung.CookieVonMi));
        var rechtErfunden = await verwaltung.SendeAsync(RechteApi.Setze("entwicklung", "zz", RechteApi.Stufe("bearbeiten"), verwaltung.CookieVonMi));

        Assert.That((gleichesKuerzel.Status, BenutzerverwaltungApi.Fehlercode(gleichesKuerzel)), Is.EqualTo((409, "benutzer.kuerzel-vergeben")));
        Assert.That((gleicherAnmeldename.Status, BenutzerverwaltungApi.Fehlercode(gleicherAnmeldename)), Is.EqualTo((409, "benutzer.anmeldename-vergeben")));
        Assert.That(BenutzerverwaltungApi.Treffer(sucheVorher), Has.Count.EqualTo(1), "Positivkontrolle: vor dem Löschen findet mi tk");
        Assert.That((BenutzerverwaltungApi.Treffer(sucheNachher).Count, BenutzerverwaltungApi.Treffer(sucheName).Count), Is.EqualTo((0, 0)));
        Assert.That((rechtGeloescht.Status, rechtGeloescht.Inhalt), Is.EqualTo((404, "{\"fehler\":\"benutzer.unbekannt\"}")));
        Assert.That((rechtGeloescht.Status, rechtGeloescht.Inhalt), Is.EqualTo((rechtErfunden.Status, rechtErfunden.Inhalt)));
        Assert.That(await verwaltung.ZahlAsync("""
            SELECT COUNT(*)
              FROM dbo.BoardRecht r
              JOIN dbo.Benutzer b ON b.Id = r.BenutzerId
              JOIN dbo.Person   p ON p.Id = b.PersonId
             WHERE p.Kuerzel = N'tk';
            """), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_tk_geloescht_ist_dann_steht_er_zuletzt_in_der_Liste_mit_Loeschfeldern_bis_Altsystem_einen_Administrator_hat()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.GegebenTkMitZweiSitzungenZweiKeysAltsystemUndEntwicklungAsync();
        await verwaltung.WennDerSuperadminLoeschtAsync(Tk);

        var liste = await verwaltung.WennDerSuperadminDieListeLiestAsync("?proSeite=40");
        var gesucht = await verwaltung.WennDerSuperadminDieListeLiestAsync("?q=klein");
        var benannt = await verwaltung.SendeAsync(RechteApi.Setze("altsystem", Mi, RechteApi.Stufe("administrator"), verwaltung.CookieDesSuperadmins));
        var nachher = await verwaltung.WennDerSuperadminDieListeLiestAsync("?proSeite=40");

        var eintraege = BenutzerverwaltungApi.Eintraege(liste);
        Assert.That(eintraege.Select(eintrag => eintrag["kuerzel"]), Is.EqualTo(new[] { "mi", "sa", "tk" }), "aktive zuerst, der Gelöschte zuletzt");
        var tk = eintraege[2];
        Assert.That(tk.Keys.Order(), Is.EqualTo(new[] { "angelegtAm", "anmeldename", "geloeschtAm", "istSuperadmin", "kuerzel", "name", "verwaisteBoards", "zustand" }));
        Assert.That(tk["zustand"], Is.EqualTo("geloescht"));
        Assert.That(tk["verwaisteBoards"], Is.EqualTo("[{\"slug\":\"altsystem\",\"titel\":\"Altsystem\"}]"));
        Assert.That(eintraege.Take(2).Select(eintrag => eintrag.Count), Is.All.EqualTo(6), "aktive behalten genau die sechs Felder");
        Assert.That(BenutzerverwaltungApi.Eintraege(gesucht).Select(eintrag => eintrag["kuerzel"]), Is.EqualTo(new[] { "tk" }));
        Assert.That(benannt.Status, Is.EqualTo(200), benannt.Inhalt);
        Assert.That(BenutzerverwaltungApi.Eintraege(nachher)[2]["verwaisteBoards"], Is.EqualTo("[]"));
    }

    [Test]
    public async Task Wenn_tk_mit_einem_Markenwort_als_Anmeldename_geloescht_wird_dann_nennt_das_Protokoll_nur_das_Kuerzel()
    {
        await using var verwaltung = await Testsprache.Benutzerverwaltung.Benutzerverwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.GegebenTkMitZweiSitzungenZweiKeysAltsystemUndEntwicklungAsync();
        var markeVorher = ZeilenMitMarke(verwaltung);

        var geloescht = await verwaltung.WennDerSuperadminLoeschtAsync(Tk);

        Assert.That(geloescht.Status, Is.EqualTo(200));
        var zeilen = await WarteAufZeileAsync(verwaltung, "benutzer.geloescht");
        Assert.That(zeilen.Single(zeile => zeile.Ereignis == "benutzer.geloescht").Text("kuerzel"), Is.EqualTo(Tk));
        Assert.That(await verwaltung.ZahlAsync($"SELECT COUNT(*) FROM dbo.Benutzer WHERE Anmeldename = N'{AnmeldenameVonTk}';"), Is.EqualTo(1),
            "Positivkontrolle: die Marke steht in der Datenbank");
        Assert.That(ZeilenMitMarke(verwaltung), Is.EqualTo(markeVorher), "das Löschen schreibt keine Zeile mit dem Anmeldenamen");
        Assert.That(verwaltung.Konsolenausgabe().Where(zeile => zeile.Contains(NameVonTk, StringComparison.Ordinal)), Is.Empty);
    }

    private static async Task<IReadOnlyList<Testumgebung.Protokollzeile>> WarteAufZeileAsync(Testsprache.Benutzerverwaltung.Benutzerverwaltung verwaltung,
        string ereignis)
    {
        var ende = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < ende)
        {
            var zeilen = verwaltung.Konsolenprotokoll();
            if (zeilen.Any(zeile => zeile.Ereignis == ereignis))
            {
                return zeilen;
            }

            await Task.Delay(50);
        }

        return verwaltung.Konsolenprotokoll();
    }

    // Die Anmeldung von tk beim Aufbau protokolliert den Anmeldenamen (Bestand); gezählt wird, was das Löschen hinzufügt.
    private static int ZeilenMitMarke(Testsprache.Benutzerverwaltung.Benutzerverwaltung verwaltung) =>
        verwaltung.Konsolenausgabe().Concat(verwaltung.RoheDateizeilen()).Count(zeile => zeile.Contains(AnmeldenameVonTk, StringComparison.Ordinal));

    private static IEnumerable<string> VergleichbareKoepfe(Apiantwort antwort) =>
        antwort.Kopfzeilen.Where(zeile => !zeile.StartsWith("date:", StringComparison.Ordinal) && !zeile.StartsWith("content-length:", StringComparison.Ordinal));
}
