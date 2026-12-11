using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Nummernkreise.Nummernkreise;

namespace KanbanE.AcceptanceTests.Testfaelle.Nummernkreise;

// B0982, B0983 (R00100 K1–K3, Angriffsmatrix I0025): Nummernkreise über die API gegen das echte Programm; K4 (Gleichzeitigkeit, Rollback, SQL) ist Integrationstest.
[TestFixture, Category("Akzeptanz")]
public sealed class NummernkreiseApiTests
{
    [Test]
    public async Task K1_Wenn_sa_NUM_anlegt_und_Einkauf_und_Vertrieb_darauf_stellt_dann_tragen_die_naechsten_Aufgaben_NUM_1_und_NUM_2_und_die_alten_bleiben()
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        var bisherige = await welt.DasBoardAsync(Einkauf);

        await welt.WennDerSuperadminDenKreisAnlegtAsync("NUM");
        await welt.WennDerSuperadminDasBoardUmstelltAsync(Einkauf, "NUM");
        await welt.WennDerSuperadminDasBoardUmstelltAsync(Vertrieb, "NUM");
        var erste = await welt.GegebenEineAufgabeAsync(Einkauf);
        var zweite = await welt.GegebenEineAufgabeAsync(Vertrieb);

        Assert.That(erste, Is.EqualTo(new Nummer("global", "NUM", 1, "NUM-1")));
        Assert.That(zweite, Is.EqualTo(new Nummer("global", "NUM", 2, "NUM-2")));
        var (einkauf, karten) = await welt.DasBoardAsync(Einkauf);
        Assert.That(karten.Select(karte => karte.Anzeige).Order(StringComparer.Ordinal), Is.EqualTo(new[] { "NUM-1", "einkauf#1", "einkauf#2" }), "Karte: globale Nummer vollständig, eigene weiter einkauf#n");
        Assert.That(karten.Count(karte => karte.Art == "eigen"), Is.EqualTo(2));
        var kreis = einkauf.RootElement.GetProperty("nummernkreis");
        Assert.That((kreis.GetProperty("art").GetString(), kreis.GetProperty("kennung").GetString(), kreis.GetProperty("naechste").GetInt64()), Is.EqualTo(("global", "NUM", 3L)));
        Assert.That(bisherige.Karten.Select(karte => karte.Anzeige), Is.EqualTo(new[] { "einkauf#2", "einkauf#1" }), "Ausgangslage: zwei eigene Nummern");
        Assert.That(await Nummernkreisbestand.EreignisseAsync(welt.Verbindung, Einkauf), Is.EqualTo("1"), "genau ein board.nummernkreis-gesetzt");

        await welt.WennDerSuperadminDasBoardUmstelltAsync(Einkauf, "eigen");
        var danach = await welt.GegebenEineAufgabeAsync(Einkauf);

        Assert.That(danach, Is.EqualTo(new Nummer("eigen", "einkauf", 3, "einkauf#3")));
        Assert.That(await Nummernkreisbestand.ZaehlerAsync(welt.Verbindung, "NUM"), Is.EqualTo("2"), "Zähler NUM 0 → 1 → 2; einkauf bleibt 2 und gibt nach der Rückkehr 3");
    }

    [Test]
    public async Task K1_Die_Leseantwort_der_Aufgabe_nennt_die_Art_und_die_Anzeige_aus_dem_globalen_Kreis()
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        await welt.WennDerSuperadminDenKreisAnlegtAsync("NUM");
        await welt.WennDerSuperadminDasBoardUmstelltAsync(Einkauf, "NUM");
        var angelegt = await new AufgabeApi(welt.Instanz).LegeAnAsync(welt.Sa, "Neu", Einkauf);

        var gelesen = await welt.DieAufgabeInderLeseantwortAsync(KennungAus(angelegt));

        Assert.That(gelesen, Is.EqualTo(new Nummer("global", "NUM", 1, "NUM-1")));
    }

    [Test]
    public async Task K2_Wenn_NUM_schon_besteht_dann_ist_ein_zweites_NUM_vergeben_und_eine_Aenderung_nicht_erlaubt_und_es_bleibt_ein_Kreis()
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        await welt.WennDerSuperadminDenKreisAnlegtAsync("NUM");

        var zweites = await welt.Api.LegeAnAsync(welt.Sa, "NUM");
        var aenderung = await welt.Api.BestaetigeAsync(welt.Sa, "NUM", "NEU");
        var gleich = await welt.Api.BestaetigeAsync(welt.Sa, "NUM", "NUM");
        var unbekannt = await welt.Api.BestaetigeAsync(welt.Sa, "XY", "XY");

        Assert.That((zweites.Status, BenutzerAnlegen.FehlercodeAus(zweites)), Is.EqualTo((409, "nummernkreis.praefix-vergeben")));
        Assert.That((aenderung.Status, BenutzerAnlegen.FehlercodeAus(aenderung)), Is.EqualTo((409, "nummernkreis.praefix-unveraenderlich")));
        Assert.That(gleich.Status, Is.EqualTo(200), gleich.Inhalt);
        Assert.That((unbekannt.Status, BenutzerAnlegen.FehlercodeAus(unbekannt)), Is.EqualTo((404, "nummernkreis.unbekannt")));
        Assert.That(await Nummernkreisbestand.GlobaleAsync(welt.Verbindung), Is.EqualTo("NUM"));
    }

    [TestCase("num")]
    [TestCase("N")]
    [TestCase("1AB")]
    [TestCase("NUM-1")]
    [TestCase("ABCDEFGHI")]
    [TestCase("")]
    [TestCase("Num")]
    [TestCase("eigen")]
    [TestCase("NU M")]
    [TestCase("NUM ")]
    [TestCase("NUM\n")]
    [TestCase("NUM\r\n")]
    [TestCase("NUM\t")]
    [TestCase("NUM\u0000")]
    [TestCase("N\u0000UM")]
    [TestCase("NUM\u200B")]
    [TestCase("NUM\u202E")]
    [TestCase("\uFF2E\uFF35\uFF2D")]
    [TestCase("NU\u041C")]
    [TestCase("\u039DUM")]
    [TestCase("\u212AB1")]
    [TestCase("N\u00DAM")]
    [TestCase("AB\uFF11\uFF12")]
    [TestCase("AB\u0663\u0664")]
    [TestCase("\u0131NUM")]
    [TestCase("A%")]
    [TestCase("A_")]
    [TestCase("A[B]")]
    [TestCase("'; DROP TABLE dbo.Nummernkreis;--")]
    public async Task K2_Wenn_das_Praefix_die_Form_verletzt_dann_ist_es_400_ungueltig_ohne_dass_ein_Kreis_entsteht(string praefix)
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();

        var antwort = await welt.Api.LegeAnAsync(welt.Sa, praefix);

        Assert.That((antwort.Status, BenutzerAnlegen.FehlercodeAus(antwort)), Is.EqualTo((400, "nummernkreis.praefix-ungueltig")), antwort.Inhalt);
        Assert.That(await Nummernkreisbestand.GlobaleAsync(welt.Verbindung), Is.Empty);
        Assert.That(await welt.DieAufgabeInderLeseantwortAsync(KennungAus(await new AufgabeApi(welt.Instanz).LegeAnAsync(welt.Sa, "Kontrolle", Einkauf))),
            Is.EqualTo(new Nummer("eigen", "einkauf", 3, "einkauf#3")), "Positivkontrolle: die Instanz arbeitet weiter");
    }

    [TestCase("A1")]
    [TestCase("AB12CD34")]
    public async Task K2_Die_Grenzen_der_Form_gelingen_als_Positivkontrolle(string praefix)
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();

        var antwort = await welt.Api.LegeAnAsync(welt.Sa, praefix);

        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(dokument.RootElement.GetProperty("praefix").GetString(), Is.EqualTo(praefix));
        Assert.That(dokument.RootElement.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "praefix", "letzte", "naechste" }));
    }

    [Test]
    public async Task K2_Wenn_20_Clients_gleichzeitig_ABC_anlegen_dann_entsteht_genau_ein_Kreis_und_19_antworten_409()
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var versuche = Enumerable.Range(0, 20).Select(async _ =>
        {
            await start.Task;
            return await welt.Api.LegeAnAsync(welt.Sa, "ABC");
        }).ToArray();

        start.SetResult();
        var antworten = await Task.WhenAll(versuche);

        Assert.That(antworten.Count(antwort => antwort.Status == 201), Is.EqualTo(1));
        Assert.That(antworten.Count(antwort => antwort.Status == 409 && BenutzerAnlegen.FehlercodeAus(antwort) == "nummernkreis.praefix-vergeben"), Is.EqualTo(19));
        Assert.That(await Nummernkreisbestand.GlobaleAsync(welt.Verbindung), Is.EqualTo("ABC"));
    }

    [Test]
    public async Task K2_Der_Pfad_wird_ordinal_verglichen_und_ein_Praefix_nur_unter_dem_globalen_Kreis_aufgeloest()
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        await welt.WennDerSuperadminDenKreisAnlegtAsync("NUM");
        await welt.WennDerSuperadminDenKreisAnlegtAsync("EIGEN");
        var vorher = await welt.ZustandAsync();

        var klein = await welt.Api.BestaetigeAsync(welt.Sa, "num", "num");
        var mitLeerzeichen = await welt.Api.BestaetigeAsync(welt.Sa, "NUM ", "NUM");
        var kodiert = await welt.Api.SendeAsync(HttpMethod.Put, "/api/nummernkreise/%4E%55%4D", "{\"praefix\":\"NUM\"}", cookie: welt.Sa);
        var koerperMitLeerzeichen = await welt.Api.BestaetigeAsync(welt.Sa, "NUM", "NUM ");
        var vertriebKreis = await welt.Api.StelleUmAsync(welt.Sa, Einkauf, "vertrieb");
        var eigenerKreisDesBoards = await welt.Api.StelleUmAsync(welt.Sa, Einkauf, Einkauf);
        var kleinImKoerper = await welt.Api.StelleUmAsync(welt.Sa, Einkauf, "num");
        var mitLeerzeichenImKoerper = await welt.Api.StelleUmAsync(welt.Sa, Einkauf, "NUM ");
        var gemischt = await welt.Api.StelleUmAsync(welt.Sa, Einkauf, "Eigen");

        Assert.That(new[] { klein, mitLeerzeichen }.Select(a => (a.Status, BenutzerAnlegen.FehlercodeAus(a))), Is.All.EqualTo((404, "nummernkreis.unbekannt")));
        Assert.That(kodiert.Status, Is.EqualTo(200), "%4E%55%4D ist NUM");
        Assert.That((koerperMitLeerzeichen.Status, BenutzerAnlegen.FehlercodeAus(koerperMitLeerzeichen)), Is.EqualTo((400, "nummernkreis.praefix-ungueltig")));
        Assert.That(new[] { vertriebKreis, eigenerKreisDesBoards, kleinImKoerper, mitLeerzeichenImKoerper, gemischt }.Select(a => (a.Status, BenutzerAnlegen.FehlercodeAus(a))),
            Is.All.EqualTo((404, "nummernkreis.unbekannt")));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
        var eigen = await welt.Api.StelleUmAsync(welt.Sa, Einkauf, "EIGEN");
        Assert.That(JsonDocument.Parse(eigen.Inhalt).RootElement.GetProperty("art").GetString(), Is.EqualTo("global"), "EIGEN ist der globale Kreis, eigen der eigene");
    }

    [Test]
    public async Task K2_Umstellen_ist_idempotent_und_ein_unbekanntes_Board_oder_der_Papierkorb_ist_404()
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        await welt.WennDerSuperadminDenKreisAnlegtAsync("NUM");

        var erste = await welt.Api.StelleUmAsync(welt.Sa, Einkauf, "NUM");
        var zweite = await welt.Api.StelleUmAsync(welt.Sa, Einkauf, "NUM");
        var unbekannt = await welt.Api.StelleUmAsync(welt.Sa, "xy", "NUM");
        var gross = await welt.Api.StelleUmAsync(welt.Sa, "EINKAUF", "NUM");

        Assert.That((erste.Status, zweite.Status, zweite.Inhalt), Is.EqualTo((200, 200, erste.Inhalt)));
        Assert.That(new[] { unbekannt, gross }.Select(a => (a.Status, BenutzerAnlegen.FehlercodeAus(a))), Is.All.EqualTo((404, "board.unbekannt")));
        Assert.That(await Nummernkreisbestand.EreignisseAsync(welt.Verbindung, Einkauf), Is.EqualTo("1"), "die Wiederholung schreibt kein zweites Ereignis");
    }

    [Test]
    public async Task K3_Wenn_mi_ein_Key_des_Superadmins_oder_niemand_die_vier_Wege_ruft_dann_antwortet_kanbanE_403_recht_fehlt_403_Sitzung_erforderlich_und_401_ohne_Aenderung()
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        await welt.WennDerSuperadminDenKreisAnlegtAsync("NUM");
        var keyVonSa = await welt.GegebenEinKeyVonAsync(welt.Sa);
        var vorher = await welt.ZustandAsync();
        var wege = new (HttpMethod Methode, string Pfad, string Koerper)[]
        {
            (HttpMethod.Post, NummernkreiseApi.Pfad, "{\"praefix\":\"NEU\"}"),
            (HttpMethod.Put, NummernkreiseApi.EinzelpfadVon("NUM"), "{\"praefix\":\"NEU\"}"),
            (HttpMethod.Put, NummernkreiseApi.ZuordnungspfadVon(Einkauf), "{\"kreis\":\"NUM\"}"),
            (HttpMethod.Put, NummernkreiseApi.ZuordnungspfadVon("xy"), "{\"kreis\":\"ZZ\"}")
        };

        foreach (var (methode, pfad, koerper) in wege)
        {
            var vonMi = await welt.Api.SendeAsync(methode, pfad, koerper, cookie: welt.Mi);
            var vomKey = await welt.Api.SendeAsync(methode, pfad, koerper, autorisierung: keyVonSa);
            var anonym = await welt.Api.SendeAsync(methode, pfad, koerper);
            var keyMitSchlechtemKoerper = await welt.Api.SendeAsync(methode, pfad, "kaputt", typ: "text/plain", autorisierung: keyVonSa);

            Assert.That((vonMi.Status, BenutzerAnlegen.FehlercodeAus(vonMi)), Is.EqualTo((403, "recht.fehlt")), $"{methode} {pfad}");
            Assert.That(vonMi.Inhalt, Is.EqualTo("{\"fehler\":\"recht.fehlt\"}"));
            Assert.That((vomKey.Status, BenutzerAnlegen.FehlercodeAus(vomKey)), Is.EqualTo((403, "anmeldung.sitzung-erforderlich")), $"{methode} {pfad}");
            Assert.That((keyMitSchlechtemKoerper.Status, BenutzerAnlegen.FehlercodeAus(keyMitSchlechtemKoerper)), Is.EqualTo((403, "anmeldung.sitzung-erforderlich")), "Key auch bei schlechtem Körper");
            Assert.That(anonym.Status, Is.EqualTo(401), $"{methode} {pfad}");
            Assert.That(vonMi.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store").IgnoreCase);
        }

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher), "nichts hat sich geändert");
        var positiv = await welt.Api.LegeAnAsync(welt.Sa, "NEU");
        Assert.That(positiv.Status, Is.EqualTo(201), "Positivkontrolle: derselbe Aufruf von sa mit Sitzung gelingt");
    }

    [Test]
    public async Task K3_Recht_geht_vor_Typ_Groesse_Form_und_Existenz_alle_Abweisungen_von_mi_sind_byte_gleich()
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        await welt.WennDerSuperadminDenKreisAnlegtAsync("NUM");
        var gross = new string('x', 1024 * 1024);
        var faelle = new (HttpMethod Methode, string Pfad, string? Koerper, string? Typ, bool Gestueckelt)[]
        {
            (HttpMethod.Post, NummernkreiseApi.Pfad, gross, "application/json", true),
            (HttpMethod.Post, NummernkreiseApi.Pfad, "kein json", "text/plain", false),
            (HttpMethod.Post, NummernkreiseApi.Pfad, "{kaputt", "application/json", false),
            (HttpMethod.Post, NummernkreiseApi.Pfad, "{\"praefix\":\"num\"}", "application/json", false),
            (HttpMethod.Put, NummernkreiseApi.EinzelpfadVon("ZZ"), "{\"praefix\":\"ZZ\"}", "application/json", false),
            (HttpMethod.Put, NummernkreiseApi.EinzelpfadVon("NUM"), "{\"praefix\":\"NEU\"}", "application/json", false),
            (HttpMethod.Put, NummernkreiseApi.ZuordnungspfadVon("xy"), "{\"kreis\":\"NUM\"}", "application/json", false),
            (HttpMethod.Put, NummernkreiseApi.ZuordnungspfadVon("einkauf"), "{\"kreis\":\"ZZ\"}", "text/plain", false),
            (HttpMethod.Put, NummernkreiseApi.ZuordnungspfadVon("einkauf"), gross, "application/json", true)
        };

        var antworten = new List<Apiantwort>();
        foreach (var (methode, pfad, koerper, typ, gestueckelt) in faelle)
        {
            antworten.Add(await welt.Api.SendeAsync(methode, pfad, koerper, typ, welt.Mi, gestueckelt));
        }

        Assert.That(antworten.Select(antwort => (antwort.Status, antwort.Inhalt)), Is.All.EqualTo((403, "{\"fehler\":\"recht.fehlt\"}")));
    }

    [Test]
    public async Task K3_Der_Koerper_mit_16384_Byte_wird_gelesen_16385_per_Content_Length_und_1_MiB_gestueckelt_antworten_413_und_ohne_JSON_415()
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        var vorher = await welt.ZustandAsync();
        var anlegen = (string koerper, bool gestueckelt, string? typ) => welt.Api.SendeAsync(HttpMethod.Post, NummernkreiseApi.Pfad, koerper, typ, welt.Sa, gestueckelt);

        var an_der_Grenze = await anlegen(NummernkreiseApi.Aufgefuellt("{\"praefix\":\"GR\"}", 16384), false, "application/json");
        var gestueckeltAnDerGrenze = await anlegen(NummernkreiseApi.Aufgefuellt("{\"praefix\":\"GS\"}", 16384), true, "application/json");
        var eineMehr = await anlegen(NummernkreiseApi.Aufgefuellt("{\"praefix\":\"XX\"}", 16385), false, "application/json");
        var eineMiB = await anlegen(NummernkreiseApi.Aufgefuellt("{\"praefix\":\"XX\"}", 1024 * 1024), true, "application/json");
        var gestueckeltEineMehr = await anlegen(NummernkreiseApi.Aufgefuellt("{\"praefix\":\"XX\"}", 16385), true, "application/json");
        var keinJson = await anlegen("praefix=XX", false, "application/x-www-form-urlencoded");
        var ohneTyp = await anlegen("{\"praefix\":\"XX\"}", false, null);
        var utf16 = await anlegen("{\"praefix\":\"XX\"}", false, "application/json; charset=utf-16");

        Assert.That(new[] { an_der_Grenze.Status, gestueckeltAnDerGrenze.Status }, Is.All.EqualTo(201), "16 384 Byte werden gelesen");
        Assert.That(new[] { eineMehr, eineMiB, gestueckeltEineMehr }.Select(a => (a.Status, BenutzerAnlegen.FehlercodeAus(a))), Is.All.EqualTo((413, "anfrage.zu-gross")));
        Assert.That(new[] { keinJson, ohneTyp, utf16 }.Select(a => (a.Status, BenutzerAnlegen.FehlercodeAus(a))), Is.All.EqualTo((415, "anfrage.kein-json")));
        Assert.That(await Nummernkreisbestand.GlobaleAsync(welt.Verbindung), Is.EqualTo("GR,GS"));
        Assert.That(vorher, Does.Not.Contain("GR"));
    }

    [TestCase("")]
    [TestCase("[]")]
    [TestCase("\"NUM\"")]
    [TestCase("null")]
    [TestCase("{}")]
    [TestCase("{\"praefix\":null}")]
    [TestCase("{\"praefix\":[\"NUM\"]}")]
    [TestCase("{\"praefix\":{\"a\":1}}")]
    [TestCase("{\"praefix\":12}")]
    [TestCase("{\"praefix\":true}")]
    [TestCase("{\"kreis\":\"NUM\"}")]
    [TestCase("{\"praefix\":\"AB\",\"praefix\":\"CD\"}")]
    [TestCase("{\"praefix\":\"\\ud800\"}")]
    [TestCase("{\"praefix\":\"NUM\",\"letzte\":999999}")]
    [TestCase("{\"praefix\":\"NUM\",\"art\":\"eigen\"}")]
    [TestCase("{\"praefix\":\"NUM\",\"id\":1}")]
    public async Task K3_Eine_andere_Form_des_Koerpers_ist_400_ungueltig_ohne_500_und_ohne_Kreis(string koerper)
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();

        var antwort = await welt.Api.SendeAsync(HttpMethod.Post, NummernkreiseApi.Pfad, koerper, cookie: welt.Sa);

        Assert.That((antwort.Status, BenutzerAnlegen.FehlercodeAus(antwort)), Is.EqualTo((400, "anfrage.ungueltig")), antwort.Inhalt);
        Assert.That(await Nummernkreisbestand.GlobaleAsync(welt.Verbindung), Is.Empty);
    }

    [TestCase("DELETE", "/api/nummernkreise/NUM", null)]
    [TestCase("DELETE", "/api/nummernkreise", null)]
    [TestCase("PATCH", "/api/nummernkreise/NUM", "{\"praefix\":\"NEU\"}")]
    [TestCase("POST", "/api/nummernkreise/NUM", "{\"praefix\":\"NEU\"}")]
    [TestCase("POST", "/api/boards/einkauf/nummernkreis", "{\"kreis\":\"NUM\"}")]
    [TestCase("DELETE", "/api/boards/einkauf/nummernkreis", null)]
    public async Task R10_Eine_andere_Methode_ist_kein_Weg_der_Kreis_bleibt_und_nichts_aendert_sich(string methode, string pfad, string? koerper)
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        await welt.WennDerSuperadminDenKreisAnlegtAsync("NUM");
        var vorher = await welt.ZustandAsync();

        var vonSa = await welt.Api.SendeAsync(new HttpMethod(methode), pfad, koerper, cookie: welt.Sa);
        var vonMi = await welt.Api.SendeAsync(new HttpMethod(methode), pfad, koerper, cookie: welt.Mi);

        Assert.That(vonSa.Status, Is.AnyOf(404, 405), vonSa.Inhalt);
        Assert.That(vonMi.Status, Is.Not.InRange(200, 299));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
        Assert.That(await Nummernkreisbestand.GlobaleAsync(welt.Verbindung), Is.EqualTo("NUM"));
    }

    [Test]
    public async Task B1_Die_Liste_der_Kreise_ist_JSON_nur_fuer_sa_mit_Sitzung_und_mi_Key_und_ohne_Anmeldung_erfahren_nichts()
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        await welt.WennDerSuperadminDenKreisAnlegtAsync("NUM");
        await welt.WennDerSuperadminDasBoardUmstelltAsync(Einkauf, "NUM");
        var keyVonSa = await welt.GegebenEinKeyVonAsync(welt.Sa);

        var vonSa = await welt.Api.LiesAsync(welt.Sa);
        var vonMi = await welt.Api.LiesAsync(welt.Mi);
        var vomKey = await welt.Api.LiesAsync(null, keyVonSa);
        var anonym = await welt.Api.LiesAsync(null);
        var unbekannterWeg = await welt.Api.SendeAsync(HttpMethod.Get, "/api/nummernkreise-gibt-es-nicht", null, null, welt.Sa);

        Assert.That(vonSa.Status, Is.EqualTo(200), vonSa.Inhalt);
        Assert.That(vonSa.Kopfzeilen, Has.Some.StartsWith("content-type: application/json").IgnoreCase);
        using var dokument = JsonDocument.Parse(vonSa.Inhalt);
        var kreis = dokument.RootElement.GetProperty("kreise").EnumerateArray().Single();
        Assert.That((kreis.GetProperty("praefix").GetString(), kreis.GetProperty("letzte").GetInt64(), kreis.GetProperty("naechste").GetInt64(), kreis.GetProperty("boardZahl").GetInt32(),
            kreis.GetProperty("weitere").GetBoolean()), Is.EqualTo(("NUM", 0L, 1L, 1, false)));
        Assert.That(kreis.GetProperty("boards").EnumerateArray().Single().GetProperty("slug").GetString(), Is.EqualTo(Einkauf));
        Assert.That((vonMi.Status, BenutzerAnlegen.FehlercodeAus(vonMi)), Is.EqualTo((403, "recht.fehlt")));
        Assert.That(vonMi.Inhalt, Is.EqualTo("{\"fehler\":\"recht.fehlt\"}"));
        Assert.That((vomKey.Status, BenutzerAnlegen.FehlercodeAus(vomKey)), Is.EqualTo((403, "anmeldung.sitzung-erforderlich")));
        Assert.That(anonym.Status, Is.EqualTo(401));
        Assert.That(unbekannterWeg.Inhalt, Does.Not.Contain("kreise"), "Gegenprobe: ein unbekannter Weg liefert nicht die Liste");
    }

    [TestCase("?seite=0", "lesen.seite-ungueltig")]
    [TestCase("?seite=-1", "lesen.seite-ungueltig")]
    [TestCase("?seite=abc", "lesen.seite-ungueltig")]
    [TestCase("?seite=99999999999", "lesen.seite-ungueltig")]
    [TestCase("?seite=1&seite=2", "lesen.seite-ungueltig")]
    [TestCase("?seite=", "lesen.seite-ungueltig")]
    [TestCase("?proSeite=100000", "anfrage.ungueltig")]
    [TestCase("?proSeite=0&seite=1", "anfrage.ungueltig")]
    public async Task B8_Eine_ungueltige_Abfrage_ist_400_und_nie_die_ganze_Liste(string abfrage, string code)
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();

        var antwort = await welt.Api.SendeAsync(HttpMethod.Get, NummernkreiseApi.Pfad + abfrage, null, null, welt.Sa);

        Assert.That((antwort.Status, BenutzerAnlegen.FehlercodeAus(antwort)), Is.EqualTo((400, code)), antwort.Inhalt);
    }

    [TestCase("Bearer ")]
    [TestCase("Bearer x")]
    [TestCase("Bearer kbe_0000000000000000000000000000000000000000000")]
    [TestCase("Basic eDp4")]
    public async Task R2_Ein_kaputter_Ausweis_ist_401_auch_mit_gueltigem_Cookie_und_faellt_nicht_auf_das_Cookie_zurueck(string autorisierung)
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        var vorher = await welt.ZustandAsync();

        var ohneCookie = await welt.Api.LegeAnAsync(null, "NEU", autorisierung);
        var mitGueltigemCookie = await welt.Api.LegeAnAsync(welt.Sa, "NEU", autorisierung);
        var umstellen = await welt.Api.StelleUmAsync(welt.Sa, Einkauf, "eigen", autorisierung);

        Assert.That(new[] { ohneCookie.Status, mitGueltigemCookie.Status, umstellen.Status }, Is.All.EqualTo(401));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
    }

    [TestCase("text/plain")]
    [TestCase("application/x-www-form-urlencoded")]
    [TestCase("multipart/form-data; boundary=x")]
    [TestCase(null)]
    public async Task R12_Ein_Formular_oder_ein_Text_von_einer_fremden_Seite_ist_415_und_aendert_nichts(string? typ)
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        await welt.WennDerSuperadminDenKreisAnlegtAsync("NUM");
        var vorher = await welt.ZustandAsync();
        var wege = new (HttpMethod Methode, string Pfad, string Koerper)[]
        {
            (HttpMethod.Post, NummernkreiseApi.Pfad, "{\"praefix\":\"NEU\"}"),
            (HttpMethod.Put, NummernkreiseApi.EinzelpfadVon("NUM"), "{\"praefix\":\"NUM\"}"),
            (HttpMethod.Put, NummernkreiseApi.ZuordnungspfadVon(Einkauf), "{\"kreis\":\"NUM\"}")
        };

        foreach (var (methode, pfad, koerper) in wege)
        {
            var antwort = await welt.Api.SendeAsync(methode, pfad, koerper, typ, welt.Sa);

            Assert.That((antwort.Status, BenutzerAnlegen.FehlercodeAus(antwort)), Is.EqualTo((415, "anfrage.kein-json")), $"{methode} {pfad}");
            Assert.That(antwort.Kopfzeilen, Has.None.StartsWith("access-control-allow-origin").IgnoreCase);
        }

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
    }

    [TestCase("/API/Nummernkreise")]
    [TestCase("/api/nummernkreise/")]
    [TestCase("/api/nummernkreise//NUM")]
    [TestCase("//api/nummernkreise")]
    [TestCase("/api/./nummernkreise")]
    [TestCase("/api/%2e/nummernkreise")]
    [TestCase("/api/nummernkreise%2F")]
    [TestCase("/api/nummernkreise.json")]
    [TestCase("/api/nummernkreise;x=1")]
    [TestCase("/%61pi/nummernkreise")]
    [TestCase("/api/%252e/nummernkreise")]
    public async Task R11_Jede_Schreibweise_des_Pfads_liefert_ohne_Anmeldung_nie_Daten_und_mi_nie_die_Kreise(string pfad)
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        await welt.WennDerSuperadminDenKreisAnlegtAsync("NUM");

        var anonym = await welt.Instanz.SendeRohAsync(pfad);
        var vonMi = await welt.Instanz.SendeRohAsync(pfad, $"Cookie: {welt.Mi}");

        Assert.That(anonym.Status, Is.AnyOf(401, 404, 400), pfad);
        Assert.That(System.Text.Encoding.UTF8.GetString(anonym.Koerper), Does.Not.Contain("NUM"));
        Assert.That(System.Text.Encoding.UTF8.GetString(vonMi.Koerper), Does.Not.Contain("\"kreise\""), pfad);
        Assert.That(vonMi.Status, Is.Not.EqualTo(500), pfad);
        var hatPunktsegment = System.Text.RegularExpressions.Regex.IsMatch(pfad, @"/(\.|%2[eE]){1,2}(/|$)");
        if (hatPunktsegment)
        {
            Assert.That((anonym.Status, System.Text.Encoding.UTF8.GetString(anonym.Koerper)), Is.EqualTo((400, "{\"fehler\":\"pfad.ungueltig\"}")), pfad);
            Assert.That((vonMi.Status, System.Text.Encoding.UTF8.GetString(vonMi.Koerper)), Is.EqualTo((400, "{\"fehler\":\"pfad.ungueltig\"}")), pfad);
        }
    }
}
