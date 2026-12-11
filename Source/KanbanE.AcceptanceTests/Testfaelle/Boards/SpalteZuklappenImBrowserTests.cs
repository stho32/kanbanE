using static KanbanE.AcceptanceTests.Testsprache.Boards.Spaltenlage;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class SpalteZuklappenImBrowserTests
{
    [Test]
    public async Task Wenn_Mira_sieben_Karten_zuklappt_dann_bleiben_sie_bis_zum_Aufklappen_verborgen()
    {
        await using var fall = await GegebenEntwicklungAsync();
        var karten = await fall.GegebenSiebenFertigeKartenAsync();
        await using var mira = await fall.WennEntwicklungOeffnetAsync("mi");
        var sicht = mira.Spaltenlage;
        await mira.Boardsicht.ZeigtKartenAsync(2, karten);

        await sicht.KlickeSchalterAsync(Fertig);
        await sicht.IstStreifenAsync(Fertig, 7);
        await sicht.HatAufklapphinweisAsync(Fertig, "Spalte aufklappen");
        await sicht.SchalterIstFokussiertAsync(Fertig);
        await sicht.HalteBoardlesenUndBeobachteErstesZeichnenAsync(await fall.IdDerSpalteAsync(Fertig), mira.NeuLadenAsync);
        await sicht.IstStreifenAsync(Fertig, 7);
        await sicht.WurdeNieMitKartenGezeichnetAsync();

        await sicht.KlickeSchalterAsync(Fertig);
        await sicht.SchalterIstFokussiertAsync(Fertig);
        await mira.Boardsicht.ZeigtKartenAsync(2, karten);
        await mira.NeuLadenAsync();
        await sicht.IstOffenAsync(Fertig);
        await mira.Boardsicht.ZeigtKartenAsync(2, karten);
    }

    [Test]
    public async Task Wenn_Mira_das_Board_wechselt_dann_bleibt_die_Lage_auf_Entwicklung_begrenzt()
    {
        await using var fall = await GegebenEntwicklungAsync();
        await fall.GegebenPlanungAsync();
        await using var mira = await fall.WennEntwicklungOeffnetAsync("mi");
        var sicht = mira.Spaltenlage;

        await sicht.KlickeSchalterAsync(Fertig);
        await sicht.IstStreifenAsync(Fertig, 0);
        await sicht.WechsleBoardAsync("planung");
        await mira.Boardsicht.ZeigtTitelAsync("Planung");
        foreach (var spalte in Spalten) await sicht.IstOffenAsync(spalte);
        await sicht.WechsleBoardAsync("entwicklung");
        await sicht.IstStreifenAsync(Fertig, 0);
    }

    [TestCase("jb")]
    [TestCase("tk")]
    [TestCase("mi")]
    public async Task Wenn_jede_Rolle_per_Tastatur_schaltet_dann_stimmen_Name_Zahl_und_Fokus(string person)
    {
        await using var fall = await GegebenEntwicklungAsync();
        await fall.GegebenKarteAsync(Offen, "Genau eine Karte");
        await fall.GegebenSiebenFertigeKartenAsync();
        await using var seite = await fall.WennEntwicklungOeffnetAsync(person);
        var sicht = seite.Spaltenlage;

        foreach (var (spalte, zahl) in new[] { (Offen, 1), (Arbeit, 0), (Fertig, 7) })
        {
            await sicht.IstOffenAsync(spalte);
            await sicht.HalteEnterAmSchalterAsync(spalte);
            await sicht.IstStreifenAsync(spalte, zahl);
            await sicht.SchalterIstFokussiertAsync(spalte);
        }

        await sicht.DrueckeAmSchalterAsync(Fertig, "Space");
        await sicht.IstOffenAsync(Fertig);
        await sicht.SchalterIstFokussiertAsync(Fertig);
    }

    [Test]
    public async Task Wenn_die_gemerkte_Lage_unlesbar_ist_dann_sind_alle_Spalten_offen()
    {
        await using var fall = await GegebenEntwicklungAsync();
        await using var mira = await fall.WennEntwicklungOeffnetAsync("mi");
        var sicht = mira.Spaltenlage;
        await sicht.KlickeSchalterAsync(Fertig);
        await sicht.IstStreifenAsync(Fertig, 0);

        await sicht.VerfaelscheLageAsync("{");
        await mira.NeuLadenAsync();

        foreach (var spalte in Spalten) await sicht.IstOffenAsync(spalte);
        Assert.That(mira.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_eine_verdeckte_Karte_per_Adresse_geoeffnet_wird_dann_folgt_der_Fokus_dem_Streifen()
    {
        await using var fall = await GegebenEntwicklungAsync();
        var karte = await fall.GegebenKarteAsync(Fertig, "Per Adresse erreichbar");
        await fall.GegebenKarteAsync(Fertig, "Auf der ersten Kartenseite");
        await using var mira = await fall.WennEntwicklungOeffnetAsync("mi");
        var sicht = mira.Spaltenlage;
        await sicht.BitteBeimNeuladenNurUmDieErsteKarteAsync();
        await mira.NeuLadenAsync();
        await mira.Boardsicht.ZeigtKartenAsync(2, "Auf der ersten Kartenseite");
        await sicht.KlickeSchalterAsync(Fertig);

        await sicht.OeffneKartenadresseAsync(karte);
        await mira.Aufgabenfenster.ZeigtKopfAsync("#1", "Per Adresse erreichbar");
        await mira.Aufgabenfenster.KlickeSchliessenAsync();

        await sicht.IstStreifenAsync(Fertig, 2);
        await sicht.SchalterIstFokussiertAsync(Fertig);
    }

    [Test]
    public async Task Wenn_Mira_in_der_zugeklappten_ersten_Spalte_anlegt_dann_folgt_der_Fokus_dem_Streifen()
    {
        await using var fall = await GegebenEntwicklungAsync();
        await using var mira = await fall.WennEntwicklungOeffnetAsync("mi");
        var sicht = mira.Spaltenlage;
        await sicht.KlickeSchalterAsync(Offen);
        await sicht.IstStreifenAsync(Offen, 0);

        await sicht.OeffneAnlageAmBoardAsync();
        await mira.Aufgabendialog.WennMiAnlegtAsync("Angelegt ohne Aufklappen");

        await sicht.IstStreifenAsync(Offen, 1);
        await sicht.SchalterIstFokussiertAsync(Offen);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_ein_Spaltenname_besondere_Zeichen_oder_Laenge_hat_dann_bleibt_er_zugaenglicher_Text(bool istLang)
    {
        await using var fall = await GegebenEntwicklungAsync();
        var name = "<b>x</b>";
        if (istLang) name = new string('W', 180);
        await fall.BenenneUmAsync(Fertig, name);
        await using var mira = await fall.WennEntwicklungOeffnetAsync("mi", 360);

        await mira.Spaltenlage.KlickeSchalterAsync(name);

        await mira.Spaltenlage.IstStreifenAsync(name, 0);
        if (istLang) await mira.Spaltenlage.NenntGekuerztenNamenImHinweisAsync(name);
    }

    [Test]
    public async Task Wenn_Tom_eine_Karte_in_Miras_Streifen_bewegt_dann_steigt_die_Zahl_still()
    {
        await using var fall = await GegebenEntwicklungAsync();
        await fall.GegebenSiebenFertigeKartenAsync();
        var karte = await fall.GegebenKarteAsync(Arbeit, "Zug von Tom");
        await using var mira = await fall.WennEntwicklungOeffnetAsync("mi");
        var sicht = mira.Spaltenlage;
        await mira.Beschreibung.WarteBisDerStromOffenIstAsync();
        await sicht.KlickeSchalterAsync(Fertig);
        await sicht.IstStreifenAsync(Fertig, 7);
        await sicht.IstStillAsync();
        await sicht.BeobachteAnsagenAsync();

        await fall.WennTomNachErledigtBewegtAsync(karte);

        await sicht.IstStreifenAsync(Fertig, 8);
        await sicht.SchalterIstFokussiertAsync(Fertig);
        await sicht.HatKeineAnsageErzeugtAsync();
    }

    [Test]
    public async Task Wenn_Tom_auf_dem_Streifen_loslaesst_dann_sendet_nur_das_offene_Vergleichsziel_einen_Zug()
    {
        await using var fall = await GegebenEntwicklungAsync();
        await fall.GegebenSiebenFertigeKartenAsync();
        await fall.GegebenKarteAsync(Arbeit, "Weitere Arbeit");
        await fall.GegebenKarteAsync(Arbeit, "Noch mehr Arbeit");
        await fall.GegebenKarteAsync(Arbeit, "Nicht auf Streifen ablegen");
        await using var tom = await fall.WennEntwicklungOeffnetAsync("tk");
        var sicht = tom.Spaltenlage;
        await sicht.KlickeSchalterAsync(Fertig);
        await sicht.IstStreifenAsync(Fertig, 7);
        Assert.That(await tom.Boardsicht.KartenanzahlAsync(1), Is.EqualTo(3));

        await sicht.ZieheErstAufDenStreifenDannInsOffeneZielAsync("Nicht auf Streifen ablegen", Fertig, Offen);

        await sicht.IstStreifenAsync(Fertig, 7);
        Assert.That(await tom.Boardsicht.KartenanzahlAsync(1), Is.EqualTo(2));
        Assert.That(tom.Konsolenfehler, Is.Empty);
    }

    [TestCase(320, false)]
    [TestCase(320, true)]
    [TestCase(360, false)]
    [TestCase(360, true)]
    [TestCase(1280, false)]
    [TestCase(1280, true)]
    public async Task Wenn_alle_Spalten_zu_sind_dann_sind_Streifen_lesbar_und_bis_in_die_Ecken_bedienbar(int breite, bool dunkel)
    {
        await using var fall = await GegebenEntwicklungAsync();
        await using var mira = await fall.WennEntwicklungOeffnetAsync("mi", breite, dunkel);
        var sicht = mira.Spaltenlage;
        await sicht.IstImFarbschemaAsync(dunkel);
        foreach (var spalte in Spalten) await sicht.KlickeSchalterAsync(spalte);
        await sicht.PasstOhneQuerscrollenAsync();

        foreach (var spalte in Spalten)
        {
            await sicht.IstStreifenAsync(spalte, 0);
            var mindestbreite = 48;
            if (breite == 1280) mindestbreite = 44;
            await sicht.PruefeGestaltAsync(spalte, mindestbreite);
            await sicht.KlickeSchalterAsync(spalte);
        }
    }
}
