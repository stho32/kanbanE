using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00117 F0081 (I0075): die Seite „Einrichten · Spalten“ im Browser — Liste, Ordnen per Tastatur mit Ansage, Nachladen offener Sichten,
// Anlegen und Umbenennen mit Meldungen am Feld, Rückfrage beim Entfernen, Fremdtext, Darstellung. Die Wortlaute sind die des freigegebenen Artboards.
[TestFixture]
[Category("Akzeptanz")]
public sealed class SpaltenEinrichtenImBrowserTests
{
    [Test]
    public async Task Wenn_Mi_Einrichten_Spalten_oeffnet_dann_sieht_sie_Spalten_Kartenzahl_und_Abschluss_und_Tk_hat_keinen_Zugang()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();
        for (var karte = 1; karte <= 3; karte++)
        {
            Assert.That((await new AufgabeApi(welt.Vergabe.Instanz).LegeAnAsync(welt.Mi, $"Erledigte Karte {karte}", "entwicklung", null, await welt.IdAsync("Erledigt"))).Status, Is.EqualTo(201));
        }

        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();
        await mi.SiehtDieSpaltenAsync(("Zu erledigen", "0 Karten", false), ("In Arbeit", "0 Karten", false), ("Erledigt", "3 Karten", true));

        await using var tk = await welt.ImBrowserAufEntwicklungAsync("tk");
        await tk.OeffneAllgemeinUeberEinrichtenOhneRechtAsync();
        await tk.OeffneSpaltenPerAdresseAsync("entwicklung");
        await tk.SiehtKeinRechtMitWegZurueckAsync();
    }

    [Test]
    public async Task Wenn_Mi_per_Tastatur_ordnet_dann_hoert_man_die_Stelle_und_Tk_sieht_die_neue_Folge_ohne_Neuladen()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await using var tk = await welt.ImBrowserAufEntwicklungAsync("tk");
        await tk.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "0"), ("Erledigt", "0"));
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        await mi.OrdnePerTastaturNachUntenAsync("Zu erledigen");

        await mi.DannHoertManUndSiehtDieNeueStelleAsync("Zu erledigen an Stelle 2 von 3", "Zu erledigen", "runter");
        await mi.SiehtDieSpaltenAsync(("In Arbeit", "0 Karten", false), ("Zu erledigen", "0 Karten", false), ("Erledigt", "0 Karten", true));
        await tk.Boardsicht.ZeigtSpaltenAsync(("In Arbeit", "0"), ("Zu erledigen", "0"), ("Erledigt", "0"));
    }

    [Test]
    public async Task Wenn_die_Abschlussspalte_wechselt_dann_sagt_die_Seite_es_vorher_und_Abbrechen_sendet_nichts()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        await mi.WirdWegenAbschlusswechselVorherGewarntAsync("Erledigt", "Abschlussspalte wechselt. Danach ist „In Arbeit“ die Abschlussspalte statt „Erledigt“.");

        Assert.That(mi.Ordnungsanfragen, Is.Zero, "bis zur beschrifteten Aktion geht keine Anfrage hinaus");
        await mi.BrichtDieOrdnungAbAsync();
        Assert.That(mi.Ordnungsanfragen, Is.Zero);
        await mi.SiehtDieSpaltenAsync(("Zu erledigen", "0 Karten", false), ("In Arbeit", "0 Karten", false), ("Erledigt", "0 Karten", true));
    }

    [Test]
    public async Task Wenn_Mi_anlegt_und_umbenennt_dann_stehen_Meldungen_am_Feld_und_Tk_sieht_Bau_ohne_Neuladen()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await using var tk = await welt.ImBrowserAufEntwicklungAsync("tk");
        await tk.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "0"), ("Erledigt", "0"));
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        await mi.LegeSpalteAnAsync("QA", "3 · Vor „Erledigt“");
        await mi.SiehtDieSpaltenAsync(("Zu erledigen", "0 Karten", false), ("In Arbeit", "0 Karten", false), ("QA", "0 Karten", false), ("Erledigt", "0 Karten", true));

        await mi.BenenneSpalteUmAsync("In Arbeit", "erledigt");
        await mi.SiehtAmNamensfeldAsync("Dieser Name ist bereits vergeben. Wähle einen anderen Namen.");
        await mi.DasNamensfeldBehaeltAsync("erledigt");
        await mi.BrichtDasFormularAbAsync();
        await mi.SiehtDasFormularNichtMehrAsync();
        await mi.BenenneSpalteUmAsync("In Arbeit", "Bau");

        await mi.SiehtDieSpaltenAsync(("Zu erledigen", "0 Karten", false), ("Bau", "0 Karten", false), ("QA", "0 Karten", false), ("Erledigt", "0 Karten", true));
        await tk.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("Bau", "0"), ("QA", "0"), ("Erledigt", "0"));
    }

    [Test]
    public async Task Wenn_das_Board_50_aktive_Spalten_hat_dann_zeigt_die_Seite_die_Abweisung_und_der_Name_bleibt_stehen()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();
        for (var nummer = 4; nummer <= 50; nummer++)
        {
            Assert.That((await welt.Api.LegeAnAsync("entwicklung", welt.Mi, $$"""{"name":"Spalte {{nummer}}"}""")).Status, Is.EqualTo(201));
        }

        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        await mi.LegeSpalteAnAsync("Einundfünfzigste");

        await mi.SiehtAmFormularAsync("Das Board hat bereits 50 aktive Spalten. Entferne eine leere Spalte, bevor du eine weitere anlegst.");
        await mi.DasNamensfeldBehaeltAsync("Einundfünfzigste");
    }

    [Test]
    public async Task Wenn_Mi_doppelt_auf_Anlegen_klickt_dann_geht_genau_eine_Anfrage_hinaus()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        await mi.LegeSpalteMitDoppelklickAnAsync("QA");

        await mi.SiehtDieSpaltenAsync(("Zu erledigen", "0 Karten", false), ("In Arbeit", "0 Karten", false), ("Erledigt", "0 Karten", false), ("QA", "0 Karten", true));
        Assert.That(mi.Anlegeanfragen, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_Mi_eine_Spalte_mit_Karten_entfernen_will_dann_fragt_die_Seite_zurueck_und_der_Server_lehnt_ab()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();
        for (var karte = 1; karte <= 3; karte++)
        {
            Assert.That((await new AufgabeApi(welt.Vergabe.Instanz).LegeAnAsync(welt.Mi, $"Erledigte Karte {karte}", "entwicklung", null, await welt.IdAsync("Erledigt"))).Status, Is.EqualTo(201));
        }

        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        await mi.EntfernenFragtZurueckAsync("Erledigt", "Die Spalte hat 3 Karten. Nur leere Spalten lassen sich entfernen.");
        await mi.BrichtDieRueckfrageAbAsync();
        Assert.That(mi.Entfernenanfragen, Is.Zero, "Abbrechen sendet nichts");

        await mi.EntfernenFragtZurueckAsync("Erledigt", "Die Spalte hat 3 Karten. Nur leere Spalten lassen sich entfernen.");
        await mi.BestaetigtDasEntfernenAsync();

        await mi.SiehtAnDerZeileAsync("Erledigt", "Die Spalte enthält 3 Karten (auch archivierte) und kann nicht entfernt werden.");
        Assert.That(mi.Entfernenanfragen, Is.EqualTo(1));
        await mi.SiehtDieSpaltenAsync(("Zu erledigen", "0 Karten", false), ("In Arbeit", "0 Karten", false), ("Erledigt", "3 Karten", true));
    }

    [Test]
    public async Task Wenn_Mi_eine_leere_Spalte_entfernt_dann_verschwindet_sie_und_der_Fokus_geht_zur_naechsten_Zeile()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        await mi.EntfernenFragtZurueckAsync("In Arbeit", "Die Spalte hat 0 Karten. Sie verschwindet vom Board. Frühere Spaltenwechsel bleiben erhalten.");
        await mi.BestaetigtDasEntfernenAsync();

        await mi.SiehtDieSpaltenAsync(("Zu erledigen", "0 Karten", false), ("Erledigt", "0 Karten", true));
        await mi.FokusLiegtAufZeileAsync("Erledigt");
    }

    [Test]
    public async Task Wenn_ein_Spaltenname_Markup_ist_dann_steht_er_als_Text_auf_Seite_und_Board_und_kein_Skript_laeuft()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();
        const string name = "<img src=x onerror=\"window.__x=1\">";
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        await mi.LegeSpalteAnAsync(name, "1 · Vor „Zu erledigen“");

        await mi.SiehtDieSpaltenAsync((name, "0 Karten", false), ("Zu erledigen", "0 Karten", false), ("In Arbeit", "0 Karten", false), ("Erledigt", "0 Karten", true));
        await mi.NenntDenNamenNurAlsTextAsync(name);
        await mi.GehtZumBoardAsync("entwicklung");
        await mi.Boardsicht.ZeigtSpaltenAsync((name, "0"), ("Zu erledigen", "0"), ("In Arbeit", "0"), ("Erledigt", "0"));
        await mi.PruefeKeinSkriptUndKeinMarkupAufDemBoardAsync();
    }

    [TestCase(false, 1120)]
    [TestCase(true, 1120)]
    [TestCase(false, 360)]
    [TestCase(true, 360)]
    public async Task Wenn_die_Seite_hell_oder_dunkel_und_breit_oder_schmal_ist_dann_ist_sie_ohne_waagrechtes_Scrollen_mit_grossen_Zielen_bedienbar(bool dunkel, int breite)
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", dunkel, breite);
        await mi.OeffneSpaltenUeberEinrichtenAsync();
        await mi.SiehtDieSpaltenAsync(("Zu erledigen", "0 Karten", false), ("In Arbeit", "0 Karten", false), ("Erledigt", "0 Karten", true));

        // Schmal (Handy) gilt 44 px, breit das Ziel des Bestands (24 px, `--kd-ziel`).
        var mindestgroesse = breite < 600 ? 44 : 24;
        await mi.SpaltenseiteLiestKeineBreiterAlsDasFensterAsync(mindestgroesse);
    }
}
