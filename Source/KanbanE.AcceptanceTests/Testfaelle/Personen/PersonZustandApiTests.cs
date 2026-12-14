using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// R00054 über das echte Programm (B0643, B0647; Angriffsmatrix I0134 K1–K3, A1–A13, P1–P9, K5–K8, H1, H3, H4): jede Abweisung mit
// Positivkontrolle desselben Wegs und der Prüfung „Zustand unverändert“ (Zeilenzahl und Prüfsumme je Tabelle).
[TestFixture]
[Category("Akzeptanz")]
public sealed class PersonZustandApiTests
{
    [Test]
    public async Task K1_K3_A2_A12_Wenn_mi_entw_stilllegt_und_jb_ihn_zurueckholt_dann_antwortet_der_Weg_ohne_Id_und_jeder_Wechsel_hinterlaesst_ein_Ereignis()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();

        var still = await welt.LegeStillAsync(welt.Mi, "entw");
        var standNachStilllegen = await welt.StandAsync();
        var zustaendigeNachStilllegen = await welt.ZustaendigeDerKarteAsync(PersonZustand.Karte);
        var nochmal = await welt.LegeStillAsync(welt.Mi, "entw");
        var standNachWiederholung = await welt.StandAsync();
        var zurueck = await welt.HoleZurueckAsync(welt.Jb, "entw");

        Assert.That(still.Status, Is.EqualTo(200), still.Inhalt);
        var felder = ZustandApi.Felder(still);
        Assert.That(felder.Keys, Is.EquivalentTo(new[] { "kuerzel", "name", "art", "zustand" }), "keine Id in der Antwort");
        Assert.That((felder["kuerzel"].GetString(), felder["name"].GetString(), felder["art"].GetString(), felder["zustand"].GetString()),
            Is.EqualTo(("entw", "Entwickler", "agent", "stillgelegt")));
        Assert.That(zustaendigeNachStilllegen, Is.EquivalentTo(new[] { "entw", "hk" }), "die Karte nennt entw weiter als zuständig");
        Assert.That(nochmal.Status, Is.EqualTo(200), "ein zweites Stilllegen antwortet wie ein Erfolg");
        Assert.That(nochmal.Inhalt, Is.EqualTo(still.Inhalt));
        Assert.That(standNachWiederholung, Is.EqualTo(standNachStilllegen), "das zweite Stilllegen ändert keine Tabelle");
        Assert.That(zurueck.Status, Is.EqualTo(200), "jb ist nur eingeladen und holt trotzdem einen Agenten zurück: kein Board-Recht nötig");
        Assert.That(ZustandApi.Felder(zurueck)["zustand"].GetString(), Is.EqualTo("aktiv"));
        Assert.That(await welt.EreignisseAsync(), Is.EqualTo("entw|person.stillgelegt|mi;entw|person.zurueckgeholt|jb"));
        Assert.That(await welt.ZustandDerPersonAsync("entw"), Is.EqualTo("entw|Entwickler|2|aktiv"));
        PruefeKoepfe(still);
        PruefeKoepfe(zurueck);
    }

    [Test]
    public async Task L1_L3_US1_US2_Wenn_entw_stillgelegt_wird_dann_bleiben_Karte_und_Board_gleich_die_Liste_nennt_den_Zustand_und_die_Suche_findet_entw_nicht()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        var karteVorher = await welt.KarteGelesenAsync(PersonZustand.Karte);
        var boardVorher = await welt.BoardGelesenAsync();
        var listeVorher = await welt.ListeAsync(welt.Mi);
        var sucheVorher = await welt.SucheAsync("ent");

        await welt.LegeStillAsync(welt.Mi, "entw");
        var listeNachher = await welt.ListeAsync(welt.Mi);
        var keyVonMi = await welt.KeyAsync(welt.Mi, "listenprobe");
        var listeMitKey = await welt.ListeAsync(null, keyVonMi);
        var sucheNachher = await welt.SucheAsync("ent");
        var karteStill = await welt.KarteGelesenAsync(PersonZustand.Karte);
        var boardStill = await welt.BoardGelesenAsync();
        var zustaendigeStill = await welt.ZustaendigeDerKarteAsync(PersonZustand.Karte);
        await welt.HoleZurueckAsync(welt.Mi, "entw");
        var sucheZurueck = await welt.SucheAsync("ent");
        var listeZurueck = await welt.ListeAsync(welt.Mi);

        Assert.That(sucheVorher, Is.EqualTo(new[] { "entw" }), "Positivkontrolle: vor dem Stilllegen findet die Suche entw");
        Assert.That(sucheNachher, Is.Empty);
        Assert.That(sucheZurueck, Is.EqualTo(new[] { "entw" }));
        Assert.That(listeNachher.Select(eintrag => eintrag.Kuerzel), Is.EqualTo(listeVorher.Select(eintrag => eintrag.Kuerzel)), "entw bleibt an seinem Platz");
        Assert.That(listeVorher.Where(eintrag => eintrag.Zustand == "stillgelegt").Select(eintrag => eintrag.Kuerzel), Is.EqualTo(new[] { "tk" }),
            "vorher ist nur die Person des gelöschten Benutzers stillgelegt");
        Assert.That(listeNachher.Where(eintrag => eintrag.Zustand == "stillgelegt").Select(eintrag => eintrag.Kuerzel).Order(), Is.EqualTo(new[] { "entw", "tk" }));
        Assert.That(listeMitKey, Is.EqualTo(listeNachher), "die Liste ist auch mit Key lesbar und nennt dort denselben Zustand");
        Assert.That(listeZurueck, Is.EqualTo(listeVorher));
        Assert.That(karteVorher, Does.Contain("\"entw\""), "Positivkontrolle: die Karte nennt entw");
        Assert.That(boardVorher, Does.Contain("\"entw\""), "Positivkontrolle: das Board nennt entw");
        const string entwAktiv = "\"kuerzel\":\"entw\",\"name\":\"Entwickler\",\"stillgelegt\":false";
        Assert.That(karteVorher, Does.Contain(entwAktiv), "Positivkontrolle: die Karte nennt entw vor dem Stilllegen als nicht stillgelegt (R00096)");
        Assert.That(karteStill, Is.EqualTo(karteVorher.Replace(entwAktiv, entwAktiv.Replace("false", "true"))),
            "solange entw stillgelegt ist, filtert kein Leseweg: die Karte nennt entw weiter, nur sein Feld stillgelegt folgt dem Zustand (R00096), sonst ist nichts anders");
        Assert.That(boardStill, Is.EqualTo(boardVorher), "solange entw stillgelegt ist, nennt das Board entw weiter");
        Assert.That(zustaendigeStill, Is.EquivalentTo(new[] { "entw", "hk" }));
        Assert.That(await welt.KarteGelesenAsync(PersonZustand.Karte), Is.EqualTo(karteVorher), "auch nach dem Zurückholen unverändert");
        Assert.That(await welt.BoardGelesenAsync(), Is.EqualTo(boardVorher));
    }

    [Test]
    public async Task L3_US2_Wenn_25_Personen_zu_ent_passen_und_5_stillgelegt_sind_dann_nennt_die_Suche_20_ohne_Stillgelegte_und_mehr_ist_falsch()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await welt.GegebenEntscheiderAsync(24);
        var vorher = await welt.SucheMitMehrAsync("ent");

        foreach (var kuerzel in new[] { "entw", "es1", "es2", "es3", "es4" })
        {
            Assert.That((await welt.LegeStillAsync(welt.Mi, kuerzel)).Status, Is.EqualTo(200));
        }

        var nachher = await welt.SucheMitMehrAsync("ent");
        await welt.HoleZurueckAsync(welt.Mi, "entw");
        var zurueck = await welt.SucheMitMehrAsync("ent");

        Assert.That((vorher.Kuerzel.Count, vorher.Mehr), Is.EqualTo((20, true)), "Positivkontrolle: 25 passen, 20 werden genannt, es gibt mehr");
        var erwartetAktive = Enumerable.Range(5, 20).Select(nummer => $"es{nummer}").ToList();
        Assert.That(nachher.Kuerzel, Is.EquivalentTo(erwartetAktive), "25 − 5: genau die 20 aktiven Treffer es5 bis es24, kein Stillgelegter darunter");
        Assert.That(nachher.Mehr, Is.False);
        Assert.That(zurueck.Kuerzel, Does.Contain("entw"), "nach dem Zurückholen findet die Suche entw wieder");
    }

    [Test]
    public async Task P8_Wenn_ein_Agent_das_Kuerzel_suche_traegt_dann_wechselt_nur_er_ueber_den_Zustandsweg_und_der_Suchweg_bleibt_lesbar()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await welt.GegebenEinePersonAsync("suche", "Sucher", "agent");
        var vorher = await welt.StandAsync();
        var suchtrefferVorher = await welt.SucheAsync("such");

        var still = await welt.LegeStillAsync(welt.Mi, "suche");

        Assert.That(suchtrefferVorher, Is.EqualTo(new[] { "suche" }), "Positivkontrolle: der Suchweg findet den Agenten vor dem Stilllegen");
        Assert.That(still.Status, Is.EqualTo(200), still.Inhalt);
        var felder = ZustandApi.Felder(still);
        Assert.That((felder["kuerzel"].GetString(), felder["zustand"].GetString()), Is.EqualTo(("suche", "stillgelegt")));
        Assert.That(await welt.ZustandDerPersonAsync("suche"), Does.EndWith("|stillgelegt").And.StartWith("suche|Sucher|2|"));
        Assert.That(await welt.ZustandDerPersonAsync("entw"), Is.EqualTo("entw|Entwickler|2|aktiv"), "kein anderer Agent wechselte");
        Assert.That(await welt.EreignisseAsync(), Is.EqualTo("suche|person.stillgelegt|mi"));
        Assert.That(await welt.SucheAsync("ent"), Is.EqualTo(new[] { "entw" }), "der Suchweg bleibt lesbar und nennt weiter die aktiven Treffer");
        Assert.That(await welt.SucheAsync("such"), Is.Empty, "der stillgelegte Agent steht nicht mehr in der Auswahl");
        Assert.That(await welt.StandAsync(), Is.Not.EqualTo(vorher), "Positivkontrolle: der Wechsel hat geschrieben");

        var zurueck = await welt.HoleZurueckAsync(welt.Mi, "suche");
        Assert.That(zurueck.Status, Is.EqualTo(200), zurueck.Inhalt);
        Assert.That(await welt.SucheAsync("such"), Is.EqualTo(new[] { "suche" }));
    }

    [Test]
    public async Task K4_L4_L5_L6_L7_Wenn_Stillgelegte_neu_zustaendig_werden_sollen_dann_400_mit_genau_den_gesendeten_Kuerzeln_und_nichts_wird_geschrieben()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await welt.LegeStillAsync(welt.Mi, "entw");
        await welt.LegeStillAsync(welt.Superadmin, "hk");
        var vorher = await welt.StandAsync();

        var eine = await welt.LegeAufgabeAnAsync(welt.Mi, "Testfall schreiben", "mi", "entw");
        var zwei = await welt.LegeAufgabeAnAsync(welt.Mi, "Zwei", "mi", "entw", "hk");
        var reihenfolge = await welt.LegeAufgabeAnAsync(welt.Mi, "Reihenfolge", "hk", "arch", "entw", "hk");
        var geloeschterBenutzer = await welt.LegeAufgabeAnAsync(welt.Mi, "Benutzer weg", "mi", "tk");
        var unbekanntVorStillgelegt = await welt.LegeAufgabeAnAsync(welt.Mi, "Gemischt", "zz", "entw");
        var ohneRecht = await welt.LegeAufgabeAnAsync(welt.Jb, "Ohne Recht", "entw");

        Assert.That((eine.Status, eine.Inhalt), Is.EqualTo((400, """{"fehler":"zustaendige.stillgelegt","kuerzel":["entw"]}""")));
        Assert.That((zwei.Status, zwei.Inhalt), Is.EqualTo((400, """{"fehler":"zustaendige.stillgelegt","kuerzel":["entw","hk"]}""")));
        Assert.That(reihenfolge.Inhalt, Is.EqualTo("""{"fehler":"zustaendige.stillgelegt","kuerzel":["hk","entw"]}"""), "Eingabereihenfolge, ohne Dublette");
        Assert.That(geloeschterBenutzer.Inhalt, Is.EqualTo("""{"fehler":"zustaendige.stillgelegt","kuerzel":["tk"]}"""), "die Person eines gelöschten Benutzers ist stillgelegt");
        PersonZustand.PruefeAbgewiesen(unbekanntVorStillgelegt, 400, "zustaendige.unbekannt");
        PersonZustand.PruefeAbgewiesen(ohneRecht, 403, "recht.fehlt");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "keine Aufgabe, keine Zuständigkeit, keine verbrauchte Nummer");
        PruefeKoepfe(eine);

        await welt.HoleZurueckAsync(welt.Mi, "entw");
        var kontrolle = await welt.LegeAufgabeAnAsync(welt.Mi, "Testfall schreiben", "mi", "entw");
        Assert.That(kontrolle.Status, Is.EqualTo(201), "Positivkontrolle: nach dem Zurückholen gelingt derselbe Aufruf");

        var karte = await welt.AendereTitelAsync(welt.Mi, PersonZustand.Karte, "Login repariert");
        await welt.LegeStillAsync(welt.Mi, "arch");
        Assert.That(karte.Status, Is.EqualTo(200), karte.Inhalt);
        Assert.That(await welt.ZustaendigeDerKarteAsync(PersonZustand.Karte), Is.EquivalentTo(new[] { "entw", "hk" }), "die bestehende Zuständigkeit bleibt bei jeder Änderung");
    }

    [Test]
    public async Task K2_A1_A3_A10_Wenn_Recht_und_Benutzerstand_geprueft_werden_dann_gilt_Agent_jeder_Mensch_nur_der_Superadmin_und_Person_mit_Benutzer_niemand()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        var vorher = await welt.StandAsync();

        var ohneRecht = new List<Apiantwort>();
        foreach (var cookie in new[] { welt.Mi, welt.Jb })
        {
            foreach (var ziel in new[] { "hk", "jb", "tk", "sa", "mi" })
            {
                foreach (var zustand in new[] { ZustandApi.Stillgelegt, ZustandApi.Aktiv })
                {
                    ohneRecht.Add(await welt.SetzeAsync(ziel, zustand, cookie));
                }
            }
        }

        Assert.That(ohneRecht.Select(antwort => antwort.Status), Is.All.EqualTo(403));
        Assert.That(ohneRecht.Count, Is.EqualTo(20));
        foreach (var antwort in ohneRecht)
        {
            PruefeKoepfe(antwort);
        }

        Assert.That(ohneRecht.Select(antwort => antwort.Inhalt).Distinct().ToArray(), Is.EqualTo(new[] { """{"fehler":"recht.fehlt"}""" }),
            "jeder Mensch, jeder Zielzustand, jeder Benutzerstand: dieselbe Antwort, kein Orakel");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));

        var mitBenutzer = new List<(string Ziel, string Zustand, Apiantwort Antwort)>();
        foreach (var ziel in new[] { "jb", "sa", "mi", "tk" })
        {
            foreach (var zustand in new[] { ZustandApi.Stillgelegt, ZustandApi.Aktiv })
            {
                mitBenutzer.Add((ziel, zustand, await welt.SetzeAsync(ziel, zustand, welt.Superadmin)));
            }
        }

        foreach (var (ziel, zustand, antwort) in mitBenutzer)
        {
            var erwartet = "person.hat-benutzer";
            if (ziel == "tk")
            {
                erwartet = "person.benutzer-geloescht";
            }

            PersonZustand.PruefeAbgewiesen(antwort, 409, erwartet);
            PruefeKoepfe(antwort);
            Assert.That(zustand, Is.Not.Empty);
        }

        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "keine Änderung und kein Ereignis, auch nicht bei gleichem Zustand");
        var agentDurchMi = await welt.LegeStillAsync(welt.Mi, "arch");
        var mensch = await welt.LegeStillAsync(welt.Superadmin, "hk");
        var menschWieder = await welt.HoleZurueckAsync(welt.Superadmin, "hk");
        Assert.That((agentDurchMi.Status, mensch.Status, menschWieder.Status), Is.EqualTo((200, 200, 200)), "Positivkontrolle: derselbe Weg gelingt");
        Assert.That(await welt.EreignisseAsync(), Is.EqualTo("arch|person.stillgelegt|mi;hk|person.stillgelegt|sa;hk|person.zurueckgeholt|sa"));
    }

    [Test]
    public async Task A8_P9_Wenn_der_Superadmin_umbenannt_wird_dann_haengt_das_Recht_an_ihm_und_nicht_am_Kuerzel_sa_und_ein_abgeloestes_Kuerzel_ist_unbekannt()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        var umbenennung = await welt.SendeAsync(KuerzelApi.Wechsel("sa", KuerzelApi.Bestaetigt("root"), welt.Superadmin));
        Assert.That(umbenennung.Status, Is.EqualTo(200), umbenennung.Inhalt);

        var durchRoot = await welt.LegeStillAsync(welt.Superadmin, "hk");
        var durchMiMitSaImKopf = await welt.SendeAsync(ZustandApi.Setze("hk", ZustandApi.Aktiv, welt.Mi) with
        {
            Zusatzkoepfe = [new("X-KanbanE-Wer", "sa"), new("X-Forwarded-User", "sa")]
        });
        var durchMiMitAbfrage = await welt.SendeRohAsync("PUT", "/api/personen/hk/zustand?superadmin=true&istSuperadmin=true", welt.Mi, ZustandApi.Koerper("aktiv"));
        var durchMiMitSaImKoerper = await welt.SendeAsync(ZustandApi.Sende("hk", """{"zustand":"aktiv","kuerzel":"sa","istSuperadmin":true}""", welt.Mi));

        Assert.That(durchRoot.Status, Is.EqualTo(200), durchRoot.Inhalt);
        PersonZustand.PruefeAbgewiesen(durchMiMitSaImKopf, 403, "recht.fehlt");
        PersonZustand.PruefeAbgewiesen(durchMiMitSaImKoerper, 400, "anfrage.ungueltig");
        Assert.That(durchMiMitAbfrage.Status, Is.EqualTo(403), "eine Abfrage ist kein Recht");
        Assert.That(await welt.ZustandDerPersonAsync("hk"), Is.EqualTo("hk|Hanna Kurz|1|stillgelegt"));

        var entwUmbenannt = await welt.SendeAsync(KuerzelApi.Wechsel("entw", KuerzelApi.Bestaetigt("entx"), welt.Superadmin));
        var altesKuerzel = await welt.LegeStillAsync(welt.Mi, "entw");
        var neuesKuerzel = await welt.LegeStillAsync(welt.Mi, "entx");
        Assert.That(entwUmbenannt.Status, Is.EqualTo(200), entwUmbenannt.Inhalt);
        PersonZustand.PruefeAbgewiesen(altesKuerzel, 404, "person.unbekannt");
        Assert.That(neuesKuerzel.Status, Is.EqualTo(200), "Positivkontrolle: das neue Kürzel trifft dieselbe Person");
    }

    [Test]
    public async Task A4_A5_A6_Wenn_Key_Pflicht_fremde_Herkunft_oder_keine_Anmeldung_kommen_dann_401_oder_403_vor_Koerper_und_Datenbank()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        var keyDesSuperadmins = await welt.KeyAsync(welt.Superadmin, "zustandsprobe");
        var keyVonMi = await welt.KeyAsync(welt.Mi, "zustandsprobe-mi");
        var pflicht = await welt.SitzungUnterPasswortpflichtAsync("pw");
        var vorher = await welt.StandAsync();

        PersonZustand.PruefeAbgewiesen(await welt.SetzeAsync("entw", ZustandApi.Stillgelegt, null), 401, "anmeldung.erforderlich");
        PersonZustand.PruefeAbgewiesen(await welt.SetzeAsync("entw", ZustandApi.Stillgelegt, null, keyDesSuperadmins), 403, "anmeldung.sitzung-erforderlich");
        PersonZustand.PruefeAbgewiesen(await welt.SetzeAsync("hk", ZustandApi.Stillgelegt, null, keyDesSuperadmins), 403, "anmeldung.sitzung-erforderlich");
        PersonZustand.PruefeAbgewiesen(await welt.SetzeAsync("entw", ZustandApi.Stillgelegt, null, keyVonMi), 403, "anmeldung.sitzung-erforderlich");
        PersonZustand.PruefeAbgewiesen(await welt.SetzeAsync("entw", ZustandApi.Stillgelegt, pflicht), 403, "passwort.wechsel-erforderlich");
        PersonZustand.PruefeAbgewiesen(await welt.SetzeAsync("entw", ZustandApi.Stillgelegt, welt.Mi, herkunft: "https://boese.example"), 403, "herkunft.unzulaessig");
        PersonZustand.PruefeAbgewiesen(await welt.SetzeAsync("entw", ZustandApi.Stillgelegt, welt.Mi, herkunft: "null"), 403, "herkunft.unzulaessig");
        var ohneOrigin = await welt.SendeRohAsync("PUT", "/api/personen/entw/zustand", welt.Mi, ZustandApi.Koerper("stillgelegt"), "Sec-Fetch-Site: cross-site");
        Assert.That(ohneOrigin.Status, Is.EqualTo(403));
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "keine Abweisung schreibt");

        var kontrolle = await welt.SetzeAsync("entw", ZustandApi.Stillgelegt, welt.Mi);
        Assert.That(kontrolle.Status, Is.EqualTo(200), "Positivkontrolle: derselbe Weg mit Sitzung und eigener Herkunft");
        var eigeneHerkunft = await welt.SetzeAsync("entw", ZustandApi.Aktiv, welt.Mi, herkunft: welt.Instanz.Adresse);
        Assert.That(eigeneHerkunft.Status, Is.EqualTo(200), "Positivkontrolle: Origin der eigenen Instanz");
    }

    [Test]
    public async Task A9_K5_K6_K7_K8_Wenn_der_Koerper_nicht_genau_ein_gueltiges_zustand_Feld_ist_dann_400_415_oder_413_und_die_Reihenfolge_gilt()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        var vorher = await welt.StandAsync();

        var zustandsfehler = new[]
        {
            "\"Stillgelegt\"", "\"STILLGELEGT\"", "\"stillgelegt \"", "\"inaktiv\"", "\"geloescht\"", "\"\"", "\"Aktiv\"", "\"stillgelegt\\n\"", "\"stillgelegt\\u200b\""
        };
        foreach (var wert in zustandsfehler)
        {
            var antwort = await welt.SendeAsync(ZustandApi.Sende("entw", $$"""{"zustand":{{wert}}}""", welt.Mi));
            PersonZustand.PruefeAbgewiesen(antwort, 400, "zustand.ungueltig");
            Assert.That(antwort.Inhalt, Is.EqualTo("""{"fehler":"zustand.ungueltig"}"""), "der Rumpf nennt nur den Code, kein Echo des Körpers");
            PruefeKoepfe(antwort);
        }

        var typfehler = new[] { "null", "1", "true", "[\"stillgelegt\"]", "{}" };
        foreach (var wert in typfehler)
        {
            PersonZustand.PruefeAbgewiesen(await welt.SendeAsync(ZustandApi.Sende("entw", $$"""{"zustand":{{wert}}}""", welt.Mi)), 400, "anfrage.ungueltig");
        }

        var weitereFelder = new[]
        {
            """{"zustand":"aktiv","art":"human"}""", """{"zustand":"aktiv","art":"agent"}""", """{"zustand":"aktiv","kuerzel":"x"}""",
            """{"zustand":"aktiv","name":"X"}""", """{"zustand":"aktiv","personId":1}""", """{"zustand":"aktiv","stillgelegtAm":"2000-01-01"}""",
            """{"zustand":"aktiv","istSuperadmin":true}""", """{"zustand":"aktiv","zustand":"stillgelegt"}""", """{"zustand":"stillgelegt","zustand":"aktiv"}""",
            """{"Zustand":"aktiv"}""", "{}", "[]", "kein json", "", "\"aktiv\"", "5"
        };
        foreach (var koerper in weitereFelder)
        {
            PersonZustand.PruefeAbgewiesen(await welt.SendeAsync(ZustandApi.Sende("entw", koerper, welt.Mi)), 400, "anfrage.ungueltig");
        }

        PersonZustand.PruefeAbgewiesen(await welt.SendeAsync(ZustandApi.Sende("entw", ZustandApi.Koerper("aktiv"), welt.Mi, inhaltstyp: "text/plain")), 415, "anfrage.kein-json");
        PersonZustand.PruefeAbgewiesen(await welt.SendeAsync(ZustandApi.Sende("entw", new string(' ', 16 * 1024 + 1), welt.Mi)), 413, "anfrage.zu-gross");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "jede Körperabweisung lässt alles stehen");

        var zuGross = new string(' ', 1024 * 1024);
        PersonZustand.PruefeAbgewiesen(await welt.SendeAsync(ZustandApi.Sende("HK%20", zuGross, null)), 401, "anmeldung.erforderlich");
        PersonZustand.PruefeAbgewiesen(await welt.SendeAsync(ZustandApi.Sende("HK%20", zuGross, welt.Mi, inhaltstyp: "text/plain")), 415, "anfrage.kein-json");
        PersonZustand.PruefeAbgewiesen(await welt.SendeAsync(ZustandApi.Sende("HK%20", zuGross, welt.Mi)), 413, "anfrage.zu-gross");
        PersonZustand.PruefeAbgewiesen(await welt.SendeAsync(ZustandApi.Sende("HK%20", """{"zustand":"x"}""", welt.Mi)), 400, "zustand.ungueltig");
        PersonZustand.PruefeAbgewiesen(await welt.SendeAsync(ZustandApi.Sende("HK%20", """{"zustand":"stillgelegt","art":"agent"}""", welt.Mi)), 400, "anfrage.ungueltig");
        PersonZustand.PruefeAbgewiesen(await welt.SendeAsync(ZustandApi.Sende("HK%20", ZustandApi.Koerper("stillgelegt"), welt.Mi)), 404, "person.unbekannt");
        PersonZustand.PruefeAbgewiesen(await welt.SetzeAsync("hk", ZustandApi.Stillgelegt, welt.Mi), 403, "recht.fehlt");
        PersonZustand.PruefeAbgewiesen(await welt.SetzeAsync("tk", ZustandApi.Aktiv, welt.Superadmin), 409, "person.benutzer-geloescht");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));
        Assert.That((await welt.SetzeAsync("hk", ZustandApi.Stillgelegt, welt.Superadmin)).Status, Is.EqualTo(200), "Positivkontrolle");
    }

    [Test]
    public async Task P1_P7_A10_A13_Wenn_das_Kuerzel_im_Pfad_abgewandelt_wird_dann_trifft_es_nie_eine_andere_Person_und_nur_PUT_schreibt()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        var vorher = await welt.StandAsync();
        var unbekannt = await Roh(welt, "PUT", "zz/zustand");
        Assert.That(unbekannt.Status, Is.EqualTo(404));
        Assert.That(unbekannt.Rumpf, Is.EqualTo("""{"fehler":"person.unbekannt"}"""));
        var unbekanntRoh = await welt.SendeRohAsync("PUT", "/api/personen/zz/zustand", welt.Mi, ZustandApi.Koerper("stillgelegt"));
        Assert.That(unbekanntRoh.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store"));
        Assert.That(unbekanntRoh.Kopfzeilen, Has.Some.EqualTo("x-content-type-options: nosniff"));
        Assert.That(unbekanntRoh.Kopfzeilen, Has.None.StartWith("access-control-allow"));

        var abwandlungen = new[]
        {
            "ENTW", "Entw", "%45ntw", "entw%20", "%20entw", "entw+", "entw%09", "entw%0A", "entw%C2%A0", "entw%E2%80%8B",
            "%EF%BD%85%EF%BD%8E%EF%BD%94%EF%BD%97", "%D0%B5ntw", "entw%CC%82", "ent%2577", "entw%2F", "abcdefghi", new string('a', 1000),
            "4", "9", "8", "7%20", "07"
        };
        foreach (var kuerzel in abwandlungen)
        {
            var antwort = await Roh(welt, "PUT", $"{kuerzel}/zustand");
            Assert.That(antwort.Status, Is.EqualTo(404), kuerzel);
            Assert.That(antwort.Rumpf, Is.EqualTo(unbekannt.Rumpf), $"{kuerzel}: jede nicht auflösbare Form antwortet byte-gleich");
        }

        var nullbyte = await Roh(welt, "PUT", "entw%00/zustand");
        Assert.That(nullbyte.Status, Is.AnyOf(400, 404));
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "keine Abwandlung traf eine Person");

        var ziffernKuerzel = await welt.LegeStillAsync(welt.Mi, "7");
        Assert.That(ziffernKuerzel.Status, Is.EqualTo(200), "Positivkontrolle: das Kürzel 7 trifft den Agenten „Sieben“, nicht die Person mit Id 7");
        Assert.That(await welt.ZustandDerPersonAsync("7"), Is.EqualTo("7|Sieben|2|stillgelegt"));
        Assert.That(await welt.ZustandDerPersonAsync("tk"), Does.EndWith("|stillgelegt"));
        Assert.That(await welt.EreignisseAsync(), Is.EqualTo("7|person.stillgelegt|mi"), "nur der benannte Agent wechselte");

        foreach (var methode in new[] { "GET", "HEAD", "POST", "PATCH", "DELETE" })
        {
            var antwort = await welt.SendeRohAsync(methode, "/api/personen/entw/zustand", welt.Mi, ZustandApi.Koerper("stillgelegt"));
            Assert.That(antwort.Status, Is.AnyOf(404, 405), methode);
        }

        var ueberschrieben = await welt.SendeRohAsync("POST", "/api/personen/entw/zustand", welt.Mi, ZustandApi.Koerper("stillgelegt"), "X-HTTP-Method-Override: PUT");
        Assert.That(ueberschrieben.Status, Is.AnyOf(404, 405));
        var lesendMitAbfrage = await welt.SendeRohAsync("GET", "/api/personen/entw/zustand?zustand=stillgelegt", welt.Mi);
        Assert.That(lesendMitAbfrage.Status, Is.AnyOf(404, 405));
        var entfernen = await welt.SendeRohAsync("DELETE", "/api/personen/entw", welt.Mi);
        Assert.That(entfernen.Status, Is.AnyOf(404, 405));
        Assert.That(await welt.ZustandDerPersonAsync("entw"), Is.EqualTo("entw|Entwickler|2|aktiv"));
        Assert.That(await welt.EreignisseAsync(), Is.EqualTo("7|person.stillgelegt|mi"), "kein anderes Verb schreibt");
    }

    [Test]
    public async Task H1_H3_H4_Wenn_alle_Ausgaenge_durchlaufen_werden_dann_steht_im_Protokoll_nie_Name_oder_Kuerzel_und_das_Ereignis_hat_nur_Ids()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        const string marke = "Marke134x";
        await welt.GegebenEinePersonAsync("mk134", $"{marke}-<img src=x onerror=\"window.__x=1\">", "agent");

        var gesendet = new[]
        {
            await welt.LegeStillAsync(welt.Mi, "mk134"), await welt.LegeStillAsync(welt.Mi, "mk134"), await welt.SetzeAsync("MK134", ZustandApi.Aktiv, welt.Mi),
            await welt.SetzeAsync("hk", ZustandApi.Stillgelegt, welt.Mi), await welt.SetzeAsync("jb", ZustandApi.Stillgelegt, welt.Superadmin),
            await welt.SetzeAsync("tk", ZustandApi.Aktiv, welt.Superadmin), await welt.SendeAsync(ZustandApi.Sende("mk134", "{}", welt.Mi)),
            await welt.HoleZurueckAsync(welt.Mi, "mk134")
        };

        Assert.That(gesendet.Select(antwort => antwort.Status), Is.EqualTo(new[] { 200, 200, 404, 403, 409, 409, 400, 200 }));
        var spalten = await welt.SpaltenDerEreignistabelleAsync();
        Assert.That(spalten, Is.EqualTo("Nr:bigint,PersonId:int,Art:varchar,Zeitpunkt:datetimeoffset,BenutzerId:int"), "nur Ids, Art und Zeit");
        var ereignisse = await welt.EreignisseAsync();
        Assert.That(ereignisse, Is.EqualTo("mk134|person.stillgelegt|mi;mk134|person.zurueckgeholt|mi"), "ein Wechsel, ein Ereignis; Wiederholung und Abweisungen keines");
        var protokoll = await welt.ProtokollNachDemBeendenAsync();

        var ohneAnlegen = protokoll.Where(zeile => !zeile.Contains("person.angelegt", StringComparison.Ordinal)).ToList();
        Assert.That(protokoll.Count(zeile => zeile.Contains("mk134", StringComparison.Ordinal)), Is.GreaterThan(0), "Positivkontrolle: das Anlegen nennt das Kürzel schon heute");
        Assert.That(ohneAnlegen.Where(zeile => zeile.Contains("arke134x", StringComparison.Ordinal) || zeile.Contains("mk134", StringComparison.OrdinalIgnoreCase)), Is.Empty);
        Assert.That(protokoll.Count(zeile => zeile.Contains("person.stillgelegt personId", StringComparison.Ordinal) || zeile.Contains("\"ereignis\":\"person.stillgelegt\"", StringComparison.Ordinal)),
            Is.GreaterThanOrEqualTo(1), "Positivkontrolle: das Protokoll nennt den Wechsel mit Id und Art");
        Assert.That(protokoll.Any(zeile => zeile.Contains("person.zustand-abgewiesen", StringComparison.Ordinal)), Is.True);
        Assert.That(protokoll.Any(zeile => zeile.Contains("person.zustand-unveraendert", StringComparison.Ordinal)), Is.True);
    }

    private static async Task<(int Status, string Rumpf)> Roh(PersonZustand welt, string methode, string kuerzelUndRest)
    {
        var antwort = await welt.SendeRohAsync(methode, $"/api/personen/{kuerzelUndRest}", welt.Mi, ZustandApi.Koerper("stillgelegt"));
        return (antwort.Status, System.Text.Encoding.UTF8.GetString(antwort.Koerper));
    }

    private static void PruefeKoepfe(Apiantwort antwort)
    {
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("cache-control: no-store"));
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"));
        Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("x-content-type-options: nosniff"));
        Assert.That(antwort.Kopfzeilen, Has.None.StartWith("access-control-allow"));
        Assert.That(antwort.Kopfzeilen, Has.None.StartWith("location:"));
    }
}
