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

    // Befund UX Muss 1 und Code B2 (Nacharbeit): die Rückfrage nennt den Verlust, den der Mensch gesehen hat; legt eine zweite Sitzung inzwischen eine Klasse an, löscht die alte
    // Bestätigung sie nicht — die Seite fragt mit dem neuen Verlust erneut.
    [TestCase("keine", "Keine Klassen mehr führen?", "Sie erscheint auf diesem Board als Text ohne Farbe.")]
    [TestCase("vorgabe", "Zur Vorgabe wechseln?", "Fehlt der Schlüssel in der Vorgabe, erscheint er auf diesem Board als Text ohne Farbe.")]
    public async Task Wenn_eine_zweite_Sitzung_waehrend_der_Rueckfrage_eine_Klasse_anlegt_dann_loescht_die_alte_Bestaetigung_sie_nicht_und_die_Seite_fragt_erneut(
        string ziel, string titel, string ende)
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();
        Assert.That((await welt.WaehleAsync("eigene")).Status, Is.EqualTo(200));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneKlassenUeberEinrichtenAsync();
        await mi.WaehltDieQuelleAsync(ziel);
        await mi.UebernimmtDieQuelleAsync();
        await mi.SiehtDieRueckfrageAsync(titel, $"Die 2 eigenen Klassen samt Bezeichnungen und Farben gehen verloren. Karten behalten ihre Klasse. {ende}");

        await welt.GegebenEigeneKlasseAsync("risiko", "Risiko", "orange");
        await mi.DieListeHinterDerRueckfrageFuehrtAsync("bug", "feature", "risiko");
        await mi.BestaetigtDieRueckfrageAsync();

        await mi.SiehtDieRueckfrageAsync(titel, $"Die Liste hat sich geändert. Die 3 eigenen Klassen samt Bezeichnungen und Farben gehen verloren. Karten behalten ihre Klasse. {ende}");
        var danach = await welt.LiesAsync();
        Assert.That((danach.Quelle, danach.Klassen.Select(klasse => klasse.Schluessel)), Is.EqualTo(("eigene", new[] { "bug", "feature", "risiko" })), "nichts wurde gelöscht");
        await mi.BestaetigtDieRueckfrageAsync();
        await mi.SiehtDieQuelleAsync(ziel == "keine" ? "Keine Klassen" : "Vorgabe der Instanz folgen", ziel == "keine" ? "Keine Klassen" : "Vorgabe der Instanz · nur lesbar");
        Assert.That((await welt.LiesAsync()).Quelle, Is.EqualTo(ziel));
    }

    // Befund Code-Wiederholung (Muss 1, unvollständig behoben): auch der Wechsel aus einer leeren eigenen Liste bindet sich an den gesehenen Stand (leer); legt eine zweite Sitzung
    // währenddessen eine Klasse an, wird sie nicht verworfen — der Server antwortet 409, die Seite fragt mit dem neuen Verlust.
    [TestCase("keine")]
    [TestCase("vorgabe")]
    public async Task Wenn_die_eigene_Liste_leer_ist_und_eine_zweite_Sitzung_waehrend_des_Sendens_eine_Klasse_anlegt_dann_bleibt_sie_und_die_Seite_fragt(string ziel)
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();
        await welt.WennDieLeereEigeneListeEntstehtAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneKlassenUeberEinrichtenAsync();
        await mi.SiehtDenLeerzustandAsync("Noch keine eigenen Klassen vorhanden.");
        var weg = await mi.HaeltDieNaechsteQuellenanfrageAsync();
        await mi.WaehltDieQuelleAsync(ziel);
        await mi.UebernimmtDieQuelleAsync();
        await weg.Angekommen.WaitAsync(TimeSpan.FromSeconds(20));

        await welt.GegebenEigeneKlasseAsync("neu", "Neu", "blue");
        weg.GibFrei();

        var titel = ziel == "keine" ? "Keine Klassen mehr führen?" : "Zur Vorgabe wechseln?";
        await mi.SiehtDieRueckfrageAsync(titel, "Die Liste hat sich geändert. Die eine eigene Klasse samt Bezeichnung und Farbe geht verloren. Karten behalten ihre Klasse. "
            + (ziel == "keine" ? "Sie erscheint auf diesem Board als Text ohne Farbe." : "Fehlt der Schlüssel in der Vorgabe, erscheint er auf diesem Board als Text ohne Farbe."));
        var danach = await welt.LiesAsync();
        Assert.That((danach.Quelle, danach.Klassen.Select(klasse => klasse.Schluessel)), Is.EqualTo(("eigene", new[] { "neu" })), "die Klasse der zweiten Sitzung bleibt");
    }

    // Befund Gate (Rennen in board-klassen.js): kommt die Lesung nach dem 409 früher zurück als eine jüngere (Weckruf der zweiten Sitzung), wertet die Seite den alten Stand aus und
    // fragt nie. Die Antworten treffen hier in der ungünstigen Reihenfolge ein: erst die Lesung nach dem 409, später die jüngere mit beiden Klassen.
    [TestCase("keine")]
    [TestCase("vorgabe")]
    public async Task Wenn_die_Lesung_nach_dem_Konflikt_vor_einer_juengeren_Lesung_zurueckkommt_dann_fragt_die_Seite_mit_dem_Stand_der_juengeren(string ziel)
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();
        await welt.WennDieLeereEigeneListeEntstehtAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneKlassenUeberEinrichtenAsync();
        await mi.SiehtDenLeerzustandAsync("Noch keine eigenen Klassen vorhanden.");
        var weg = await mi.HaeltDieNaechsteQuellenanfrageAsync();
        var lesungen = await mi.HaeltDieBoardlesungenAsync();
        await mi.WaehltDieQuelleAsync(ziel);
        await mi.UebernimmtDieQuelleAsync();
        await weg.Angekommen.WaitAsync(TimeSpan.FromSeconds(20));
        await welt.GegebenEigeneKlasseAsync("neu", "Neu", "blue");
        await lesungen.WartetBisAsync(1);

        weg.GibFrei();
        await lesungen.WartetBisAsync(2);
        await welt.GegebenEigeneKlasseAsync("zwei", "Zwei", "green");
        await lesungen.WartetBisAsync(3);
        var juengste = lesungen.Anzahl;
        lesungen.GibFreiBis(juengste - 1);
        await mi.LaesstDieFreigegebenenAntwortenEintreffenAsync();
        lesungen.GibFreiBis(juengste);

        var titel = ziel == "keine" ? "Keine Klassen mehr führen?" : "Zur Vorgabe wechseln?";
        await mi.SiehtDieRueckfrageAsync(titel, "Die Liste hat sich geändert. Die 2 eigenen Klassen samt Bezeichnungen und Farben gehen verloren. Karten behalten ihre Klasse. "
            + (ziel == "keine" ? "Sie erscheint auf diesem Board als Text ohne Farbe." : "Fehlt der Schlüssel in der Vorgabe, erscheint er auf diesem Board als Text ohne Farbe."));
        var danach = await welt.LiesAsync();
        Assert.That((danach.Quelle, danach.Klassen.Select(klasse => klasse.Schluessel)), Is.EqualTo(("eigene", new[] { "neu", "zwei" })), "beide Klassen bleiben");
    }

    // Befund UX Muss 2: „Entfernen“ gilt der Klasse, wie die Rückfrage sie genannt hat; hat eine zweite Sitzung sie inzwischen umbenannt, bleibt sie.
    [Test]
    public async Task Wenn_eine_zweite_Sitzung_die_Klasse_waehrend_der_Rueckfrage_umbenennt_dann_bleibt_sie_und_die_Seite_nennt_es()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();
        Assert.That((await welt.WaehleAsync("eigene")).Status, Is.EqualTo(200));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneKlassenUeberEinrichtenAsync();
        await mi.FrageEntfernenAsync("feature", "Funktion",
            "Die Klasse wird nur aus der Liste dieses Boards entfernt. Betroffene Karten zeigen hier weiterhin den Schlüssel „feature“, aber ohne Farbe.");

        Assert.That((await welt.Api.AendereAsync("entwicklung", "feature", welt.Mi, """{"bezeichnung":"Neue Funktion","farbe":"#b04a8c"}""")).Status, Is.EqualTo(200));
        await mi.SiehtDieKlasseMitBezeichnungAsync("feature", "Neue Funktion");
        await mi.BestaetigtDieRueckfrageAsync();

        await mi.SiehtDieMeldungAsync("Die Klasse wurde inzwischen geändert und nicht entfernt. Die Liste wurde aktualisiert.");
        await mi.SiehtDieKlassenAsync(true, ("bug", "Fehler"), ("feature", "Neue Funktion"));
        Assert.That((await welt.LiesAsync()).Klassen.Select(klasse => klasse.Bezeichnung), Is.EqualTo(new[] { "Fehler", "Neue Funktion" }));
    }

    // Befund UX Muss 3: „Speichern“ ändert nur das Feld, das der Mensch geändert hat; was eine zweite Sitzung am anderen Feld gespeichert hat, bleibt.
    [Test]
    public async Task Wenn_Mi_nur_den_Namen_aendert_und_eine_zweite_Sitzung_inzwischen_die_Farbe_geaendert_hat_dann_bleibt_die_neue_Farbe_und_umgekehrt()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();
        Assert.That((await welt.WaehleAsync("eigene")).Status, Is.EqualTo(200));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneKlassenUeberEinrichtenAsync();

        await mi.OeffneDasAendernAsync("bug");
        Assert.That((await welt.Api.AendereAsync("entwicklung", "bug", welt.Mi, """{"bezeichnung":"Fehler","farbe":"teal"}""")).Status, Is.EqualTo(200));
        await mi.AendertNurDieBezeichnungAsync("Defekt");
        await mi.SiehtDieKlasseMitBezeichnungAsync("bug", "Defekt");
        Assert.That((await welt.LiesAsync()).Klassen.First(), Is.EqualTo(new Klassenzeile("bug", "Defekt", "teal")), "die gespeicherte Farbe bleibt");

        await mi.OeffneDasAendernAsync("feature");
        Assert.That((await welt.Api.AendereAsync("entwicklung", "feature", welt.Mi, """{"bezeichnung":"Neue Funktion","farbe":"#b04a8c"}""")).Status, Is.EqualTo(200));
        await mi.AendertNurDieFarbeAsync("blue");
        await mi.SiehtDieKlassenAsync(true, ("bug", "Defekt"), ("feature", "Neue Funktion"));
        Assert.That((await welt.LiesAsync()).Klassen.Last(), Is.EqualTo(new Klassenzeile("feature", "Neue Funktion", "blue")), "der gespeicherte Name bleibt");
    }

    // Haben beide dasselbe Feld geändert, überschreibt keiner den anderen blind: die Seite nennt es, die Liste zeigt den gespeicherten Stand.
    [Test]
    public async Task Wenn_beide_Sitzungen_denselben_Namen_aendern_dann_speichert_Mi_nichts_und_die_Seite_nennt_es()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();
        Assert.That((await welt.WaehleAsync("eigene")).Status, Is.EqualTo(200));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneKlassenUeberEinrichtenAsync();

        await mi.OeffneDasAendernAsync("bug");
        Assert.That((await welt.Api.AendereAsync("entwicklung", "bug", welt.Mi, """{"bezeichnung":"Mangel","farbe":"red"}""")).Status, Is.EqualTo(200));
        await mi.SiehtDieKlasseMitBezeichnungAsync("bug", "Mangel");
        await mi.AendertNurDieBezeichnungAsync("Defekt");

        await mi.SiehtDieMeldungAsync("Die Klasse wurde inzwischen geändert. Deine Änderung wurde nicht gespeichert. Die Liste wurde aktualisiert.");
        await mi.SiehtDieKlassenAsync(true, ("bug", "Mangel"), ("feature", "Funktion"));
        Assert.That((await welt.LiesAsync()).Klassen.First(), Is.EqualTo(new Klassenzeile("bug", "Mangel", "red")), "gespeichert bleibt der Stand der anderen Sitzung");
    }

    // Nach dem Konflikt gibt es keinen Entwurf: das Formular zeigt beim erneuten Öffnen den frischen Stand ohne Hinweis; was die andere Sitzung geändert hat (auch ein anderes Feld), geht nicht verloren.
    [Test]
    public async Task Wenn_beim_Aendern_des_Namens_ein_Konflikt_entsteht_dann_bleibt_nach_dem_neuen_Eintippen_auch_die_fremde_Farbe()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();
        Assert.That((await welt.WaehleAsync("eigene")).Status, Is.EqualTo(200));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneKlassenUeberEinrichtenAsync();

        await mi.OeffneDasAendernAsync("bug");
        Assert.That((await welt.Api.AendereAsync("entwicklung", "bug", welt.Mi, """{"bezeichnung":"Mangel","farbe":"blue"}""")).Status, Is.EqualTo(200));
        await mi.AendertNurDieBezeichnungAsync("Defekt");
        await mi.SiehtDieMeldungAsync("Die Klasse wurde inzwischen geändert. Deine Änderung wurde nicht gespeichert. Die Liste wurde aktualisiert.");
        Assert.That((await welt.LiesAsync()).Klassen.First(), Is.EqualTo(new Klassenzeile("bug", "Mangel", "blue")), "gespeichert bleibt der Stand der anderen Sitzung");

        await mi.OeffneDasAendernAsync("bug");
        await mi.DasFormularZeigtDenStandDerKlasseAsync("Mangel", "blue");
        await mi.AendertNurDieBezeichnungAsync("Defekt");

        await mi.SiehtDieKlasseMitBezeichnungAsync("bug", "Defekt");
        Assert.That((await welt.LiesAsync()).Klassen.First(), Is.EqualTo(new Klassenzeile("bug", "Defekt", "blue")), "eigener Name und fremde Farbe");
    }

    // Gegenrichtung: Mi ändert die Farbe, die andere Sitzung Namen und Farbe; nach dem Konflikt und dem neuen Wählen bleibt der fremde Name.
    [Test]
    public async Task Wenn_beim_Aendern_der_Farbe_ein_Konflikt_entsteht_dann_bleibt_nach_dem_neuen_Waehlen_der_fremde_Name()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();
        Assert.That((await welt.WaehleAsync("eigene")).Status, Is.EqualTo(200));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneKlassenUeberEinrichtenAsync();

        await mi.OeffneDasAendernAsync("bug");
        Assert.That((await welt.Api.AendereAsync("entwicklung", "bug", welt.Mi, """{"bezeichnung":"Mangel","farbe":"blue"}""")).Status, Is.EqualTo(200));
        await mi.AendertNurDieFarbeAsync("teal");
        await mi.SiehtDieMeldungAsync("Die Klasse wurde inzwischen geändert. Deine Änderung wurde nicht gespeichert. Die Liste wurde aktualisiert.");

        await mi.OeffneDasAendernAsync("bug");
        await mi.DasFormularZeigtDenStandDerKlasseAsync("Mangel", "blue");
        await mi.AendertNurDieFarbeAsync("teal");

        await mi.SiehtDieKlasseMitBezeichnungAsync("bug", "Mangel");
        Assert.That((await welt.LiesAsync()).Klassen.First(), Is.EqualTo(new Klassenzeile("bug", "Mangel", "teal")), "fremder Name und eigene Farbe");
    }

    // Befund UX Sollte: Tab und Umschalt+Tab verlassen den Bestätigungsdialog nicht.
    [Test]
    public async Task Wenn_die_Rueckfrage_offen_ist_dann_kreisen_Tab_und_Umschalt_Tab_im_Dialog()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();
        Assert.That((await welt.WaehleAsync("eigene")).Status, Is.EqualTo(200));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneKlassenUeberEinrichtenAsync();
        await mi.FrageEntfernenAsync("feature", "Funktion",
            "Die Klasse wird nur aus der Liste dieses Boards entfernt. Betroffene Karten zeigen hier weiterhin den Schlüssel „feature“, aber ohne Farbe.");

        await mi.DerFokusKreistImDialogAsync();
    }

    // Befund Code B1: wer die Seite verlässt, während ein Quellenwechsel unterwegs ist, findet sie beim Wiederöffnen bedienbar — die späte Antwort hebt die Sperre nicht (mehr) auf
    // und ändert die neue Ansicht nicht.
    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_Mi_waehrend_des_Sendens_die_Seite_verlaesst_dann_ist_sie_beim_Wiederoeffnen_nicht_gesperrt(bool antwortErstNachDemWiederoeffnen)
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneKlassenUeberEinrichtenAsync();
        var weg = await mi.HaeltDieNaechsteQuellenanfrageAsync();
        await mi.WaehltDieQuelleAsync("eigene");
        await mi.UebernimmtDieQuelleAsync();
        await weg.Angekommen.WaitAsync(TimeSpan.FromSeconds(20));

        await mi.VerlaesstDieKlassenseiteZumBoardAsync("entwicklung");
        if (!antwortErstNachDemWiederoeffnen)
        {
            weg.GibFrei();
            await welt.WartetBisDieQuelleGesetztIstAsync("eigene");
        }

        await mi.OeffneKlassenUeberDieAdresseAsync("entwicklung");
        if (antwortErstNachDemWiederoeffnen)
        {
            await mi.DieKlassenseiteIstNichtGesperrtAsync();
            weg.GibFrei();
            await welt.WartetBisDieQuelleGesetztIstAsync("eigene");
        }

        await mi.DieKlassenseiteIstNichtGesperrtAsync();
        await mi.SiehtDieQuelleAsync("Eigene Klassen", "Eigene Klassen");
        await mi.WaehltDieQuelleAsync("keine");
        await mi.UebernimmtDieQuelleAsync();
        await mi.BestaetigtDieRueckfrageAsync();
        await mi.SiehtDieQuelleAsync("Keine Klassen", "Keine Klassen");
        await mi.DieKlassenseiteIstNichtGesperrtAsync();
    }
}
