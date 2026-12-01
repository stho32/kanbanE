using static KanbanE.AcceptanceTests.Testsprache.Anwendungsregister.Registerpflege;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

// Erwartet rot bis der jeweilige Programmeinstieg existiert.
[TestFixture, Category("Akzeptanz")]
public sealed class AnwendungsregisterApiTests
{
    [Test]
    public async Task Wenn_der_Superadmin_eintraegt_aendert_und_entfernt_dann_lesen_beide_das_aktuelle_Register()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.ErwarteRegisterAsync();
        await register.TrageEinAsync(KanbanD);
        await register.TrageEinAsync(Gitreview);
        var mi = await register.MeldeMiAnAsync();
        await register.ErwarteRegisterAsync(Gitreview, KanbanD);
        await register.ErwarteRegisterVonMiAsync(mi, Gitreview, KanbanD);

        var geaendert = KanbanD with { Name = "kanbanD Server", Repository = null };
        await register.AendereAsync(geaendert);
        await register.ErwarteRegisterAsync(Gitreview, geaendert);
        await register.EntferneAsync(KanbanD.Kuerzel);
        await register.ErwarteRegisterAsync(Gitreview);
        await register.ErwarteUnbekanntBeimEntfernenAsync(KanbanD.Kuerzel);
        await register.PruefeLesevertragAsync();
    }

    [Test]
    public async Task Wenn_Repositorytext_eingetragen_wird_dann_bleibt_er_unveraendert_oder_wird_abgewiesen()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        var kanbanD = KanbanD with { Repository = "ssh://höst/" + new string('ü', 489) };
        var gitreview = Gitreview with { Repository = new string('a', 499) + "😀" };
        await register.TrageEinAsync(kanbanD);
        await register.TrageEinAsync(gitreview);
        await register.ErwarteRegisterAsync(gitreview, kanbanD);
        foreach (var ungueltig in new[] { "", " x", "x ", "x\ny", "x\ty", new string('x', 501) })
        {
            await register.ErwarteEintragsfehlerAsync(new("neu", "Neu", ungueltig), "anwendung.repository-ungueltig");
            await register.ErwarteRegisterAsync(gitreview, kanbanD);
        }

        await register.ErwarteEintragsfehlerAsync(new("kd:x", "Neu", null), "anwendung.kuerzel-ungueltig");
        await register.ErwarteRegisterAsync(gitreview, kanbanD);
    }

    [Test]
    public async Task Wenn_Mi_pflegt_dann_bleibt_das_Register_unveraendert_und_Abweisungen_werden_protokolliert()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        var markierteAnwendung = KanbanD with { Name = "Namensmarke-2f4d", Repository = "Textmarke-2f4d" };
        await register.TrageEinAsync(markierteAnwendung);
        var mi = await register.MeldeMiAnAsync();
        await register.ErwartePflegeverboteAsync(mi, markierteAnwendung);
        await register.ErwarteLesesperreOhneSitzungAsync();
        await register.ErwarteKonflikteAsync(markierteAnwendung);
        await register.ErwarteRegisterAsync(markierteAnwendung);
        await register.AendereAsync(markierteAnwendung with { Name = "Neu" });
        await register.EntferneAsync(markierteAnwendung.Kuerzel);
        await register.PruefeProtokollAsync(markierteAnwendung);
    }

    [Test]
    public async Task Wenn_beide_Schreibwege_einen_unzulaessigen_Koerper_bekommen_dann_aendern_sie_nichts()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await register.ErwarteKoerpergrenzenAsync(KanbanD.Kuerzel);
        await register.ErwarteRegisterAsync(KanbanD);
    }

    [Test]
    public async Task Wenn_Anlagen_gleichzeitig_kommen_oder_50_eingetragen_sind_dann_bleibt_das_Register_begrenzt()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.ErwarteGenauEineAnlageBeiGleichzeitigkeitAsync(KanbanD);
        var weitere = Enumerable.Range(0, 49).Select(nummer => new Treiber.Anwendungszeile($"app{nummer:D2}", $"Test {nummer}", null));
        var eintraege = weitere.Append(KanbanD).ToArray();
        foreach (var anwendung in weitere)
        {
            await register.TrageEinAsync(anwendung);
        }

        await register.ErwarteVollesRegisterAsync(Gitreview);
        await register.ErwarteRegisterAsync(eintraege);
    }

    [Test]
    public async Task Wenn_Registertexte_Adressen_enthalten_dann_verbindet_sich_nur_die_Positivkontrolle()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.PruefeRepositorytextOhneVerbindungAsync();
    }
}
