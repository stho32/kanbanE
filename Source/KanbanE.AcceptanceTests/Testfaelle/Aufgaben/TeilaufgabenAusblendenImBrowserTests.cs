using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class TeilaufgabenAusblendenImBrowserTests
{
    [Test]
    public async Task K1_Wenn_mi_ausblendet_dann_bleiben_Zaehler_und_Lage_je_Aufgabe_ohne_Serveranfrage_erhalten()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "A");
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B", erledigt: true);
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "C", erledigt: true);
        await LegeTeilaufgabeAnAsync(fall, fall.Login, "G", erledigt: true);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.ZeigtAusgeblendetAsync(0);

        await liste.SchalteAusblendenAsync();
        await liste.AusblendenIstAsync(true);
        await liste.AusblendschalterHatFokusAsync();
        await liste.ZeigtZeilenAsync("A");
        await liste.ZaehlerZeigtAsync("2/3");
        await liste.ZeigtAusgeblendetAsync(2);
        await liste.ZeigtAnsageAsync("");

        await seite.NeuLadenAsync();
        await liste.ZeigtZeilenAsync("A");
        Assert.That(await liste.GespeicherteAusblendlageAsync(), Is.EqualTo(new[] { fall.Rechnung }));
        await seite.Aufgabenfenster.KlickeSchliessenAsync();
        await seite.Aufgabenfenster.IstZuAsync();
        await seite.MeldeAbAsync();
        Assert.That(await liste.GespeicherteAusblendlageAsync(), Is.Null, "Sitzungsende verwirft die Lage (PO #301)");
        await fall.MeldeSuperadminImSelbenBrowserAnAsync(seite);
        await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Rechnung}");
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.AusblendenIstAsync(false);
        await liste.SchalteAusblendenAsync();
        await liste.ZeigtZeilenAsync("A");
        await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Login}");
        await liste.ZeigtZeilenAsync("G");
        await liste.AusblendenIstAsync(false);
        await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Rechnung}");
        await liste.ZeigtAusgeblendetAsync(2);
        await liste.BlendeEinAsync();
        await liste.AusblendschalterHatFokusAsync();
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.ZeigtAusgeblendetAsync(0);
        Assert.That(await liste.GespeicherteAusblendlageAsync(), Is.Empty);
    }

    [Test]
    public async Task K1_Wenn_mi_den_Schalter_umlegt_dann_loest_er_in_stabiler_Ansicht_auch_nach_allen_Zeitgebern_keine_Anfrage_aus()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "A");
        var b = await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B", erledigt: true);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.InstalliereMessungAsync();
        await seite.NeuLadenAsync();
        await liste.ZeigtZeilenAsync("A", "B");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();

        // Positivkontrolle Haken: genau ein PATCH und genau eine Strommeldung.
        await liste.DrueckeLeertasteAmKaestchenAsync("A");
        await liste.WarteBisDieFremdeAenderungGelesenIstAsync(strommeldungen: 1);
        var nachHaken = await liste.MessungAsync();
        Assert.That(nachHaken.Schreibanfragen, Has.Count.EqualTo(1).And.All.StartsWith("PATCH "));
        Assert.That(nachHaken.Strommeldungen, Is.EqualTo(1));

        // Positivkontrolle fremde Änderung: ihre Strommeldung löst eine Lesung aus, und die Messung sieht sie.
        var lesenVorher = nachHaken.Lesen;
        await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, b, """{"erledigt":false}""");
        await liste.WarteBisDieFremdeAenderungGelesenIstAsync(strommeldungen: 2);
        var nachFremdem = await liste.MessungAsync();
        Assert.That(nachFremdem.Lesen, Is.GreaterThan(lesenVorher), "Die Lesung der fremden Änderung ist als solche sichtbar.");
        Assert.That(nachFremdem.Aufrufe, Has.Some.StartsWith("GET /api/aufgaben/"));

        // Stabile Ansicht, virtuelle Uhr angehalten: ab hier zählt jede Anfrage des Browsers, die der Schalter verursacht, auch die verspätete.
        await liste.InstalliereUhrAsync();
        await liste.HalteDieUhrAnAsync();
        var vorher = await liste.MessungAsync();
        await liste.SchalteAusblendenAsync();
        await liste.ZeigtZeilenAsync("B");
        await liste.BlendeEinAsync();
        await liste.ZeigtZeilenAsync("A", "B");
        await liste.SchalteAusblendenPerLeertasteAsync();
        await liste.ZeigtZeilenAsync("B");
        await liste.LasseDieUhrLaufenAsync(10_000);
        await liste.LasseDieUhrLaufenAsync(1);
        await Task.Delay(300); // nur für die Ereignisse des Browser-Transports; die Aufrufe der Seite sind schon gezählt

        var nachher = await liste.MessungAsync();
        Assert.That(nachher.Anfragen.Skip(vorher.Anfragen.Count), Is.Empty, "Der Schalter löst keine Anfrage des Browsers aus, auch keine verspätete.");
        Assert.That(nachher.Aufrufe.Skip(vorher.Aufrufe.Count), Is.Empty, "Die Seite ruft nach dem Schalter weder fetch noch XHR noch sendBeacon.");
        Assert.That(nachher.Strommeldungen, Is.EqualTo(vorher.Strommeldungen), "Der Schalter löst keine Strommeldung aus.");
    }

    [Test]
    public async Task K1_Wenn_jb_nur_liest_dann_kann_er_auch_mit_Leertaste_alle_Zeilen_ausblenden()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B", erledigt: true);
        await using var seite = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("B");

        await liste.SchalteAusblendenPerLeertasteAsync();
        await liste.AusblendenIstAsync(true);
        await liste.AusblendschalterHatFokusAsync();
        await liste.ZeigtZeilenAsync();
        await liste.ZaehlerZeigtAsync("1/1");
        await liste.ZeigtAusgeblendetAsync(1);
        await liste.HatKeineEingabeAsync();
    }

    [Test]
    public async Task K1_Wenn_mi_den_Schalter_antippt_dann_wechselt_die_Anzeige_in_beide_Richtungen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B", erledigt: true);
        await using var seite = await fall.GegebenMiPerTouchImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung));
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("B");

        await liste.TippeAusblendschalterAsync();
        await liste.ZeigtAusgeblendetAsync(1);
        await liste.AusblendschalterHatFokusAsync();
        await liste.TippeAusblendschalterAsync();
        await liste.ZeigtZeilenAsync("B");
        await liste.ZeigtAusgeblendetAsync(0);
    }

    [Test]
    public async Task K2_Wenn_die_Lage_unbrauchbar_ist_dann_bleibt_alles_sichtbar_und_bei_Speicherfehler_wirkt_der_Schalter_lokal()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B", erledigt: true);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;

        foreach (var roh in new[] { new string('x', 1024 * 1024), "kein json", "{}", "[1,null]", $"[\"{fall.Rechnung}\",\"abc\"]" })
        {
            await liste.SetzeAusblendlageRohAsync(roh);
            await seite.NeuLadenAsync();
            await liste.ZeigtZeilenAsync("B");
            await liste.AusblendenIstAsync(false);
            await liste.SchalteAusblendenAsync();
            await liste.ZeigtAusgeblendetAsync(1);
        }

        var bisher = Enumerable.Range(0, 200).Select(_ => Guid.NewGuid()).ToArray();
        await liste.SetzeAusblendlageRohAsync(JsonSerializer.Serialize(bisher));
        await seite.NeuLadenAsync();
        await liste.ZeigtZeilenAsync("B");
        await liste.SchalteAusblendenAsync();
        Assert.That(await liste.GespeicherteAusblendlageAsync(), Is.EqualTo(bisher.Skip(1).Append(fall.Rechnung)));
        await liste.VerweigereAusblendspeicherAsync();
        await liste.BlendeEinAsync();
        await liste.ZeigtZeilenAsync("B");
        await liste.SchalteAusblendenAsync();
        await liste.ZeigtAusgeblendetAsync(1);
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task K2_Wenn_die_gespeicherte_Lage_als_gueltiges_JSON_zu_lang_ist_dann_bleibt_sie_ungelesen_und_nichts_ausgeblendet()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B", erledigt: true);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;

        // Gültig (eine Kennung, die aktuelle Aufgabe) und nur durch Leerraum über der Längengrenze: Ohne Längenwächter würde sie gelesen und B verschwände.
        var ueberlang = $"[{new string(' ', 8000)}\"{fall.Rechnung}\"]";
        Assert.That(JsonSerializer.Deserialize<Guid[]>(ueberlang), Is.EqualTo(new[] { fall.Rechnung }), "Der Rohwert ist ein gültiges JSON.");
        await liste.SetzeAusblendlageRohAsync(ueberlang);
        await seite.NeuLadenAsync();

        await liste.ZeigtZeilenAsync("B");
        await liste.AusblendenIstAsync(false);
        await liste.ZeigtAusgeblendetAsync(0);
    }

    [Test]
    public async Task K3_Wenn_mi_abhakt_dann_verschwindet_die_Zeile_sofort_mit_Fokus_auf_Nachfolger_Vorgaenger_oder_Schalter()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        foreach (var text in new[] { "A", "B", "C" })
        {
            await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, text);
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.SchalteAusblendenAsync();
        await liste.ZeigtAusgeblendetAsync(0);
        using var antwortFreigeben = new SemaphoreSlim(0);
        await liste.BeobachteAsync(0, async (_, _, _) =>
        {
            await antwortFreigeben.WaitAsync(TimeSpan.FromSeconds(15));
            return null;
        });

        await liste.DrueckeLeertasteAmKaestchenAsync("B");
        await liste.ZeigtZeilenAsync("A", "C");
        await liste.KaestchenIstFokussiertAsync("C");
        await liste.ZeigtAnsageAsync("B erledigt, ausgeblendet");
        await liste.ZaehlerZeigtAsync("1/3");
        await liste.ZeigtAusgeblendetAsync(1);
        Assert.That(liste.Abgeschlossen, Is.Zero, "Die Anzeige wartet nicht auf den Server.");
        await liste.DrueckeLeertasteAmKaestchenAsync("C");
        await liste.KaestchenIstFokussiertAsync("A");
        await liste.DrueckeLeertasteAmKaestchenAsync("A");
        await liste.AusblendschalterHatFokusAsync();
        await liste.ZeigtAusgeblendetAsync(3);
        await liste.ZeigtZeilenAsync();
        await liste.KlickeInsFeldAsync();
        antwortFreigeben.Release(3);
        await WarteAufSchreibungenAsync(liste, 3);
        Assert.That(liste.SchreibendeAnfragen(), Has.Count.EqualTo(3).And.All.StartsWith("PATCH"));
        await liste.BlendeEinAsync();
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.DrueckeLeertasteAmKaestchenAsync("B");
        antwortFreigeben.Release();
        await WarteAufSchreibungenAsync(liste, 4);
        await liste.ZaehlerZeigtAsync("2/3");
    }

    [Test]
    public async Task K3_Wenn_der_Haken_abgewiesen_wird_dann_erscheint_die_offene_Zeile_mit_Meldung_wieder()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.SchalteAusblendenAsync();
        await liste.BeobachteAsync(0, (_, _, _) => Task.FromResult<Teilaufgabenausgang?>(Teilaufgabenausgang.RechtFehlt));

        await liste.DrueckeLeertasteAmKaestchenAsync("B");
        await liste.ZeigtMeldungAsync("Du darfst Teilaufgaben dieser Aufgabe nicht mehr ändern.");
        await liste.ZeigtZeilenAsync("B");
        await liste.ZaehlerZeigtAsync("0/1");
        await liste.ZeigtAusgeblendetAsync(0);
    }

    [Test]
    public async Task Wenn_nur_abgewiesene_und_erledigte_Zeilen_da_sind_dann_bleibt_die_abgewiesene_sichtbar()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B", erledigt: true);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.SchalteAusblendenAsync();
        await liste.BeobachteAsync(0, (_, _, _) => Task.FromResult<Teilaufgabenausgang?>(Teilaufgabenausgang.ZuViele));

        await liste.LegeAnAsync("Abgewiesener Entwurf");

        await liste.ZeigtMeldungAsync("Höchstens 100 Teilaufgaben. Die Liste ist voll.");
        await liste.ZeigtZeilenAsync("Abgewiesener Entwurf");
        await liste.ZaehlerZeigtAsync("1/1");
        await liste.ZeigtAusgeblendetAsync(1);
    }

    [TestCase(true, "Tastatur")]
    [TestCase(false, "Tastatur")]
    [TestCase(false, "Menü")]
    [TestCase(true, "Ziehen")]
    public async Task K3_Wenn_mi_ueber_verdeckte_Zeilen_ordnet_dann_zaehlt_der_sichtbare_Nachbar(bool nachOben, string weg)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "A");
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "X", erledigt: true);
        var b = await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.SchalteAusblendenAsync();
        await liste.ZeigtZeilenAsync("A", "B");
        await liste.BeobachteAsync(0);
        var (zeile, nachbar, taste, stelle, erwartet, vorgaenger) = ("A", "B", "Alt+ArrowDown", 2, new[] { "X", "B", "A" }, (string?)b);
        if (nachOben)
        {
            (zeile, nachbar, taste, stelle, erwartet, vorgaenger) = ("B", "A", "Alt+ArrowUp", 1, ["B", "A", "X"], null);
        }

        switch (weg)
        {
            case "Tastatur":
                await liste.FokussiereGriffAsync(zeile);
                await liste.DrueckeAsync(taste);
                await liste.DrueckeAsync(taste);
                break;
            case "Menü":
                await liste.VerschiebeMitMenueAsync(zeile, nachOben);
                break;
            case "Ziehen":
                await liste.ZieheAsync(zeile, nachbar, davor: nachOben);
                break;
            default:
                Assert.Fail($"Unbekannter Bedienweg: {weg}");
                break;
        }
        await liste.ZeigtZeilenAsync("B", "A");
        await liste.ZeigtAnsageAsync($"{zeile} an Stelle {stelle} von 2");
        await liste.BlendeEinAsync();
        await liste.ZeigtZeilenAsync(erwartet);
        await WarteAufSchreibungenAsync(liste, 1);
        Assert.That(liste.Koerper().Single().GetProperty("nach").GetString(), Is.EqualTo(vorgaenger));
    }

    [Test]
    public async Task K3_Wenn_mi_vor_einen_sichtbaren_Nachbarn_ordnet_dann_kann_dessen_Vorgaenger_ausgeblendet_sein()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "A");
        var x = await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "X", erledigt: true);
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B");
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.SchalteAusblendenAsync();
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(0);

        await liste.FokussiereGriffAsync("C");
        await liste.DrueckeAsync("Alt+ArrowUp");
        await liste.ZeigtZeilenAsync("A", "C", "B");
        await liste.ZeigtAnsageAsync("C an Stelle 2 von 3");
        await WarteAufSchreibungenAsync(liste, 1);
        Assert.That(liste.Koerper().Single().GetProperty("nach").GetString(), Is.EqualTo(x));
        await liste.BlendeEinAsync();
        await liste.ZeigtZeilenAsync("A", "X", "C", "B");
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task K3_Wenn_eine_fremde_Sitzung_einen_ausgeblendeten_Vorgaenger_verschiebt_dann_sendet_der_wartende_Zug_den_aktuellen_Vorgaenger(bool hinterD)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var a = await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "A");
        var x = await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "X", erledigt: true);
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B");
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "Y", erledigt: true);
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "C");
        var d = await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "D");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.SchalteAusblendenAsync();
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        using var antwortFreigeben = new SemaphoreSlim(0);
        await liste.BeobachteAsync(0, async (_, nummer, _) =>
        {
            if (nummer == 1)
            {
                await antwortFreigeben.WaitAsync(TimeSpan.FromSeconds(15));
            }

            return null;
        });

        // Die erste Anlage hält die Sendereihe an; der Zug von C vor B wartet dahinter und trägt im Entwurf X als Vorgänger.
        await liste.LegeAnAsync("E");
        await liste.ZeigtZeilenAsync("A", "B", "C", "D", "E");
        await liste.FokussiereGriffAsync("C");
        await liste.DrueckeAsync("Alt+ArrowUp");
        await liste.ZeigtZeilenAsync("A", "C", "B", "D", "E");

        // Vor dem Senden schiebt eine zweite Sitzung X hinter D (oder ganz nach vorn) und hakt D ab (das macht den fremden Stand sichtbar: D verschwindet).
        var fremderZug = """{"nach":null}""";
        var erwartet = new[] { "X", "A", "C", "B", "Y", "D", "E" };
        if (hinterD)
        {
            fremderZug = $$"""{"nach":"{{d}}"}""";
            erwartet = ["A", "C", "B", "Y", "D", "X", "E"];
        }

        Assert.That((await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, x, fremderZug)).Status, Is.EqualTo(200));
        Assert.That((await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, d, """{"erledigt":true}""")).Status, Is.EqualTo(200));
        await liste.ZeigtZeilenAsync("A", "C", "B", "E");
        antwortFreigeben.Release();
        await WarteAufSchreibungenAsync(liste, 2);

        Assert.That(liste.Koerper().Single(koerper => koerper.TryGetProperty("nach", out _)).GetProperty("nach").GetString(), Is.EqualTo(a),
            "C steht unmittelbar vor B, also hinter A: X ist inzwischen woanders.");
        var texte = (await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Split('~').Select(zeile => zeile.Split('|')[2]).ToArray();
        Assert.That(texte, Is.EqualTo(erwartet));
    }

    [TestCase(Teilaufgabenausgang.Serverfehler)]
    [TestCase(Teilaufgabenausgang.Abbruch)]
    public async Task K3_Wenn_das_Abhaken_nicht_bestaetigt_wird_dann_bleiben_Meldung_und_Erneut_versuchen_trotz_Ausblenden_erreichbar(Teilaufgabenausgang ausgang)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "A");
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.SchalteAusblendenAsync();
        await liste.ZeigtZeilenAsync("A", "B");
        await liste.BeobachteAsync(0, (_, nummer, _) => Task.FromResult<Teilaufgabenausgang?>(nummer == 1 ? ausgang : null));

        await liste.DrueckeLeertasteAmKaestchenAsync("A");

        const string meldung = "Das Speichern konnte nicht bestätigt werden. Die Sendereihe ist angehalten.";
        await liste.ZeigtMeldungAnZeileAsync("A", meldung);
        await liste.ZeigtZeilenAsync("A", "B");
        await liste.ZeigtKnopfAsync("Erneut versuchen");
        await liste.ZeigtAusgeblendetAsync(0);

        await liste.KlickeAsync("Erneut versuchen");
        await liste.ZeigtZeilenAsync("B");
        await liste.ZeigtAusgeblendetAsync(1);
        await Assert.ThatAsync(() => fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain("|A|1|2").And.Contain("|B|0|1").After(10000, 50));
        Assert.That(liste.SchreibendeAnfragen(), Has.Count.EqualTo(2));
    }

    // Ein Mensch hakt mit der Tastatur die kurze Zeile ab, deren Kästchen am Rand des Fensters liegt (unten bei Tab vorwärts, oben bei Tab rückwärts). Das Ziel des Fokus muss danach
    // sichtbar unter der haftenden Reiterleiste liegen und darf nicht verdeckt sein: vor der Serverantwort und danach (WCAG 2.4.7, 2.4.11).
    [TestCase(360, true, false)]
    [TestCase(360, false, true)]
    [TestCase(320, true, true)]
    [TestCase(320, false, false)]
    public async Task K3_Wenn_mi_neben_einer_langen_Zeile_abhakt_dann_ist_das_Fokusziel_sichtbar_und_unverdeckt(int breite, bool langeZeileDavor, bool dunkel)
    {
        var lang = new string('W', 480);
        var texte = new[] { "kurz", lang };
        if (langeZeileDavor)
        {
            texte = [lang, "kurz"];
        }

        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        foreach (var text in texte)
        {
            await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, text);
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board",
            new Darstellung(IstTouch: true, IstDunkel: dunkel));
        var liste = seite.Teilaufgaben;
        await seite.Aufgabenfenster.SetzeBreiteAsync(breite, 640);
        await liste.SchalteAusblendenAsync();
        await liste.ZeigtAnzahlAsync(2);
        using var antwortFreigeben = new SemaphoreSlim(0);
        await liste.BeobachteAsync(0, async (_, _, _) =>
        {
            await antwortFreigeben.WaitAsync(TimeSpan.FromSeconds(15));
            return null;
        });

        await liste.RueckeKaestchenAnDenRandAsync("kurz", anDenOberenRand: langeZeileDavor);
        await liste.FokussiereKaestchenOhneScrollenAsync("kurz");
        await liste.DrueckeAsync("Space");

        await liste.ZeigtZeilenAsync(lang);
        await liste.KaestchenIstFokussiertAsync(lang);
        await liste.FokusZielIstSichtbarAsync("vor der Serverantwort");
        antwortFreigeben.Release();
        await WarteAufSchreibungenAsync(liste, 1);
        await liste.FokusZielIstSichtbarAsync("nach der Serverantwort");
    }

    [Test]
    public async Task K3_Wenn_mi_die_letzte_offene_Zeile_abhakt_dann_ist_der_Schalter_das_sichtbare_Fokusziel()
    {
        var lang = new string('W', 480);
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, lang, erledigt: true);
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "kurz");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board",
            new Darstellung(IstTouch: true, IstDunkel: false));
        var liste = seite.Teilaufgaben;
        await seite.Aufgabenfenster.SetzeBreiteAsync(360, 640);
        await liste.SchalteAusblendenAsync();
        await liste.ZeigtZeilenAsync("kurz");

        await liste.RueckeKaestchenAnDenRandAsync("kurz", anDenOberenRand: false);
        await liste.FokussiereKaestchenOhneScrollenAsync("kurz");
        await liste.DrueckeAsync("Space");

        await liste.ZeigtZeilenAsync();
        await liste.AusblendschalterHatFokusAsync();
        await liste.FokusZielIstSichtbarAsync("Schalter");
    }

    [Test]
    public async Task K3_Wenn_Teilaufgaben_erledigt_sind_dann_nennt_der_Zaehler_sie_im_Barrierefreiheitsbaum_ausgeschrieben()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "A", erledigt: true);
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B", erledigt: true);
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "C");
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "D");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;

        await liste.ZaehlerZeigtAsync("2/4");
        await liste.ZaehlerHatDenZugaenglichenNamenAsync("2 von 4 erledigt");
    }

    [TestCase(null)]
    [TestCase("Escape")]
    [TestCase("Enter")]
    public async Task K3_Wenn_eine_fremde_Sitzung_abhakt_dann_wandert_der_Fokus_erst_wenn_die_Zeile_wirklich_verschwindet(string? entwurfBeenden)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "A");
        var b = await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "B");
        var c = await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "C", erledigt: true);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.SchalteAusblendenAsync();
        await liste.ZeigtZeilenAsync("A", "B");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await liste.FokussiereKaestchenAsync("B");
        if (entwurfBeenden is not null)
        {
            await liste.KlickeStiftAsync("B");
            await liste.SchreibeInsEditorfeldAsync("B bleibt: ä und  ß");
        }

        await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, b, """{"erledigt":true}""");
        await liste.ZaehlerZeigtAsync("2/3");
        if (entwurfBeenden is not null)
        {
            await liste.ZeigtZeilenAsync("A", "B");
            await liste.ZeigtAusgeblendetAsync(1);
            await liste.ZeigtStummenHinweisAsync("Die Teilaufgaben wurden inzwischen geändert. Dein Entwurf bleibt erhalten.");
            await liste.EditorfeldIstFokussiertAsync();
            Assert.That(await liste.EditorwertAsync(), Is.EqualTo("B bleibt: ä und  ß"));
            await liste.DrueckeAsync(entwurfBeenden);
        }

        await liste.ZeigtZeilenAsync("A");
        await liste.KaestchenIstFokussiertAsync("A");
        await liste.ZeigtAnsageAsync("");
        if (entwurfBeenden == "Enter")
        {
            Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain("|B bleibt: ä und  ß|1|3"));
        }

        await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, c, """{"erledigt":false}""");
        await liste.ZeigtZeilenAsync("A", "C");
        await liste.ZeigtAusgeblendetAsync(1);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task K3_Wenn_ein_Zug_schon_gespeichert_ist_dann_bestimmt_der_naechste_sein_nach_aus_dem_bestaetigten_Stand(bool serverHatDenZugSchonGespeichert)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var texte = new[] { "A", "B", "C", "D", "E" };
        var kennungen = new Dictionary<string, string>();
        foreach (var text in texte)
        {
            kennungen[text] = await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, text);
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.InstalliereMessungAsync();
        await seite.NeuLadenAsync();
        await liste.ZeigtZeilenAsync(texte);
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        using var antwortFreigeben = new SemaphoreSlim(0);
        if (serverHatDenZugSchonGespeichert)
        {
            var mi = await fall.MiAsync();
            await liste.BeobachteAsync(0, speichereUndHalte: async (nummer, pfad, koerper) =>
            {
                var teile = pfad.Split('/');
                var antwort = await fall.WennTeilaufgabeGeaendertWirdAsync(mi, Guid.Parse(teile[3]), teile[5], koerper!);
                if (nummer == 1)
                {
                    await antwortFreigeben.WaitAsync(TimeSpan.FromSeconds(20));
                }

                return (antwort.Status, antwort.Inhalt);
            });
        }
        else
        {
            await liste.BeobachteAsync(0, async (_, nummer, _) =>
            {
                if (nummer == 1)
                {
                    await antwortFreigeben.WaitAsync(TimeSpan.FromSeconds(20));
                }

                return null;
            });
        }

        await liste.FokussiereGriffAsync("C");
        await liste.DrueckeAsync("Alt+ArrowUp");
        await liste.ZeigtZeilenAsync("A", "C", "B", "D", "E");
        if (serverHatDenZugSchonGespeichert)
        {
            await Assert.ThatAsync(async () => await ServerReihenfolgeAsync(fall), Is.EqualTo("A,C,B,D,E").After(10000, 50));
        }

        await liste.ZieheAsync("E", "C", davor: true);
        await liste.ZeigtZeilenAsync("A", "E", "C", "B", "D");
        await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, kennungen["B"], $$"""{"nach":"{{kennungen["D"]}}"}""");
        await liste.WarteBisDieFremdeAenderungGelesenIstAsync(strommeldungen: 1);
        antwortFreigeben.Release();
        await WarteAufSchreibungenAsync(liste, 2);

        var nachwerte = liste.Koerper().Select(koerper => koerper.GetProperty("nach").GetString()).ToArray();
        Assert.That(nachwerte, Is.EqualTo(new[] { kennungen["A"], kennungen["A"] }), "C steht hinter A, E vor C (also ebenfalls hinter A): beide aus dem bestätigten Stand.");
        await Assert.ThatAsync(async () => await ServerReihenfolgeAsync(fall), Is.EqualTo("A,E,C,D,B").After(10000, 50));
        await liste.ZeigtZeilenAsync("A", "E", "C", "D", "B");
    }

    [Test]
    public async Task K3_Wenn_die_Schlusslesung_nach_einem_uebernommenen_Fremdstand_ankommt_dann_bleibt_die_Fremdanlage_sichtbar()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        foreach (var text in new[] { "A", "B", "C" })
        {
            await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, text);
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.InstalliereMessungAsync();
        await seite.NeuLadenAsync();
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        using var antwortFreigeben = new SemaphoreSlim(0);
        var mi = await fall.MiAsync();
        await liste.BeobachteAsync(0, speichereUndHalte: async (_, pfad, koerper) =>
        {
            var teile = pfad.Split('/');
            var antwort = await fall.WennTeilaufgabeGeaendertWirdAsync(mi, Guid.Parse(teile[3]), teile[5], koerper!);
            await antwortFreigeben.WaitAsync(TimeSpan.FromSeconds(20));
            return (antwort.Status, antwort.Inhalt);
        });
        var lesungen = await liste.HalteDieLesungenAnAsync(fall.Rechnung);

        // C vor B: die Lesung vor dem Zug wird zugestellt; der Server speichert, die Antwort des Browsers wartet noch.
        await liste.FokussiereGriffAsync("C");
        await liste.DrueckeAsync("Alt+ArrowUp");
        await liste.ZeigtZeilenAsync("A", "C", "B");
        await lesungen.WarteAufAsync(1);
        lesungen.Gib();
        await Assert.ThatAsync(async () => await ServerReihenfolgeAsync(fall), Is.EqualTo("A,C,B").After(10000, 50));

        // Die Lesung zur eigenen Strommeldung wird zugestellt, dann die Schreibantwort: danach wartet die Schlusslesung mit A,C,B.
        await liste.WarteAufMessungAsync(1);
        await lesungen.WarteAufAsync(1);
        lesungen.Gib();
        await liste.LasseDieSeiteLeerlaufenAsync();
        antwortFreigeben.Release();
        await WarteAufSchreibungenAsync(liste, 1);
        await lesungen.WarteAufAsync(1);

        // Eine zweite Sitzung legt D an; deren Lesung (A,C,B,D) wird zugestellt, bevor die ältere Schlusslesung ankommt.
        await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, "D");
        await lesungen.WarteAufAsync(2);
        lesungen.GibDieJuengste();
        await liste.ZeigtZeilenAsync("A", "C", "B", "D");

        // Die alte Antwort kommt an: ein Stand darf sie nicht zurückdrehen. Die Seite liest höchstens nochmals (diese Lesung wartet dann), bevor alles durchläuft.
        lesungen.Gib();
        await lesungen.WartetBisAsync(1, TimeSpan.FromSeconds(3));
        await liste.LasseDieSeiteLeerlaufenAsync();
        lesungen.LasseAbJetztDurch();
        await liste.WarteBisDieFremdeAenderungGelesenIstAsync(strommeldungen: 2);
        await liste.ZeigtZeilenAsync("A", "C", "B", "D");
        await Assert.ThatAsync(async () => await ServerReihenfolgeAsync(fall), Is.EqualTo("A,C,B,D").After(10000, 50));
    }

    [TestCase(1, 10)]
    [TestCase(3, 30)]
    public async Task K3_Wenn_fremde_Titelaenderungen_dauernd_uebernommen_werden_dann_laufen_keine_Schlusslesungen_nach(int schlusslesungen, int titelaenderungen)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var texte = new[] { "A", "B", "C" };
        foreach (var text in texte)
        {
            await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, text);
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.InstalliereMessungAsync();
        await seite.NeuLadenAsync();
        await liste.ZeigtZeilenAsync(texte);
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await liste.BeobachteAsync(0, (methode, _, _) => Task.FromResult<Teilaufgabenausgang?>(methode == "PATCH" ? Teilaufgabenausgang.TeilaufgabeWeg : null));
        var lesungen = await liste.HalteDieLesungenAnAsync(fall.Rechnung);

        // Der Server weist `schlusslesungen` Haken ab; jede Abweisung verlangt eine Lesung am Ende. Diese Lesungen warten mit dem Stand A,B,C.
        foreach (var text in texte.Take(schlusslesungen))
        {
            await liste.DrueckeLeertasteAmKaestchenAsync(text);
        }

        await Assert.ThatAsync(() => Task.FromResult(liste.SchreibendeAnfragen().Count), Is.EqualTo(schlusslesungen).After(10000, 50));
        await lesungen.WarteAufAsync(1);
        await liste.LasseDieSeiteLeerlaufenAsync();
        var vorDerFlut = lesungen.Lesungen;
        var zugestellt = lesungen.Lesungen - lesungen.Wartend;

        // Fremde Titeländerungen derselben Aufgabe: jede wird vom Fenster gelesen und übernommen, bevor die ältere Antwort des Abschnitts ankommt.
        for (var nummer = 1; nummer <= titelaenderungen; nummer++)
        {
            // Jede begonnene Lesung steht an, bevor die nächste Änderung kommt (das Anhalten der Antwort braucht einen Weg durch die Seite).
            Assert.That(await lesungen.WartetBisAsync(lesungen.Lesungen - zugestellt, TimeSpan.FromSeconds(10)), Is.True, "angehaltene Lesungen vor Titeländerung " + nummer);
            var vorher = lesungen.Lesungen;
            var antwort = await fall.WennGeaendertWirdAsync(fall.Superadmin, fall.Rechnung.ToString(), $$"""{"titel":"Fremder Titel {{nummer}}"}""");
            Assert.That(antwort.Status, Is.EqualTo(200), "Titeländerung " + nummer);
            await Assert.ThatAsync(() => Task.FromResult(lesungen.Lesungen), Is.GreaterThan(vorher).After(10000, 50), "Lesung des Fensters zu Titeländerung " + nummer);
            Assert.That(await lesungen.WartetBisAsync(lesungen.Lesungen - zugestellt, TimeSpan.FromSeconds(10)), Is.True, "Lesung des Fensters angehalten, Titeländerung " + nummer);
            lesungen.GibDieJuengste();
            zugestellt++;
            await liste.LasseDieSeiteLeerlaufenAsync();
            if (lesungen.Wartend > 0)
            {
                lesungen.Gib();
                zugestellt++;
                await liste.LasseDieSeiteLeerlaufenAsync();
            }
        }

        await liste.LasseDieSeiteLeerlaufenAsync();
        await Task.Delay(500);
        var zusaetzlich = lesungen.Lesungen - vorDerFlut;
        lesungen.LasseAbJetztDurch();
        Assert.That(zusaetzlich, Is.LessThanOrEqualTo(titelaenderungen + 1),
            "Je Titeländerung liest nur das Fenster einmal; eine Titeländerung betrifft die Teilaufgaben nicht und löst keine fortlaufenden Lesungen des Abschnitts aus"
            + " (höchstens eine vorgemerkte Folgelesung für die angeforderten Lesungen).");
        await liste.ZeigtZeilenAsync(texte);
    }

    [TestCase("pointerup")]
    [TestCase("pointercancel")]
    public async Task K3_Wenn_mi_eine_Ziehgeste_haelt_dann_bleibt_das_Zeigerziel_trotz_bestaetigtem_Fremdzug_bis_zum_Loslassen(string ende)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = new Dictionary<string, string>();
        foreach (var text in new[] { "A", "B", "C", "D", "E" })
        {
            kennungen[text] = await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, text);
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.InstalliereMessungAsync();
        await seite.NeuLadenAsync();
        await liste.ZeigtZeilenAsync("A", "B", "C", "D", "E");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        using var antwortFreigeben = new SemaphoreSlim(0);
        await liste.BeobachteAsync(0, async (_, nummer, _) =>
        {
            if (nummer == 1)
            {
                await antwortFreigeben.WaitAsync(TimeSpan.FromSeconds(20));
            }

            return null;
        });

        // Der Haken von A hält die Sendereihe; C wartet vor B; E wird über C gehalten.
        await liste.DrueckeLeertasteAmKaestchenAsync("A");
        await liste.FokussiereGriffAsync("C");
        await liste.DrueckeAsync("Alt+ArrowUp");
        await liste.ZeigtZeilenAsync("A", "C", "B", "D", "E");
        await liste.HalteGriffUndZieheAsync("E", "C");

        // Eine zweite Sitzung schiebt D hinter A; der bestätigte Stand ist angekommen, die Geste hält noch.
        await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, kennungen["D"], $$"""{"nach":"{{kennungen["A"]}}"}""");
        await liste.WarteBisDieFremdeAenderungGelesenIstAsync(strommeldungen: 1);
        await liste.ZeigtZeilenAsync("A", "C", "B", "D", "E");
        await liste.LasseDieSeiteLeerlaufenAsync();
        await liste.ZeigtZeilenAsync("A", "C", "B", "D", "E");

        if (ende == "pointerup")
        {
            await liste.LasseDieMausLosAsync();
        }
        else
        {
            await liste.BrichDieGesteAbAsync("E");
            await liste.LasseDieMausLosAsync();
        }

        antwortFreigeben.Release();
        var erwartet = new[] { "A", "D", "E", "C", "B" };
        var schreibungen = 3;
        if (ende == "pointercancel")
        {
            erwartet = ["A", "D", "C", "B", "E"];
            schreibungen = 2;
        }

        await WarteAufSchreibungenAsync(liste, schreibungen);
        await liste.ZeigtZeilenAsync(erwartet);
        await Assert.ThatAsync(async () => await ServerReihenfolgeAsync(fall), Is.EqualTo(string.Join(",", erwartet)).After(10000, 50));
    }

    [Test]
    public async Task K3_Wenn_mi_die_Geste_ohne_wartende_Zuege_abbricht_dann_gilt_der_Serverstand_ohne_Neuladen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = new Dictionary<string, string>();
        foreach (var text in new[] { "A", "B", "C", "D", "E" })
        {
            kennungen[text] = await LegeTeilaufgabeAnAsync(fall, fall.Rechnung, text);
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.InstalliereMessungAsync();
        await seite.NeuLadenAsync();
        await liste.ZeigtZeilenAsync("A", "B", "C", "D", "E");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await liste.BeobachteAsync(0);

        await liste.HalteGriffUndZieheAsync("E", "C");
        await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, kennungen["D"], $$"""{"nach":"{{kennungen["A"]}}"}""");
        await liste.WarteBisDieFremdeAenderungGelesenIstAsync(strommeldungen: 1);
        await liste.ZeigtZeilenAsync("A", "B", "C", "D", "E");

        await liste.BrichDieGesteAbAsync("E");
        await liste.LasseDieMausLosAsync();

        await liste.ZeigtZeilenAsync("A", "D", "B", "C", "E");
        Assert.That(liste.SchreibendeAnfragen(), Is.Empty, "Ein Abbruch schreibt nichts.");
    }

    private static async Task<string> ServerReihenfolgeAsync(AufgabeLesen fall) =>
        string.Join(",", (await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Split('~').Select(zeile => zeile.Split('|')[2]));

    private static async Task<string> LegeTeilaufgabeAnAsync(AufgabeLesen fall, Guid aufgabe, string text, bool erledigt = false)
    {
        var mi = await fall.MiAsync();
        var antwort = await fall.WennTeilaufgabeAngelegtWirdAsync(mi, aufgabe, text);
        var kennung = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(antwort, 201, text, false, 1));
        if (erledigt)
        {
            var haken = await fall.WennTeilaufgabeGeaendertWirdAsync(mi, aufgabe, kennung, """{"erledigt":true}""");
            AufgabeLesen.DannIstDieTeilaufgabe(haken, 200, text, true, 2);
        }

        return kennung;
    }

    private static async Task WarteAufSchreibungenAsync(Teilaufgabenabschnitt liste, int anzahl)
    {
        await Assert.ThatAsync(() => Task.FromResult(liste.Abgeschlossen), Is.EqualTo(anzahl).After(10000, 50));
    }
}
