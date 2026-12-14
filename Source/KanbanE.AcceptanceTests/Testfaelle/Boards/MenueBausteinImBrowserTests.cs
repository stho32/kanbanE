using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class MenueBausteinImBrowserTests
{
    [Test]
    public async Task Wenn_ein_Eintrag_eine_Folge_hat_dann_wird_sie_genau_einmal_genannt()
    {
        await using var probe = await Menueprobe.StarteAsync();
        await probe.PruefeKuerzelAsync();
    }

    [Test]
    public async Task Wenn_ein_zweites_Menue_oeffnet_dann_wechselt_der_Anker_und_Text_bleibt_Text()
    {
        await using var probe = await Menueprobe.StarteAsync();
        await probe.OeffneAsync("Erstes Menü");
        await probe.ZeigtDreiEintraegeMitFokusAsync("Erstes Menü", "Erste Aktion");
        await probe.TextIstKeinMarkupAsync();

        await probe.OeffneAsync("Zweites Menü", letzter: true);

        await probe.ZeigtDreiEintraegeMitFokusAsync("Zweites Menü", "<b>x</b>");
        await probe.KnopfIstEingeklapptAsync("Erstes Menü");
        await probe.SchliesseAsync();
        await probe.IstGeschlossenMitFokusAsync("Zweites Menü");
    }

    [Test]
    public async Task Wenn_Pfeile_und_Sprungtasten_bedient_werden_dann_wechselt_der_Fokus_zyklisch()
    {
        await using var probe = await Menueprobe.StarteAsync();
        await probe.OeffneAsync("Erstes Menü");
        await probe.EintragIstFokussiertAsync("Erste Aktion");

        await probe.DrueckeUndPruefeFokusAsync("ArrowDown", "Gesperrte Aktion");
        await probe.DrueckeUndPruefeFokusAsync("ArrowDown", "<b>x</b>");
        await probe.DrueckeUndPruefeFokusAsync("ArrowDown", "Erste Aktion");
        await probe.DrueckeUndPruefeFokusAsync("ArrowUp", "<b>x</b>");
        await probe.DrueckeUndPruefeFokusAsync("Home", "Erste Aktion");
        await probe.DrueckeUndPruefeFokusAsync("End", "<b>x</b>");
    }

    [TestCase("Enter")]
    [TestCase("Space")]
    public async Task Wenn_ein_Eintrag_gewaehlt_wird_dann_laeuft_seine_Aktion_genau_einmal_nach_dem_Schliessen(string taste)
    {
        await using var probe = await Menueprobe.StarteAsync();
        await probe.OeffneAsync("Erstes Menü");
        await probe.DrueckeUndPruefeFokusAsync("ArrowDown", "Gesperrte Aktion");
        await probe.GesperrterEintragZeigtSeinenGrundAsync();

        await probe.DrueckeAsync(taste);
        await probe.EintragIstFokussiertAsync("Gesperrte Aktion");
        await probe.HatAktionenAsync();
        await probe.DrueckeUndPruefeFokusAsync("ArrowUp", "Erste Aktion");
        await probe.DrueckeAsync(taste);

        await probe.IstGeschlossenMitFokusAsync("Erstes Menü");
        await probe.HatAktionenAsync("Erste Aktion:0:Erstes Menü");
    }

    [TestCase("Escape", "Erstes Menü")]
    [TestCase("Tab", "Nachher")]
    [TestCase("Shift+Tab", "Vorher")]
    [TestCase("Klick", "Zweites Menü")]
    public async Task Wenn_das_Menue_ohne_Aktion_schliesst_dann_bleibt_der_Fokus_am_erwarteten_Ziel(string weg, string ziel)
    {
        await using var probe = await Menueprobe.StarteAsync();
        await probe.OeffneAsync("Erstes Menü");
        await probe.EintragIstFokussiertAsync("Erste Aktion");

        await probe.SchliesseUeberAsync(weg);

        await probe.IstGeschlossenMitFokusAsync(ziel, "Erstes Menü");
        await probe.HatAktionenAsync();
    }

    [TestCase("eingeladen", new string[0])]
    [TestCase("bearbeiten", new[] { "Karte hinzufügen" })]
    [TestCase("administrator", new[] { "Karte hinzufügen", "Spalte nach links", "Spalte nach rechts", "Spalten einrichten" })]
    [TestCase("unbekannt", new string[0])]
    public async Task Wenn_die_Eintragsfunktion_eine_Stufe_erhaelt_dann_liefert_sie_genau_die_erlaubten_Eintraege(string recht, string[] texte)
    {
        await using var probe = await Menueprobe.StarteAsync();

        Assert.That(await probe.TexteFuerRechtAsync(recht), Is.EqualTo(texte));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_Anker_am_Rand_steht_dann_bleiben_Menue_und_Ziel_im_Fenster(bool rechts)
    {
        await using var probe = await Menueprobe.StarteAsync();
        await probe.SetzeAnkerAnFensterrandAsync(rechts);

        await probe.OeffneAsync("Erstes Menü");

        await probe.PasstAmFensterrandAsync(rechts);
    }
}
