using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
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
    [TestCase("[]")]
    [TestCase("kein JSON")]
    public async Task N3_N6_Wenn_der_Koerper_keine_Wechseleingabe_ist_dann_wird_nichts_gespeichert(string inhalt)
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await register.TrageEinAsync(Gitreview);

        await register.ErwarteUngeeignetenWechselkoerperAsync(KanbanD.Kuerzel, inhalt, "application/json", 400, "anfrage.ungueltig");

        await register.ErwarteRegisterAsync(Gitreview, KanbanD);
        await register.ErwarteAnzahlAbgeloesterKuerzelAsync(0);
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
        await register.ErwarteKeineWarnungZuNeuemKuerzelAsync("kx", "kx");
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

        await register.ErwarteFehlendeBestaetigungAsync(KanbanD.Kuerzel, "kx", bestaetigung, nurInAbfrage);

        await register.ErwarteRegisterAsync(KanbanD);
        await register.ErwarteAnzahlAbgeloesterKuerzelAsync(0);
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
