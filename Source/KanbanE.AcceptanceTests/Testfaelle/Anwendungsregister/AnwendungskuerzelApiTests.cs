using static KanbanE.AcceptanceTests.Testsprache.Anwendungsregister.Registerpflege;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

[TestFixture, Category("Akzeptanz")]
public sealed class AnwendungskuerzelApiTests
{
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

    [TestCase(null)]
    [TestCase("false")]
    [TestCase("null")]
    [TestCase("\"true\"")]
    [TestCase("1")]
    [TestCase("[true]")]
    [TestCase("{}")]
    public async Task N5_Wenn_nicht_mit_dem_JSON_Wahrheitswert_true_bestaetigt_wird_dann_bleibt_das_Kuerzel(string? bestaetigung)
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);

        await register.ErwarteFehlendeBestaetigungAsync(KanbanD.Kuerzel, "kx", bestaetigung);

        await register.ErwarteRegisterAsync(KanbanD);
        await register.WechsleKuerzelAsync(KanbanD, "kx");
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
