using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00131 F0098 (I0081): der Abschnitt „Fever-Chart“ auf der Seite „Einrichten · Berichte“ im Browser — Stand, nur Geändertes senden, Zurücksetzen als null, Meldungen am Feld, Recht, Nachladen
// ohne Neuladen, unbestätigte Antwort, Tastatur und Kontrast. Die Wortlaute sind die des Artboards D0008 #fever.
[TestFixture, Category("Akzeptanz"), Category("Browser")]
public sealed class FeverImBrowserTests
{
    private const string Vorgabestand = "-|95|5|10-70|30-100|tag|-";

    [Test]
    public async Task Wenn_Mi_Werte_setzt_und_zuruecksetzt_dann_sendet_die_Seite_nur_das_Geaenderte_und_null_je_Feld_und_zeigt_nach_jeder_Antwort_den_Serverstand()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        var steuerung = await mi.BeobachtetDieFeverAenderungenAsync();
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");

        await mi.SiehtDenFeverstandAsync(Vorgabestand);
        await mi.FeverSpeichernIstGesperrtAsync(true);
        foreach (var feld in new[] { "puffer", "perzentil", "wochentage", "gelb", "rot", "aufloesung", "zieltermin" })
        {
            await mi.FeverZuruecksetzenIstGesperrtAsync(feld, true);
        }

        await mi.GibtFeverEinAsync("puffer", "14");
        await mi.GibtFeverEinAsync("zieltermin", "31.03.2027");
        await mi.FeverSpeichernIstGesperrtAsync(false);
        await mi.SpeichertFeverAsync();
        await welt.DannLiestDieApiAsync("14|95|5|10-70|30-100|tag|2027-03-31|perzentil,wochentage,gelb,rot,aufloesung");
        await mi.SiehtDenFeverstandAsync("14|95|5|10-70|30-100|tag|31.03.2027");
        Assert.That(steuerung.Koerper.Single(), Is.EqualTo("""{"puffer":14,"zieltermin":"2027-03-31"}"""), "nur die geänderten Felder, Zahl als Zahl, Datum als JJJJ-MM-TT");
        await mi.SiehtDieFeverVorgabeAsync("puffer", "Vorgabe: kein Puffer");
        await mi.SiehtDieFeverVorgabeAsync("perzentil", "Vorgabe aktiv: 95");
        await mi.FeverSpeichernIstGesperrtAsync(true);

        await mi.GibtFeverEinAsync("wochentage", "7");
        await mi.SiehtDieFeverEinheitAsync("Kalendertage");
        await mi.GibtFeverEinAsync("gelb-von", "20");
        await mi.GibtFeverEinAsync("gelb-bis", "60");
        await mi.GibtFeverEinAsync("aufloesung", "monat");
        await mi.SpeichertFeverAsync();
        await welt.DannLiestDieApiAsync("14|95|7|20-60|30-100|monat|2027-03-31|perzentil,rot");
        Assert.That(steuerung.Koerper.Last(), Is.EqualTo("""{"wochentage":7,"gelb":{"von":20,"bis":60},"aufloesung":"monat"}"""), "die Zone als Paar, der Puffer bleibt");

        await mi.SetztFeverfeldZurueckAsync("puffer");
        await welt.DannLiestDieApiAsync("-|95|7|20-60|30-100|monat|2027-03-31|perzentil,rot");
        Assert.That(steuerung.Koerper.Last(), Is.EqualTo("""{"puffer":null}"""));
        await mi.SetztFeverfeldZurueckAsync("gelb");
        await welt.DannLiestDieApiAsync("-|95|7|10-70|30-100|monat|2027-03-31|perzentil,gelb,rot");
        Assert.That(steuerung.Koerper.Last(), Is.EqualTo("""{"gelb":null}"""), "eine Zone geht als Einheit zurück, Rot bleibt");
        await mi.SiehtDenFeverstandAsync("-|95|7|10-70|30-100|monat|31.03.2027");
        await mi.SiehtDieFeverVorgabeAsync("puffer", "Vorgabe aktiv: kein Puffer");
        await mi.SiehtDieFeverVorgabeAsync("gelb", "Vorgabe aktiv: 10 → 70 %");
        await mi.FeverZuruecksetzenIstGesperrtAsync("puffer", true);

        await mi.GibtFeverEinAsync("zieltermin", "");
        await mi.SpeichertFeverAsync();
        await welt.DannLiestDieApiAsync("-|95|7|10-70|30-100|monat|-|perzentil,gelb,rot");
        Assert.That(steuerung.Koerper.Last(), Is.EqualTo("""{"zieltermin":null}"""), "ein leeres Feld speichert wie Zurücksetzen");
    }

    [Test]
    public async Task Wenn_die_Eingabe_nicht_stimmt_dann_steht_die_Meldung_am_Feld_der_erste_Fehler_hat_den_Fokus_und_nichts_wird_gesendet()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        var steuerung = await mi.BeobachtetDieFeverAenderungenAsync();
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenFeverstandAsync(Vorgabestand);

        foreach (var puffer in new[] { "0", "3651", "1,5", "1.5", "abc", "-1", "٣" })
        {
            await mi.GibtFeverEinAsync("puffer", puffer);
            await mi.SpeichertFeverAsync();
            await mi.SiehtDenFeverfehlerAsync("puffer", "Gib eine ganze Zahl von 1 bis 3650 ein oder lass das Feld leer.", "puffer");
        }

        await mi.GibtFeverEinAsync("puffer", "");
        foreach (var (von, bis) in new[] { ("-1", "10"), ("1001", "10"), ("2,5", "10"), ("10", ""), ("", "") })
        {
            await mi.GibtFeverEinAsync("gelb-von", von);
            await mi.GibtFeverEinAsync("gelb-bis", bis);
            await mi.SpeichertFeverAsync();
            await mi.SiehtDenFeverfehlerAsync("zonen", "Gib für beide Grenzen ganze Zahlen von 0 bis 1000 ein.", "gelb-von");
        }

        await mi.GibtFeverEinAsync("gelb-von", "10");
        await mi.GibtFeverEinAsync("gelb-bis", "70");
        await mi.GibtFeverEinAsync("rot-von", "9");
        await mi.SpeichertFeverAsync();
        await mi.SiehtDenFeverfehlerAsync("zonen", "Gelb darf weder bei „von“ noch bei „bis“ über Rot liegen.", "gelb-von");
        await mi.GibtFeverEinAsync("rot-von", "30");
        await mi.GibtFeverEinAsync("rot-bis", "69");
        await mi.SpeichertFeverAsync();
        await mi.SiehtDenFeverfehlerAsync("zonen", "Gelb darf weder bei „von“ noch bei „bis“ über Rot liegen.", "gelb-von");
        await mi.GibtFeverEinAsync("rot-von", "30");
        await mi.GibtFeverEinAsync("rot-bis", "100");

        foreach (var (termin, text) in new[] { ("31.12.1999", "Gib ein Datum vom 01.01.2000 bis zum 31.12.2100 ein."), ("01.01.2101", "Gib ein Datum vom 01.01.2000 bis zum 31.12.2100 ein."),
            ("30.02.2026", "Gib ein gültiges Datum im Format TT.MM.JJJJ ein."), ("2026-12-31", "Gib ein gültiges Datum im Format TT.MM.JJJJ ein."), ("morgen", "Gib ein gültiges Datum im Format TT.MM.JJJJ ein.") })
        {
            await mi.GibtFeverEinAsync("zieltermin", termin);
            await mi.SpeichertFeverAsync();
            await mi.SiehtDenFeverfehlerAsync("zieltermin", text, "zieltermin");
        }

        Assert.That(steuerung.Koerper, Is.Empty, "die Seite sendet keine Eingabe, die offensichtlich falsch ist");
        await welt.DannLiestDieApiAsync("-|95|5|10-70|30-100|tag|-|perzentil,wochentage,gelb,rot,aufloesung");

        foreach (var grenze in new[] { "1", "3650" })
        {
            await mi.GibtFeverEinAsync("zieltermin", "");
            await mi.GibtFeverEinAsync("puffer", grenze);
            await mi.SpeichertFeverAsync();
            await mi.SiehtDenFeverstandAsync($"{grenze}|95|5|10-70|30-100|tag|-");
        }

        await mi.GibtFeverEinAsync("gelb-von", "30");
        await mi.GibtFeverEinAsync("gelb-bis", "100");
        await mi.SpeichertFeverAsync();
        await mi.SiehtDenFeverstandAsync("3650|95|5|30-100|30-100|tag|-");
    }

    [Test]
    public async Task Wenn_die_Seite_die_Vorgaben_zeigt_dann_gleichen_sie_den_Werten_des_Servers_ohne_Zeile()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenFeverstandAsync(Vorgabestand);

        var server = JsonDocument.Parse((await welt.Api.LiesAsync("entwicklung", welt.Mi)).Inhalt).RootElement;
        await mi.SiehtDieFeverVorgabeAsync("perzentil", $"Vorgabe aktiv: {server.GetProperty("perzentil").GetInt32()}");
        await mi.SiehtDieFeverVorgabeAsync("wochentage", $"Vorgabe aktiv: {server.GetProperty("wochentage").GetInt32()} Arbeitstage");
        await mi.SiehtDieFeverVorgabeAsync("gelb", $"Vorgabe aktiv: {server.GetProperty("gelb").GetProperty("von").GetInt32()} → {server.GetProperty("gelb").GetProperty("bis").GetInt32()} %");
        await mi.SiehtDieFeverVorgabeAsync("rot", $"Vorgabe aktiv: {server.GetProperty("rot").GetProperty("von").GetInt32()} → {server.GetProperty("rot").GetProperty("bis").GetInt32()} %");
        await mi.SiehtDieFeverVorgabeAsync("aufloesung", "Vorgabe aktiv: Tag");
        await mi.SiehtDieFeverAufloesungsoptionenAsync("Tag", "Woche (alle 7 Tage)", "Monat (alle 30 Tage)");
        Assert.That(server.GetProperty("aufloesung").GetString(), Is.EqualTo("tag"));
        await mi.SiehtDieFeverVorgabeAsync("puffer", "Vorgabe aktiv: kein Puffer");
        await mi.SiehtDieFeverVorgabeAsync("zieltermin", "Vorgabe aktiv: nicht gesetzt");
    }

    [Test]
    public async Task Wenn_Tk_oder_Jb_die_Berichte_aufrufen_dann_zeigt_die_Seite_keinen_Fever_Abschnitt_und_der_Superadmin_sieht_ihn()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();
        foreach (var wer in new[] { "tk", "jb" })
        {
            await using var seite = await welt.ImBrowserAufEntwicklungAsync(wer);
            await seite.OeffneBerichtePerAdresseAsync("entwicklung");
            await seite.SiehtKeinRechtBeiDenBerichtenAsync();
            await seite.SiehtKeinenFeverabschnittAsync();
        }

        await using var superadmin = await welt.ImBrowserAufEntwicklungAsync("superadmin");
        await superadmin.OeffneBerichtePerAdresseAsync("entwicklung");
        await superadmin.SiehtDenFeverstandAsync(Vorgabestand);
    }

    [Test]
    public async Task Wenn_ein_anderer_Mensch_einen_Wert_setzt_dann_laedt_die_Seite_nach_meldet_es_danach_und_laesst_den_Entwurf_stehen()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenFeverstandAsync(Vorgabestand);
        await welt.WarteAufOffeneStroemeAsync(1);

        await mi.GibtFeverEinAsync("puffer", "12");
        await welt.AndereSitzungSetztAsync("""{"perzentil":70}""");

        await mi.SiehtDenFeverstandAsync("12|70|5|10-70|30-100|tag|-");
        await mi.SiehtDieAktualisierungsmeldungAsync();
        await mi.SiehtDieFeverVorgabeAsync("perzentil", "Vorgabe: 95");
        await mi.FeverSpeichernIstGesperrtAsync(false);

        await welt.AndereSitzungSetztAsync("""{"puffer":20}""");
        await mi.SiehtDenFeverstandAsync("12|70|5|10-70|30-100|tag|-");
        await welt.DannLiestDieApiAsync("20|70|5|10-70|30-100|tag|-|wochentage,gelb,rot,aufloesung");
    }

    [Test]
    public async Task Wenn_Rechnen_ab_bekannt_ist_und_der_Zieltermin_davor_liegt_dann_steht_ein_Hinweis_und_Speichern_bleibt_moeglich_ein_vergangener_Tag_allein_gibt_keinen()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenFeverstandAsync(Vorgabestand);

        await mi.GibtFeverEinAsync("zieltermin", "01.01.2001");
        await mi.SiehtDenFeverhinweisAsync("");
        await welt.WarteAufOffeneStroemeAsync(1);

        await welt.AndereSitzungSetztRechnenAbAsync("2026-11-01");
        await mi.SiehtDenFeverhinweisAsync("Der Zieltermin liegt vor dem Beginn der Berichte am 01.11.2026.");
        await mi.GibtFeverEinAsync("zieltermin", "01.11.2026");
        await mi.SiehtDenFeverhinweisAsync("");
        await mi.GibtFeverEinAsync("zieltermin", "31.10.2026");
        await mi.SiehtDenFeverhinweisAsync("Der Zieltermin liegt vor dem Beginn der Berichte am 01.11.2026.");
        await mi.SpeichertFeverAsync();
        await welt.DannLiestDieApiAsync("-|95|5|10-70|30-100|tag|2026-10-31|perzentil,wochentage,gelb,rot,aufloesung");
        await mi.SiehtDenFeverhinweisAsync("Der Zieltermin liegt vor dem Beginn der Berichte am 01.11.2026.");
    }

    [Test]
    public async Task Wenn_die_Antwort_aussteht_dann_bleibt_die_Anzeige_und_ein_zweites_Speichern_sendet_nichts()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        var steuerung = await mi.BeobachtetDieFeverAenderungenAsync();
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenFeverstandAsync(Vorgabestand);

        steuerung.Anhalten = true;
        await mi.GibtFeverEinAsync("puffer", "7");
        await mi.SpeichertFeverAsync();
        await mi.DieFeverSeiteSendetNochNichtsMehrAlsEinmalAsync(steuerung);
        await welt.DannLiestDieApiAsync(Vorgabestand + "|perzentil,wochentage,gelb,rot,aufloesung");
        steuerung.Gib();

        await welt.DannLiestDieApiAsync("7|95|5|10-70|30-100|tag|-|perzentil,wochentage,gelb,rot,aufloesung");
        await mi.SiehtDenFeverstandAsync("7|95|5|10-70|30-100|tag|-");
        await mi.FeverSpeichernIstGesperrtAsync(true);
    }

    // Solange der Server nichts bestätigt hat, bleiben Eingabe und Warnung stehen; kein erneutes Senden vor dem Nachlesen.
    [Test]
    public async Task Wenn_die_Antwort_verloren_geht_und_das_Nachladen_scheitert_dann_bleiben_Eingabe_und_Warnung_und_ein_erneutes_Senden_gibt_es_erst_nach_dem_Nachlesen()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        var steuerung = await mi.BeobachtetDieFeverAenderungenAsync();
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenFeverstandAsync(Vorgabestand);

        steuerung.AntwortVerloren = true;
        steuerung.LesenFaelltAus = true;
        await mi.GibtFeverEinAsync("puffer", "9");
        await mi.SpeichertFeverAsync();
        await mi.SiehtDieFeverWarnungKeineBestaetigungAsync(true);
        await welt.DannLiestDieApiAsync("9|95|5|10-70|30-100|tag|-|perzentil,wochentage,gelb,rot,aufloesung");
        await mi.SiehtDenFeverstandAsync("9|95|5|10-70|30-100|tag|-");

        await mi.SpeichertFeverAsync();
        await mi.GibtFeverEinAsync("perzentil", "70");
        await mi.SpeichertFeverAsync();
        Assert.That(steuerung.Koerper, Has.Count.EqualTo(1), "vor dem Nachlesen sendet die Seite nicht erneut");

        await mi.LaedtDenNeuenStandNachFeverAsync(steuerung);
        await mi.SiehtDieFeverWarnungKeineBestaetigungAsync(true);
        steuerung.LesenFaelltAus = false;
        steuerung.AntwortVerloren = false;
        await mi.LaedtDenNeuenStandNachFeverAsync(steuerung);
        await mi.SiehtDieFeverWarnungKeineBestaetigungAsync(false);
        await mi.SiehtDenFeverstandAsync("9|95|5|10-70|30-100|tag|-");
    }

    // Befund B1 (Code-Review #81): die Warnung „Keine Bestätigung“ und die Sperre gehören zusammen; kein Speichern auf der Seite hebt die Warnung auf, solange der Fever-Abschnitt gesperrt ist.
    [TestCase("datum-speichern")]
    [TestCase("datum-zuruecksetzen")]
    [TestCase("spalte-speichern")]
    [TestCase("spalte-zuruecksetzen")]
    public async Task Wenn_nach_einer_verlorenen_Fever_Antwort_Rechnen_ab_oder_Erledigt_heisst_gespeichert_wird_dann_bleiben_Warnung_und_Nachladeknopf_bis_zur_Klaerung_und_danach_laesst_sich_Fever_speichern(string aktion)
    {
        const string Folgen = "Abschlussspalte folgen (derzeit: Erledigt)";
        await using var welt = await Fever.GegebenEntwicklungAsync();
        if (aktion == "datum-zuruecksetzen")
        {
            await welt.AndereSitzungSetztRechnenAbAsync("2026-10-01");
        }

        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        var steuerung = await mi.BeobachtetDieFeverAenderungenAsync();
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenFeverstandAsync(Vorgabestand);
        if (aktion == "spalte-zuruecksetzen")
        {
            await mi.WaehltDieErledigtspalteAsync("In Arbeit");
            await mi.SpeichertDieErledigtspalteAsync();
            await mi.SiehtDenBerichtsstandAsync("", "In Arbeit");
        }

        steuerung.AntwortVerloren = true;
        await mi.GibtFeverEinAsync("puffer", "9");
        await mi.SpeichertFeverAsync();
        await mi.SiehtDieFeverWarnungKeineBestaetigungAsync(true);
        await welt.DannLiestDieApiAsync("9|95|5|10-70|30-100|tag|-|perzentil,wochentage,gelb,rot,aufloesung");
        steuerung.AntwortVerloren = false;

        switch (aktion)
        {
            case "datum-speichern":
                await mi.GibtDasBerichtsdatumEinAsync("01.11.2026");
                await mi.SpeichertDasBerichtsdatumAsync();
                await mi.SiehtDenBerichtsstandAsync("01.11.2026", Folgen);
                break;
            case "datum-zuruecksetzen":
                await mi.SiehtDenBerichtsstandAsync("01.10.2026", Folgen);
                await mi.SetztDasBerichtsdatumZurueckAsync();
                await mi.SiehtDenBerichtsstandAsync("", Folgen);
                break;
            case "spalte-speichern":
                await mi.WaehltDieErledigtspalteAsync("In Arbeit");
                await mi.SpeichertDieErledigtspalteAsync();
                await mi.SiehtDenBerichtsstandAsync("", "In Arbeit");
                break;
            default:
                await mi.SetztDieErledigtspalteZurueckAsync();
                await mi.SiehtDenBerichtsstandAsync("", Folgen);
                break;
        }

        await mi.SiehtDieFeverWarnungKeineBestaetigungAsync(true);
        await mi.GibtFeverEinAsync("puffer", "10");
        await mi.SpeichertFeverAsync();
        await Task.Delay(300);
        Assert.That(steuerung.Koerper, Has.Count.EqualTo(1), "vor der Klärung sendet der Fever-Abschnitt nichts");
        await mi.SiehtDieFeverWarnungKeineBestaetigungAsync(true);

        steuerung.LesenFaelltAus = true;
        await mi.LaedtDenNeuenStandNachFeverAsync(steuerung);
        await mi.SiehtDieFeverWarnungKeineBestaetigungAsync(true);

        steuerung.LesenFaelltAus = false;
        await mi.LaedtDenNeuenStandNachFeverAsync(steuerung);
        await mi.SiehtDieFeverWarnungKeineBestaetigungAsync(false);
        await mi.SiehtDenFeverstandAsync("9|95|5|10-70|30-100|tag|-");
        await mi.GibtFeverEinAsync("puffer", "10");
        await mi.SpeichertFeverAsync();
        await welt.DannLiestDieApiAsync("10|95|5|10-70|30-100|tag|-|perzentil,wochentage,gelb,rot,aufloesung");
        await mi.SiehtDenFeverstandAsync("10|95|5|10-70|30-100|tag|-");
    }

    // Härtung aus dem Code-Review #81: ein Weckruf während der ersten Lesung löst eine Nachlesung aus; „aktualisiert“ gilt erst, wenn der angezeigte Stand der gelesene ist.
    [Test]
    public async Task Wenn_der_Weckruf_waehrend_der_ersten_Lesung_eintrifft_dann_liest_die_Seite_nach_und_meldet_die_Aktualisierung_erst_mit_dem_gelesenen_Stand()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        var steuerung = await mi.BeobachtetDieFeverAenderungenAsync();
        steuerung.ErstesLesenAnhalten = true;
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await welt.WarteAufOffeneStroemeAsync(1);
        await mi.WartetBisDasErsteFeverLesenUnterwegsIstAsync(steuerung);

        await welt.AndereSitzungSetztAsync("""{"puffer":12}""");
        var nachgelesen = await mi.SiehtEinZweitesFeverLesenAsync(steuerung);
        steuerung.GibDasErsteLesenFrei();

        await mi.SiehtDenFeverstandAsync("12|95|5|10-70|30-100|tag|-");
        await mi.SiehtDieAktualisierungsmeldungAsync();
        Assert.That(nachgelesen, Is.True, "der Weckruf löste ein zweites Lesen aus");
    }

    // Härtung aus dem Code-Review #81: scheitert das Lesen nach einem Weckruf, steht nicht mehr „aktualisiert“, sondern, dass die Anzeige nicht aktuell sein kann; das nächste gelungene Lesen meldet wieder „aktualisiert“.
    [TestCase("fever")]
    [TestCase("berichtsbasis")]
    public async Task Wenn_das_Lesen_nach_einem_Weckruf_scheitert_dann_steht_die_Anzeige_als_nicht_aktuell_und_nicht_als_aktualisiert(string lesen)
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        var fever = await mi.BeobachtetDieFeverAenderungenAsync();
        var netz = await mi.LegtDasNetzNachBedarfLahmAsync();
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenFeverstandAsync(Vorgabestand);
        await welt.WarteAufOffeneStroemeAsync(1);

        await welt.AndereSitzungSetztAsync("""{"puffer":12}""");
        await mi.SiehtDenFeverstandAsync("12|95|5|10-70|30-100|tag|-");
        await mi.SiehtDieAktualisierungsmeldungAsync();

        fever.LesenFaelltAus = lesen == "fever";
        netz.LesenFaelltAus = lesen == "berichtsbasis";
        await welt.AndereSitzungSetztAsync("""{"puffer":20}""");
        await mi.SiehtDenBerichtshinweisAsync("Die Einstellungen konnten nicht neu geladen werden. Die Anzeige ist möglicherweise nicht aktuell.");
        if (lesen == "fever")
        {
            await mi.SiehtDenFeverstandAsync("12|95|5|10-70|30-100|tag|-");
        }

        fever.LesenFaelltAus = false;
        netz.LesenFaelltAus = false;
        await welt.AndereSitzungSetztAsync("""{"puffer":21}""");
        await mi.SiehtDenFeverstandAsync("21|95|5|10-70|30-100|tag|-");
        await mi.SiehtDieAktualisierungsmeldungAsync();
    }

    // R00131 Tastatur und Kontrast: Tab folgt der Feldfolge mit sichtbarem Fokus, Eingabe speichert; jeder Text hält 4,5:1 bei 360 px in hell und beiden dunklen Themen.
    [Test]
    public async Task Wenn_Mi_den_Fever_Abschnitt_nur_mit_der_Tastatur_bedient_dann_fuehrt_Tab_durch_alle_Elemente_mit_sichtbarem_Fokus_und_Eingabe_speichert()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", breite: 360);
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenFeverstandAsync(Vorgabestand);

        await mi.DerFeverabschnittHatKeinWaagrechtesScrollenAsync();
        await mi.DieTastaturFuehrtDurchDenFeverabschnittMitSichtbaremFokusAsync();
        await mi.GibtFeverEinAsync("puffer", "5");
        await mi.SpeichertFeverPerEingabetasteAsync();
        await welt.DannLiestDieApiAsync("5|95|5|10-70|30-100|tag|-|perzentil,wochentage,gelb,rot,aufloesung");
    }

    [Test]
    public async Task Wenn_Mi_den_Fever_Abschnitt_bei_360_Pixel_ansieht_dann_haelt_jeder_Text_samt_Fehler_und_Hinweis_4_5_zu_1_in_hell_und_beiden_dunkeln()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();
        await welt.AndereSitzungSetztRechnenAbAsync("2026-11-01");
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", breite: 360);
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenFeverstandAsync(Vorgabestand);
        await mi.GibtFeverEinAsync("zieltermin", "31.10.2026");
        await mi.GibtFeverEinAsync("puffer", "0");
        await mi.SpeichertFeverAsync();
        await mi.SiehtDenFeverfehlerAsync("puffer", "Gib eine ganze Zahl von 1 bis 3650 ein oder lass das Feld leer.", "puffer");
        await mi.SiehtDenFeverhinweisAsync("Der Zieltermin liegt vor dem Beginn der Berichte am 01.11.2026.");

        await mi.JederTextDesFeverabschnittsHaelt45ZuEinInAllenThemenBei360PixelAsync();
    }
}
