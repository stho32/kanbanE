using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testumgebung;
using static KanbanE.AcceptanceTests.Testsprache.Anwendungsregister.Registerpflege;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

[TestFixture, Category("Akzeptanz")]
public sealed class AnwendungskuerzelApiTests
{
    [TestCase("""{"neu":5}""")]
    [TestCase("""{"neu":["kx"]}""")]
    [TestCase("""{"neu":null}""")]
    [TestCase("""{"bestaetigt":true}""")]
    [TestCase("""{"neu":"kx","neu":"gw","bestaetigt":true}""")]
    [TestCase("""{"neu":"kx","name":"Anderer Name","bestaetigt":true}""")]
    [TestCase("""{"neu":"kx","repository":"anderer Text","bestaetigt":true}""")]
    [TestCase("""{"neu":"kx","id":1,"bestaetigt":true}""")]
    [TestCase("""{"neu":"kx","kuerzel":"gw","bestaetigt":true}""")]
    [TestCase("""{"neu":"\ud800","bestaetigt":true}""")]
    [TestCase("""{"neu":"\udc00","bestaetigt":true}""")]
    [TestCase("""{"neu":"\ude00\ud800","bestaetigt":true}""")]
    [TestCase("""{"\ud800":1,"neu":"kx","bestaetigt":true}""")]
    [TestCase("[]")]
    [TestCase("kein JSON")]
    public async Task N3_N6_Wenn_der_Koerper_keine_Wechseleingabe_ist_dann_wird_nichts_gespeichert(string inhalt)
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await register.TrageEinAsync(Gitreview);
        var vorher = await register.StandAsync();

        await register.ErwarteUngeeignetenWechselkoerperAsync(KanbanD.Kuerzel, inhalt, "application/json", 400, "anfrage.ungueltig");
        await register.ErwarteUngeeignetenWechselkoerperAsync(Gitreview.Kuerzel, inhalt, "application/json", 400, "anfrage.ungueltig");

        await register.ErwarteRegisterAsync(Gitreview, KanbanD);
        await register.ErwarteAnzahlAbgeloesterKuerzelAsync(0);
        await register.ErwarteStandUnveraendertAsync(vorher);
    }

    [Test]
    public async Task N3_Wenn_der_Koerper_rohe_ungueltige_Bytes_ist_zu_gross_oder_kein_JSON_dann_wird_er_vor_dem_Weg_abgewiesen_und_nie_protokolliert()
    {
        const string marke = "marke212y";
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        var vorher = await register.StandAsync();
        byte[] Koerper(byte[] wert) =>
            [.. "{\"neu\":\""u8, .. wert, .. "\",\"bestaetigt\":true,\"marke\":\"marke212y\"}"u8];

        await register.ErwarteUngueltigeBytesImWechselkoerperAsync(KanbanD.Kuerzel, Koerper([0xED, 0xA0, 0x80]));
        await register.ErwarteUngueltigeBytesImWechselkoerperAsync(KanbanD.Kuerzel, Koerper([0xC0, 0xAF]));
        await register.ErwarteUngeeignetenWechselkoerperAsync(KanbanD.Kuerzel, new string('x', 16385), "application/json", 413, "anfrage.zu-gross");
        await register.ErwarteUngeeignetenWechselkoerperAsync(KanbanD.Kuerzel, new string(' ', 1024 * 1024), "application/json", 413, "anfrage.zu-gross");
        await register.ErwarteUngeeignetenWechselkoerperAsync(KanbanD.Kuerzel, $$"""{"neu":"kx","bestaetigt":true,"{{marke}}":1}""",
            "text/plain", 415, "anfrage.kein-json");
        await register.ErwarteUngeeignetenWechselkoerperAsync(KanbanD.Kuerzel, $$"""{"neu":"kx","bestaetigt":true,"{{marke}}":1}""",
            "application/json", 400, "anfrage.ungueltig");

        await register.ErwarteStandUnveraendertAsync(vorher);
        var protokolliert = await register.ProtokollenthaeltAbweisungenAsync(4);
        Assert.That(protokolliert, Is.True, "Positivkontrolle: die Abweisungen stehen im Protokoll");
        Assert.That(register.Konsolenausgabe(), Has.None.Contains(marke), "nie der Körper im Protokoll");
    }

    [Test]
    public async Task N1_N4_Wenn_die_Abfrage_ungueltiges_UTF8_oder_Mehrdeutiges_enthaelt_dann_400_ohne_Zaehlung_und_ohne_Schreiben()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        var vorher = await register.StandAsync();

        await register.ErwarteUngueltigesUtf8InDerAbfrageAsync(KanbanD.Kuerzel);
        await register.ErwarteKeineWarnungZuNeuemKuerzelAsync(KanbanD.Kuerzel, "\uFFFD");
        await register.ErwarteUnklareAbfragenAbgewiesenAsync(KanbanD.Kuerzel);

        await register.ErwarteStandUnveraendertAsync(vorher);
    }

    [Test]
    public async Task F2_Wenn_ueber_zwei_Stufen_zurueckgekehrt_wird_dann_bleibt_jedes_fruehere_Kuerzel_auch_fuer_dieselbe_Anwendung_vergeben()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await register.WechsleKuerzelAsync(KanbanD, "kx");
        await register.WechsleKuerzelAsync(KanbanD with { Kuerzel = "kx" }, "ky");
        var vorher = await register.StandAsync();

        await register.ErwarteKeineRueckkehrZumAbgeloestenKuerzelAsync("ky", "kx");
        await register.ErwarteKeineRueckkehrZumAbgeloestenKuerzelAsync("ky", "kd");
        await register.ErwarteAbgeloestesKuerzelGesperrtAsync("kx");

        await register.ErwarteStandUnveraendertAsync(vorher);
        var id = await register.AnwendungIdAsync("ky");
        Assert.That(await register.RegisterzeilenAsync(), Is.EqualTo(new Registerzeile[]
        {
            new("kd", id, true), new("kx", id, true), new("ky", id, false)
        }));
    }

    [Test]
    public async Task A7_H1_Wenn_Folgen_oder_Wechsel_antworten_dann_bleiben_Fremdtext_und_Kuerzel_aus_dem_Protokoll()
    {
        const string marke = "marke212";
        var anwendung = KanbanD with { Name = $"Name {marke}", Repository = $"ssh://host/{marke}" };
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(anwendung);
        await register.TrageEinAsync(Gitreview);
        var mi = await register.MeldeMiAnAsync();

        await register.ErwartePrivateAntwortenUndProtokollOhneFremdtextAsync(anwendung, marke, mi);

        await register.ErwarteRegisterAsync(Gitreview, anwendung with { Kuerzel = marke });
    }

    [Test]
    public async Task P8_Wenn_das_Kuerzel_abgeloest_ist_dann_wird_es_an_allen_Einzelwegen_wie_unbekannt_abgewiesen()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await register.WechsleKuerzelAsync(KanbanD, "kx");

        await register.ErwarteAbgeloestesKuerzelAnAllenEinzelwegenAsync("kd", "kx");
        await register.ErwarteRegisterAsync();
    }

    [Test]
    public async Task P8_Wenn_das_Kuerzel_abgeloest_ist_dann_verlangt_Herkunft_setzen_und_entfernen_das_aktuelle_Kuerzel()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:I0007");
        await fall.WennDerSuperadminDasAnwendungskuerzelWechseltAsync("kd", "kx");

        await fall.DannKannNurDieAktuelleAnwendungHerkunftAendernAsync(fall.Login, "kd", "kx", "I0007", "I0008");
    }

    [Test]
    public async Task Wenn_der_Superadmin_bestaetigt_dann_wechselt_nur_das_Kuerzel_und_das_alte_bleibt_vergeben()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await register.TrageEinAsync(Gitreview);

        await register.ErwarteLeereKuerzelfolgenAsync(KanbanD.Kuerzel, "kx");
        await register.WechsleKuerzelAsync(KanbanD, "kx");

        await register.ErwarteRegisterAsync(Gitreview, KanbanD with { Kuerzel = "kx" });
        await register.ErwarteAbgeloestesKuerzelGesperrtAsync(KanbanD.Kuerzel);
        await register.ErwarteKeineRueckkehrZumAbgeloestenKuerzelAsync("kx", KanbanD.Kuerzel);
        await register.ErwarteKeineRueckkehrZumAbgeloestenKuerzelAsync(Gitreview.Kuerzel, KanbanD.Kuerzel);
        await register.ErwarteKeineAufloesungEinesKuerzelsAsync(KanbanD.Kuerzel);
        await register.ErwarteKeineAufloesungEinesKuerzelsAsync("zz");
        await register.EntferneAsync("kx");
        await register.TrageEinAsync(KanbanD with { Kuerzel = "kx" });
        await register.ErwarteAbgeloestesKuerzelGesperrtAsync(KanbanD.Kuerzel);
    }

    [Test]
    public async Task A2_A3_Wenn_nur_ein_Key_oder_keine_Anmeldung_vorliegt_dann_bleiben_Folgen_und_Wechsel_geschlossen()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);

        await register.ErwarteSitzungspflichtBeimKuerzelwechselAsync(KanbanD.Kuerzel);
        await register.ErwarteRegisterAsync(KanbanD);
        await register.WechsleKuerzelAsync(KanbanD, "kx");
    }

    [Test]
    public async Task N1_N2_Wenn_ein_neues_Kuerzel_die_Form_verletzt_oder_unveraendert_ist_dann_gibt_es_keine_Warnung_und_keinen_Wechsel()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);

        foreach (var ungueltig in new[] { "KX", "kx ", " kx", "k-x", "kx\t", "ｋｘ", "kх", "kx\u200B", "", "kxabcdefg", KanbanD.Kuerzel })
        {
            await register.ErwarteKeineWarnungZuNeuemKuerzelAsync(KanbanD.Kuerzel, ungueltig);
            await register.ErwarteRegisterAsync(KanbanD);
        }

        await register.WechsleKuerzelAsync(KanbanD, "kx");
        var registerNachWechsel = await register.RegisterzeilenAsync();
        await register.ErwarteKeineWarnungZuNeuemKuerzelAsync("kx", "kx");
        Assert.That(await register.RegisterzeilenAsync(), Is.EqualTo(registerNachWechsel), "N2: kx → kx löst sich nicht selbst ab");
        await register.ErwarteAnzahlAbgeloesterKuerzelAsync(1);
    }

    [TestCase(null, false)]
    [TestCase("false", false)]
    [TestCase("null", false)]
    [TestCase("\"true\"", false)]
    [TestCase("1", false)]
    [TestCase("[true]", false)]
    [TestCase("{}", false)]
    [TestCase(null, true)]
    public async Task N5_Wenn_nicht_mit_dem_JSON_Wahrheitswert_true_bestaetigt_wird_dann_bleibt_das_Kuerzel(
        string? bestaetigung, bool nurInAbfrage)
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        var registerVorher = await register.RegisterzeilenAsync();

        await register.ErwarteFehlendeBestaetigungAsync(KanbanD.Kuerzel, "kx", bestaetigung, nurInAbfrage);

        await register.ErwarteRegisterAsync(KanbanD);
        await register.ErwarteAnzahlAbgeloesterKuerzelAsync(0);
        Assert.That(await register.RegisterzeilenAsync(), Is.EqualTo(registerVorher), "N5: die Registerzeilen sind Zeile für Zeile gleich");
        await register.WechsleKuerzelAsync(KanbanD, "kx");
        await register.ErwarteAnzahlAbgeloesterKuerzelAsync(1);
    }

    [TestCase("kd")]
    [TestCase("gw")]
    [TestCase("zz")]
    [TestCase("KD")]
    [TestCase("kd ")]
    [TestCase("5")]
    [TestCase("kx")]
    public async Task A1_Wenn_Mi_Folgen_oder_Wechsel_aufruft_dann_hat_das_Ziel_keinen_Einfluss_auf_die_Abweisung(string ziel)
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await register.TrageEinAsync(Gitreview);
        var mi = await register.MeldeMiAnAsync();

        await register.ErwarteKeinKuerzelrechtAsync(mi, ziel);

        await register.ErwarteRegisterAsync(Gitreview, KanbanD);
        await register.ErwarteLeereKuerzelfolgenAsync(KanbanD.Kuerzel, "kx");
    }
}
