using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class HandySichtImBrowserTests
{
    [TestCase(320)]
    [TestCase(360)]
    [TestCase(599)]
    [TestCase(600)]
    [TestCase(1280)]
    public async Task Wenn_Das_Board_Offen_Ist_dann_Passt_Die_Bahn_Zur_Breite(int breite)
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await welt.GegebenVierSpaltenAsync();
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", breite);

        await seite.HandySicht.PruefeBahnbreiteAsync(breite);
    }

    [Test]
    public async Task Wenn_Tom_Wischt_dann_Rastet_Die_Naechste_Spalte_Ein()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", 320);

        await seite.HandySicht.WischeNachLinksAsync();

        await seite.HandySicht.IstEingerastetAsync(1);
        await seite.HandySicht.PruefeWaehlernameAsync("In Arbeit, 2 von 3, 0 Karten");
    }

    [Test]
    public async Task Wenn_Tom_In_Einer_Langen_Spalte_Scrollt_dann_Bleiben_Die_Koepfe_Stehen()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        for (var nummer = 1; nummer <= 60; nummer++)
        {
            await welt.GegebenKarteAsync("In Arbeit", $"Karte {nummer}");
        }

        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", 320);
        await seite.HandySicht.BlaetterePerTippAsync(vor: true);
        await seite.HandySicht.IstEingerastetAsync(1);
        await seite.HandySicht.PruefeSenkrechtenBildlaufAsync(1);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_Der_Spaltenname_Lang_Ist_dann_Bleiben_Der_Name_Und_Die_Knoepfe_Erreichbar(bool dunkel)
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        var name = new string('W', 64);
        await welt.BenenneUmAsync("Zu erledigen", name);
        await using var seite = await welt.WennEntwicklungOeffnetAsync("mi", 320, dunkel);

        await seite.HandySicht.PruefeLangenSpaltenkopfAsync(name);
    }

    [Test]
    public async Task Wenn_Das_Fenster_Schmal_Wird_dann_Bleibt_Die_Breite_Spaltenlage_Gespeichert()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        const string karte = "Fertige Aufgabe";
        await welt.GegebenKarteAsync("Erledigt", karte);
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk");
        await seite.Spaltenlage.KlickeSchalterAsync("Erledigt");
        await seite.Spaltenlage.IstStreifenAsync("Erledigt", 1);
        var lage = await seite.Spaltenlage.GespeicherteLageAsync();
        Assert.That(lage, Is.Not.Null.And.Not.Empty);

        await seite.HandySicht.PruefeHandyOhneStreifenAsync();
        await seite.Boardsicht.ZeigtKartenAsync(2, karte);
        await seite.NeuLadenAsync();
        await seite.Boardsicht.ZeigtKartenAsync(2, karte);
        await seite.HandySicht.PruefeHandyOhneStreifenAsync();
        Assert.That(await seite.Spaltenlage.GespeicherteLageAsync(), Is.EqualTo(lage));

        await seite.HandySicht.VerbreitereSichtAsync();
        await seite.Spaltenlage.IstStreifenAsync("Erledigt", 1);
    }

    [Test]
    public async Task Wenn_Tom_Per_Tastatur_Eine_Spalte_Waehlt_dann_Folgen_Reihe_Ansage_Und_Fokus()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await welt.GegebenVierSpaltenAsync();
        foreach (var titel in new[] { "Karte 1", "Karte 2", "Karte 3" })
        {
            await welt.GegebenKarteAsync("In Arbeit", titel);
        }

        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", 320);
        var sicht = seite.HandySicht;
        await sicht.BeobachteSpaltenansagenAsync();
        await sicht.BlaetterePerTippAsync(vor: true);
        await sicht.PruefeEinzelneAnsageAsync("Spalte „In Arbeit“, 2 von 4, 3 Karten");
        await sicht.BlaetterePerTippAsync(vor: false);
        await sicht.IstEingerastetAsync(0);

        await sicht.WaehleZweiteSpalteMitTastaturAsync();

        await sicht.IstEingerastetAsync(1);
        await sicht.PruefeAnzeigeUndAnsageAsync("In Arbeit", 2, 4, "3 Karten");
    }

    [Test]
    public async Task Wenn_Die_Reihe_Zur_Ruhe_Kommt_dann_Wird_Nur_Die_Zielspalte_Angesagt()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await welt.GegebenVierSpaltenAsync();
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", 320);
        var sicht = seite.HandySicht;

        await sicht.BeobachteSpaltenansagenAsync();
        await sicht.RolleUeberZweiSpaltenAsync();
        await sicht.PruefeEinzelneAnsageAsync("Spalte „Prüfung“, 3 von 4, 0 Karten");
    }

    [Test]
    public async Task Wenn_Tom_Einmal_Ueber_Zwei_Spalten_Wischt_dann_Wird_Nur_Die_Zielspalte_Angesagt()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await welt.GegebenVierSpaltenAsync();
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", 320);
        var sicht = seite.HandySicht;
        await sicht.IstEingerastetAsync(0);
        await sicht.BeobachteSpaltenansagenAsync();

        await sicht.WischeUeberZweiSpaltenAsync();

        await sicht.IstEingerastetAsync(2);
        await sicht.PruefeWaehlernameAsync("Prüfung, 3 von 4, 0 Karten");
        await sicht.PruefeEinzelneAnsageAsync("Spalte „Prüfung“, 3 von 4, 0 Karten");
    }

    [Test]
    public async Task Wenn_Tom_In_Die_Naechste_Spalte_Tabbt_dann_Folgt_Der_Waehler()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await welt.GegebenKarteAsync("Zu erledigen", "Erste Aufgabe");
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", 320);
        var sicht = seite.HandySicht;

        await sicht.TabbeZurNaechstenSpalteAsync();
        await sicht.PruefeAnzeigeUndAnsageAsync("In Arbeit", 2, 3, "0 Karten");
        await sicht.BlaettereOhneAnimationZurueckAsync();
        await sicht.PruefeAnzeigeUndAnsageAsync("Zu erledigen", 1, 3, "1 Karte");
    }

    [Test]
    public async Task Wenn_Das_Board_Nur_Eine_Spalte_Hat_dann_Bleiben_Beide_Pfeile_Fokussierbar_Aber_Ohne_Wirkung()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await welt.GegebenNurDieErsteSpalteAsync();
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", 320);

        await seite.HandySicht.PruefeWaehlernameAsync("Zu erledigen, 1 von 1, 0 Karten");
        await seite.HandySicht.PruefeUnwirksamenRandpfeilAsync(vor: false, spalte: 0);
        await seite.HandySicht.PruefeUnwirksamenRandpfeilAsync(vor: true, spalte: 0);
    }

    [Test]
    public async Task Wenn_Tom_Eine_Karte_Per_Adresse_Oeffnet_Und_Schliesst_dann_Folgen_Fokus_Und_Waehler_Zur_Spalte()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await welt.GegebenVierSpaltenAsync();
        const string titel = "Aufgabe für die Prüfung";
        var karte = await welt.GegebenKarteAsync("Prüfung", titel);
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", 320);

        await seite.Spaltenlage.OeffneKartenadresseAsync(karte);
        await seite.Aufgabenfenster.ZeigtKopfAsync("#1", titel);
        await seite.Aufgabenfenster.KlickeSchliessenAsync();

        await seite.HandySicht.IstEingerastetAsync(2);
        await seite.HandySicht.KartenlinkHatFokusAsync(titel);
        await seite.HandySicht.PruefeAnzeigeUndAnsageAsync("Prüfung", 3, 4, "1 Karte");
    }

    [Test]
    public async Task Wenn_Tom_Blaettert_Oder_Eine_Spalte_Antippt_dann_Erreicht_Er_Jede_Spalte()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await welt.GegebenVierSpaltenAsync();
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", 320);
        var sicht = seite.HandySicht;
        var spalten = new[] { "Zu erledigen", "In Arbeit", "Prüfung", "Erledigt" };

        await sicht.PruefeUnwirksamenRandpfeilAsync(vor: false, spalte: 0);
        for (var index = 1; index < spalten.Length; index++)
        {
            await sicht.BlaetterePerTippAsync(vor: true);
            await sicht.IstEingerastetAsync(index);
        }
        await sicht.PruefeUnwirksamenRandpfeilAsync(vor: true, spalte: 3);
        await sicht.PruefeWaehlernameAsync("Erledigt, 4 von 4, 0 Karten");
        await sicht.PruefeSichtbareStellungAsync("4/4");
        await sicht.BlaetterePerTippAsync(vor: false);
        await sicht.IstEingerastetAsync(2);

        for (var quelle = 0; quelle < spalten.Length; quelle++)
        {
            for (var ziel = 0; ziel < spalten.Length; ziel++)
            {
                if (ziel == quelle) continue;
                await sicht.WaehlePerTippAsync(spalten[quelle]);
                await sicht.IstEingerastetAsync(quelle);
                await sicht.WaehlePerTippAsync(spalten[ziel]);
                await sicht.IstEingerastetAsync(ziel);
            }
        }
    }

    [Test]
    public async Task Wenn_Der_Waehler_Einen_Spaltennamen_Zeigt_dann_Bleibt_Er_Text()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        const string name = "<b>x</b>";
        await welt.BenenneUmAsync("Erledigt", name);
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", 320);

        await seite.HandySicht.PruefeSpaltennameAlsTextAsync(name);
        await seite.HandySicht.WaehlePerTippAsync(name);
        await seite.HandySicht.IstEingerastetAsync(2);
        await seite.HandySicht.PruefeWaehlernameAsync("<b>x</b>, 3 von 3, 0 Karten");
    }

    [TestCase(320)]
    [TestCase(360)]
    public async Task Wenn_Tom_Eine_Karte_Ueber_Den_Rand_Zieht_dann_Rastet_Die_Zielspalte_Ein(int breite)
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await welt.GegebenVierSpaltenAsync();
        const string karte = "Login reparieren";
        await welt.GegebenKarteAsync("Zu erledigen", karte);
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", breite);

        await seite.HandySicht.PruefeBahnbreiteAsync(breite);
        await seite.Boardsicht.ZieheAmRechtenRandBisErledigtAsync(karte, breite, zielspalte: 3);

        await seite.HandySicht.IstEingerastetAsync(3);
        await seite.HandySicht.PruefeWaehlernameAsync("Erledigt, 4 von 4, 1 Karte");
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_Tom_Den_Randzug_Abbricht_dann_Bleibt_Die_Karte_In_Der_Quellspalte(bool mitEscape)
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        const string karte = "Login reparieren";
        await welt.GegebenKarteAsync("Zu erledigen", karte);
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", 320);

        await seite.Boardsicht.BrichZugInBenachbarterSpalteAbAsync(karte, mitEscape);

        await seite.HandySicht.IstEingerastetAsync(0);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_Tom_Eine_Karte_In_Derselben_Spalte_Ablegt_dann_Wird_Nur_Eine_Neue_Position_Gesendet(bool anAlteStelle)
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        const string karte = "Login reparieren";
        await welt.GegebenKarteAsync("In Arbeit", "Nachbarkarte");
        await welt.GegebenKarteAsync("In Arbeit", karte);
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", 320);
        await seite.HandySicht.BlaetterePerTippAsync(vor: true);
        await seite.HandySicht.IstEingerastetAsync(1);

        await seite.Boardsicht.LegeTouchkarteInArbeitAbAsync(karte, anAlteStelle);

        await seite.HandySicht.IstEingerastetAsync(1);
    }

    [Test]
    public async Task Wenn_Mira_Das_Handyboard_Sieht_dann_Meldet_Der_Waechter_Keine_Verstoesse()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await welt.GegebenVierSpaltenAsync();
        await welt.GegebenKarteAsync("Zu erledigen", new string('W', 200));
        await using var seite = await welt.WennEntwicklungOeffnetAsync("mi", 320);

        await seite.HandySicht.PruefeSichtAsync();
    }

    [TestCase("mi", false)]
    [TestCase("mi", true)]
    [TestCase("jb", false)]
    [TestCase("jb", true)]
    [TestCase("superadmin", false)]
    [TestCase("superadmin", true)]
    [TestCase("lg", false)]
    [TestCase("lg", true)]
    public async Task Wenn_Jede_Spalte_Auf_Dem_Handy_Bedient_Wird_dann_Bleiben_Die_Ziele_Erreichbar(string rolle, bool dunkel)
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        if (rolle == "lg") await welt.GegebenLangerAnmeldenameAsync();
        await welt.GegebenVierSpaltenAsync();
        var spalten = new[] { "Zu erledigen", "In Arbeit", "Prüfung", "Erledigt" };
        for (var nummer = 1; nummer < 60; nummer++)
        {
            await welt.GegebenKarteAsync("In Arbeit", $"Karte {nummer}");
        }

        var langerTitel = new string('W', 200);
        foreach (var spalte in spalten)
        {
            var karte = await welt.GegebenKarteAsync(spalte, langerTitel);
            if (spalte == "In Arbeit") await welt.GegebenMerkmaleDerKarteAsync(karte);
        }

        await using var seite = await welt.WennEntwicklungOeffnetAsync(rolle, 320, dunkel);
        var sicht = seite.HandySicht;
        using var verstoesse = Assert.EnterMultipleScope();
        foreach (var breite in new[] { 320, 360 })
        {
            await sicht.StellHandyformatEinAsync(breite);
            for (var index = 0; index < spalten.Length; index++)
            {
                await sicht.WaehlePerTippAsync(spalten[index]);
                await sicht.IstEingerastetAsync(index);
                await sicht.PruefeSichtzustaendeAsync(index, langerTitel, darfBearbeiten: rolle != "jb");

                var hatNaechsteSpalte = index < spalten.Length - 1;
                await sicht.BlaetterePerTippAsync(vor: hatNaechsteSpalte);
                var nachbarspalte = index - 1;
                if (hatNaechsteSpalte) nachbarspalte = index + 1;
                await sicht.IstEingerastetAsync(nachbarspalte);
                await sicht.PruefeSichtAsync("Nachbarspalte");

                await sicht.WaehlePerTastaturAsync(index);
                await sicht.IstEingerastetAsync(index);
                await sicht.PruefeSichtAsync("Tastaturwahl");
                var hatNochUngeprueftenLinkenNachbarn = index > 0 && hatNaechsteSpalte;
                if (hatNochUngeprueftenLinkenNachbarn)
                {
                    await sicht.BlaetterePerTippAsync(vor: false);
                    await sicht.IstEingerastetAsync(index - 1);
                    await sicht.PruefeSichtAsync("Vorige Spalte");
                }
            }
        }
    }

    [TestCase(320, false)]
    [TestCase(320, true)]
    [TestCase(360, false)]
    [TestCase(360, true)]
    public async Task Wenn_Das_Reiterband_Quer_Scrollt_dann_Bleibt_Jeder_Reiter_Erreichbar(int breite, bool dunkel)
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        const string titel = "Aufgabe mit Reiterband";
        await welt.GegebenKarteAsync("Zu erledigen", titel);
        await using var seite = await welt.WennEntwicklungOeffnetAsync("mi", breite, dunkel);
        var sicht = seite.HandySicht;

        await sicht.PruefeReiterbandAsync(titel);
    }

    [Test]
    public async Task Wenn_Eine_Handyregel_Gebrochen_Wird_dann_Nennt_Der_Waechter_Den_Verstoss()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await welt.GegebenVierSpaltenAsync();
        await welt.GegebenKarteAsync("Zu erledigen", new string('W', 200));
        await using var seite = await welt.WennEntwicklungOeffnetAsync("mi", 320);
        var sicht = seite.HandySicht;

        await sicht.PruefeSichtAsync();
        foreach (var (css, verstoss) in new[]
        {
            (".bahn .plus{min-width:40px!important;width:40px!important}", "Zielgröße: plus"),
            ("#bahnen .bahn:first-child{min-width:340px}", "Keine ganze Spalte"),
            (".kz::after{content:'';flex:none;width:80px}", "Kopfzeilenbudget"),
            (".ka .titel{overflow-wrap:normal!important}", "Textüberlauf: titel"),
            (".titelzeile{overflow-x:auto}.titelzeile::after{content:'';flex:0 0 360px}", "Quer scrollender Behälter: board-titelzeile"),
            (".bahn-kopf::after{content:'';position:absolute;inset:0 0 auto;height:45px;z-index:5}", "Überdeckt: plus")
        })
        {
            await sicht.PruefeMitMutantAsync(css, verstoss);
        }
        await sicht.PruefeSichtAsync();
    }
}
