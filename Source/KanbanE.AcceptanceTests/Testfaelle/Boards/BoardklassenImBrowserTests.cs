using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00123 F0088 (I0077): die Seite „Einrichten · Klassen“ im Browser — Quelle mit Rückfrage, Pflege der eigenen Liste mit Meldungen am Feld, Nachladen der Karten
// ohne Neuladen, Fremdtext, Darstellung. Die Wortlaute sind die des freigegebenen Artboards D0008.
[TestFixture, Category("Akzeptanz"), Category("Browser")]
public sealed class BoardklassenImBrowserTests
{
    [Test]
    public async Task Wenn_Mi_die_Quelle_wechselt_dann_fragt_die_Seite_vor_dem_Verlust_und_Tk_sieht_die_Karte_ohne_Neuladen_mit_Farbe_oder_als_Text()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();
        await welt.GegebenEigeneKlasseAsyncUeberQuelleAsync();
        var karte = await welt.GegebenEineKarteMitKlasseAsync("Login reparieren", "risiko");
        Assert.That((await welt.WaehleAsync("vorgabe")).Status, Is.EqualTo(200));
        await using var tk = await welt.ImBrowserAufEntwicklungAsync("tk");
        await tk.Boardsicht.KlasseIstAsync(karte, "risiko", bekannt: false);
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneKlassenUeberEinrichtenAsync();

        await mi.SiehtDieQuelleAsync("Vorgabe der Instanz folgen", "Vorgabe der Instanz · nur lesbar");
        await mi.SiehtDieKlassenAsync(false, ("bug", "Fehler"), ("feature", "Funktion"));
        await mi.WaehltDieQuelleAsync("eigene");
        await mi.UebernimmtDieQuelleAsync();
        await mi.SiehtDieQuelleAsync("Eigene Klassen", "Eigene Klassen");
        await mi.SiehtDieKlassenAsync(true, ("bug", "Fehler"), ("feature", "Funktion"));
        await mi.LegeKlasseAnAsync("risiko", "Risiko", "orange");
        await mi.SiehtDieKlassenAsync(true, ("bug", "Fehler"), ("feature", "Funktion"), ("risiko", "Risiko"));
        await mi.FokusLiegtAufKlasseAsync("risiko");
        await tk.Boardsicht.KlasseIstAsync(karte, "Risiko", bekannt: true);

        var vorher = mi.Quellenanfragen;
        await mi.WaehltDieQuelleAsync("keine");
        await mi.UebernimmtDieQuelleAsync();
        await mi.SiehtDieRueckfrageAsync("Keine Klassen mehr führen?",
            "Die 3 eigenen Klassen samt Bezeichnungen und Farben gehen verloren. Karten behalten ihre Klasse. Sie erscheint auf diesem Board als Text ohne Farbe.");
        await mi.BrichtDieRueckfrageAbUndDerFokusKehrtZurueckAsync("#bk-quelle-senden");
        Assert.That(mi.Quellenanfragen, Is.EqualTo(vorher), "Abbrechen sendet nichts");
        await mi.UebernimmtDieQuelleAsync();
        await mi.BrichtDieRueckfragePerEscapeAbAsync();
        Assert.That(mi.Quellenanfragen, Is.EqualTo(vorher), "Escape sendet nichts");
        await mi.UebernimmtDieQuelleAsync();
        await mi.BestaetigtDieRueckfrageAsync();

        await mi.SiehtDieQuelleAsync("Keine Klassen", "Keine Klassen");
        await mi.SiehtDieKeineKlassenAsync();
        Assert.That(mi.Quellenanfragen, Is.EqualTo(vorher + 1));
        await tk.Boardsicht.KlasseIstAsync(karte, "risiko", bekannt: false);

        await mi.WaehltDieQuelleAsync("vorgabe");
        await mi.UebernimmtDieQuelleAsync();
        await mi.SiehtDieKlassenAsync(false, ("bug", "Fehler"), ("feature", "Funktion"));
    }

    [Test]
    public async Task Wenn_Mi_die_eigene_Liste_pflegt_dann_stehen_Meldungen_am_Feld_der_Fokus_folgt_und_Fremdtext_bleibt_Text()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();
        Assert.That((await welt.WaehleAsync("eigene")).Status, Is.EqualTo(200));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneKlassenUeberEinrichtenAsync();

        await mi.LegeKlasseAnAsync("BUG", "Neu", "red");
        await mi.SiehtAmFeldAsync("schluessel", "Gib einen gültigen Schlüssel ein. „none“ ist reserviert.");
        await mi.DasFormularBehaeltAsync("BUG", "Neu");
        await mi.LegeKlasseNeuAnAsync("bug", "Neu", "red");
        await mi.SiehtAmFeldAsync("schluessel", "Dieser Schlüssel ist auf diesem Board schon vergeben. Wähle einen anderen.");
        await mi.LegeKlasseNeuAnAsync("neu", "FEHLER", "red");
        await mi.SiehtAmFeldAsync("bezeichnung", "Diese Bezeichnung ist auf diesem Board schon vergeben. Wähle eine andere.");
        await mi.LegeKlasseNeuAnAsync("neu", "Neu", "#12");
        await mi.SiehtAmFeldAsync("farbe", "Die Farbe ist ungültig. Erlaubt ist ein Palettenname oder # mit sechs Hexziffern, zum Beispiel #b04a8c.");
        await mi.LegeKlasseNeuAnAsync("neu", "<img src=x onerror=\"window.__x=1\">", "#b04a8c");
        await mi.SiehtDieKlassenAsync(true, ("bug", "Fehler"), ("feature", "Funktion"), ("neu", "<img src=x onerror=\"window.__x=1\">"));
        await mi.FokusLiegtAufKlasseAsync("neu");
        await mi.NenntBezeichnungenNurAlsTextAsync();

        await mi.AendereKlasseAsync("bug", "Defekt", "teal");
        await mi.SiehtDieKlassenAsync(true, ("bug", "Defekt"), ("feature", "Funktion"), ("neu", "<img src=x onerror=\"window.__x=1\">"));
        await mi.FokusLiegtAufKlasseAsync("bug");

        await mi.FrageEntfernenAsync("feature", "Funktion",
            "Die Klasse wird nur aus der Liste dieses Boards entfernt. Betroffene Karten zeigen hier weiterhin den Schlüssel „feature“, aber ohne Farbe.");
        await mi.BrichtDieRueckfrageAbUndDerFokusKehrtZurueckAsync("#bk-liste li[data-schluessel='feature'] [data-aktion='entfernen']");
        Assert.That(mi.Klassenentfernungen, Is.Zero, "Abbrechen sendet nichts");
        await mi.FrageEntfernenAsync("feature", "Funktion",
            "Die Klasse wird nur aus der Liste dieses Boards entfernt. Betroffene Karten zeigen hier weiterhin den Schlüssel „feature“, aber ohne Farbe.");
        await mi.BestaetigtDieRueckfrageAsync();
        await mi.SiehtDieKlassenAsync(true, ("bug", "Defekt"), ("neu", "<img src=x onerror=\"window.__x=1\">"));
        await mi.FokusLiegtAufKlasseAsync("neu");
    }

    [Test]
    public async Task Wenn_die_eigene_Liste_leer_ist_dann_unterscheidet_die_Seite_sie_von_keine_Klassen_und_von_der_leeren_Vorgabe()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();
        await welt.WennDieLeereEigeneListeEntstehtAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneKlassenUeberEinrichtenAsync();

        await mi.SiehtDieQuelleAsync("Eigene Klassen", "Eigene Klassen");
        await mi.SiehtDenLeerzustandAsync("Noch keine eigenen Klassen vorhanden.");
        await mi.SiehtDieKlassenAsync(true);
        await mi.LegeKlasseAnAsync("neu", "Neu", "blue");
        await mi.SiehtDieKlassenAsync(true, ("neu", "Neu"));

        await welt.WennDieVorgabeLeerWirdAsync();
        await mi.WaehltDieQuelleAsync("vorgabe");
        await mi.UebernimmtDieQuelleAsync();
        await mi.BestaetigtDieRueckfrageAsync();
        await mi.SiehtDieQuelleAsync("Vorgabe der Instanz folgen", "Vorgabe der Instanz · nur lesbar");
        await mi.SiehtDenLeerzustandAsync("Die Instanz hat noch keine Klassen vorgegeben.");
        await mi.SiehtDieKlassenAsync(false);
    }

    [Test]
    public async Task Wenn_Tk_oder_Jb_die_Klassen_aufrufen_dann_gibt_es_keinen_Reiter_und_der_direkte_Aufruf_nennt_kein_Recht()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();
        foreach (var wer in new[] { "tk", "jb" })
        {
            await using var seite = await welt.ImBrowserAufEntwicklungAsync(wer);
            await seite.HatKeinenKlassenreiterAsync();
            await seite.OeffneKlassenPerAdresseAsync("entwicklung");
            await seite.SiehtKeinRechtMitWegZurueckZumBoardAsync();
        }
    }

    [TestCase(false, 1120)]
    [TestCase(true, 1120)]
    [TestCase(false, 360)]
    [TestCase(true, 360)]
    public async Task Wenn_die_Seite_hell_oder_dunkel_und_breit_oder_schmal_ist_dann_ist_sie_ohne_waagrechtes_Scrollen_mit_grossen_Zielen_bedienbar(bool dunkel, int breite)
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();
        Assert.That((await welt.WaehleAsync("eigene")).Status, Is.EqualTo(200));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", dunkel, breite);
        await mi.OeffneKlassenUeberDieAdresseAsync("entwicklung");
        await mi.SiehtDieKlassenAsync(true, ("bug", "Fehler"), ("feature", "Funktion"));
        await mi.LegeKlasseAnAsync("neu", "Neu", "red");

        await mi.KlassenseiteLiestKeineBreiterAlsDasFensterAsync(breite < 600 ? 44 : 24);
    }
}
