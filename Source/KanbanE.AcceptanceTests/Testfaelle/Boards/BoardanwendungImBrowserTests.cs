using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00132 F0091 (I0078): die Seite „Einrichten · Anwendungen“, die Chips im Kopf des Boards und die Meldung im Register im Browser. Die Wortlaute sind die der freigegebenen Artboards
// D0008, D0007 und D0004.
[TestFixture, Category("Akzeptanz"), Category("Browser")]
public sealed class BoardanwendungImBrowserTests
{
    [Test]
    public async Task Wenn_Mi_Anwendungen_bindet_und_loest_dann_folgen_Haken_und_Kopf_ohne_Neuladen_und_eine_zweite_Sitzung_aendert_den_Stand()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.SiehtDieAnwendungenImKopfAsync();

        await mi.OeffneAnwendungenUeberDieAdresseAsync("entwicklung");
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", false), ("kd", "kanbanD", false));
        await mi.SetztDenHakenAsync("kd", true);
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", false), ("kd", "kanbanD", true));
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(await welt.LiesBoardAsync()), Is.EqualTo(new[] { "kd=kanbanD" }), "der Server hat die Bindung");

        Assert.That((await welt.BindeAsync("gw")).Status, Is.EqualTo(200));
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", true), ("kd", "kanbanD", true));
        await mi.SetztDenHakenAsync("kd", false);
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", true), ("kd", "kanbanD", false));

        await mi.OeffneDieBoardsichtAsync("entwicklung");
        await mi.SiehtDieAnwendungenImKopfAsync("gw: gitreviewA");
        Assert.That((await welt.BindeAsync("kd")).Status, Is.EqualTo(200));
        await mi.SiehtDieAnwendungenImKopfAsync("gw: gitreviewA", "kd: kanbanD");
        Assert.That((await welt.LoeseAsync("gw")).Status, Is.EqualTo(204));
        Assert.That((await welt.LoeseAsync("kd")).Status, Is.EqualTo(204));
        await mi.SiehtDieAnwendungenImKopfAsync();
    }

    [Test]
    public async Task Wenn_ein_Eingeladener_oder_eine_nicht_registrierte_Anwendung_die_Seite_trifft_dann_gilt_Kein_Recht_bzw_die_Meldung_mit_aktualisierter_Liste()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        await using var jb = await welt.ImBrowserAufEntwicklungAsync("jb");
        await jb.OeffneAnwendungenUeberDieAdresseOhneRechtAsync("entwicklung");
        await jb.SiehtKeinRechtFuerDieAnwendungenAsync();

        Assert.That((await welt.RegistriereAsync("zz", "Zetaware")).Status, Is.EqualTo(201));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneAnwendungenUeberDieAdresseAsync("entwicklung");
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", false), ("kd", "kanbanD", false), ("zz", "Zetaware", false));
        Assert.That((await welt.EntferneAnwendungAsync("zz")).Status, Is.EqualTo(204));

        await mi.SiehtDieZeileAsync("zz");
        await mi.SetztDenHakenNurAsync("zz", true);
        await mi.SiehtDieMeldungDerAnwendungenAsync("Die Anwendung gibt es unter diesem Kürzel nicht mehr. Die Liste wurde aktualisiert.");
        await mi.SiehtKeineZeileAsync("zz");
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", false), ("kd", "kanbanD", false));
    }

    [Test]
    public async Task Wenn_ein_Name_Markup_ist_dann_steht_er_nur_als_Text_und_lange_Namen_sind_im_Kopf_gekuerzt_und_per_Fokus_voll()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        const string lang = "AnwendungsverwaltungEntwicklungQualitaetssicherungProduktion";
        Assert.That((await welt.RegistriereAsync("ml", "<b>x</b>\"><img src=x onerror=window.__x=1>")).Status, Is.EqualTo(201));
        Assert.That((await welt.RegistriereAsync("qa", lang)).Status, Is.EqualTo(201));
        Assert.That((await welt.BindeAsync("ml")).Status, Is.EqualTo(200));
        Assert.That((await welt.BindeAsync("qa")).Status, Is.EqualTo(200));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", breite: 360);

        await mi.SiehtDieAnwendungenImKopfAsync("ml: <b>x</b>\"><img src=x onerror=window.__x=1>", "qa: " + lang);
        await mi.SiehtDenLangenNamenGekuerztMitVollemTitelAsync("qa", lang);
        await mi.SiehtDenKopfOhneWaagrechtesScrollenAsync();
        Assert.That(await mi.Anwendungen.SkriptLiefAsync(), Is.False, "kein Name wurde als Markup ausgeführt");
        await mi.OeffneAnwendungenUeberDieAdresseAsync("entwicklung");
        Assert.That(await mi.Anwendungen.SkriptLiefAsync(), Is.False);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_Mi_die_Anwendungen_bei_360_Pixel_nur_mit_der_Tastatur_bedient_dann_ist_alles_erreichbar_der_Fokus_sichtbar_und_jeder_Text_haelt_4_5_zu_1(bool dunkel)
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", dunkel, breite: 360);
        await mi.OeffneAnwendungenUeberDieAdresseAsync("entwicklung");

        await mi.DieTastaturFuehrtDurchDieHakenAsync(2);
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", true), ("kd", "kanbanD", false));
        await mi.JederTextDerAnwendungenHaelt45ZuEinInAllenThemenBei360PixelAsync("Kreuze die Anwendungen an", "Das Register pflegt der Superadmin.", "gw", "gitreviewA");
    }

    [Test]
    public async Task Wenn_der_Superadmin_eine_gebundene_Anwendung_entfernen_will_dann_nennt_die_Zeile_aktive_und_archivierte_Boards()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        Assert.That((await welt.BindeAsync("kd")).Status, Is.EqualTo(200));
        await using var sa = await welt.ImBrowserAsync("superadmin");
        await sa.Anwendungen.OeffneUeberAdresseAsync();

        await sa.Anwendungen.EntferneInGebrauchAsync(new Anwendungszeile("kd", "kanbanD", null), "kanbanD ist an 1 aktives Board gebunden. Löse zuerst diese Bindung.");
    }
}
