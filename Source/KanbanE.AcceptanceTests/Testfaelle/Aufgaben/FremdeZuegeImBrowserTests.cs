using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00086 K4–K8 und Angriffsmatrix I0070 (N, D, F, O, W) im Browser gegen das echte Programm (B0837, B0838, B0840).
// Testwelt aus R00042: Entwicklung mit „Rechnung prüfen“ in „Zu erledigen“ und „Login reparieren“ in „In Arbeit“; „Personal“ gehört ka.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class FremdeZuegeImBrowserTests
{
    private const string Marke = "Zebrafink-232";
    private const string Marken = """<img src=x onerror="window.__x=1">""";

    // K4 und K5: ein Agent bewegt und ordnet um; zwei Sichten folgen, die Sicht auf ein anderes Board liest nichts nach (F0023, N7).
    [Test]
    [CancelAfter(180_000)]
    public async Task K4_K5_N7_Wenn_ein_Agent_bewegt_und_umordnet_dann_folgen_beide_Sichten_und_Personal_liest_nichts()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var st = await fall.GegebenEinAgentAufEntwicklungAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync();
        await using var ka = await fall.GegebenKaAufPersonalImBrowserAsync();
        foreach (var sicht in new[] { mi, jb })
        {
            await sicht.Beschreibung.WarteBisDerStromOffenIstAsync();
            await sicht.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "1"), ("In Arbeit", "1"), ("Erledigt", "0"));
        }

        await ka.Beschreibung.WarteBisDerStromOffenIstAsync();
        await ka.Boardinfo.BlendeEinAsync();
        await ka.Boardinfo.ZeigtDenLeerenBereichAsync(darfBearbeiten: true);
        var lesungenAufPersonal = ka.Boardsicht.ZaehleSpaltenlesungen("personal");
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");

        Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Rechnung, eIn)).Status, Is.EqualTo(200));
        foreach (var sicht in new[] { mi, jb })
        {
            await sicht.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "2"), ("Erledigt", "0"));
            await sicht.Boardsicht.ZeigtKartenAsync(1, "Rechnung prüfen", "Login reparieren");
        }

        Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Login, eIn, platz: 1)).Status, Is.EqualTo(200));
        foreach (var sicht in new[] { mi, jb })
        {
            await sicht.Boardsicht.ZeigtKartenAsync(1, "Login reparieren", "Rechnung prüfen");
        }

        await fall.WennInfoAufPersonalErscheintAsync();
        await ka.Boardinfo.ZeigtTextAsync("Kontrolle auf Personal");
        Assert.That(lesungenAufPersonal(), Is.Zero);
        Assert.That(mi.Konsolenfehler.Concat(jb.Konsolenfehler), Is.Empty);
    }

    // K8: eine fremd angelegte Karte steht oben, der Kopf zählt eins mehr; die eigene Anlage steht genau einmal da (B0840).
    [Test]
    [CancelAfter(180_000)]
    public async Task K8_Wenn_ein_Agent_anlegt_dann_steht_die_Karte_oben_und_eine_eigene_Anlage_genau_einmal()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var st = await fall.GegebenEinAgentAufEntwicklungAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync();
        await jb.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");

        var angelegt = await fall.WennAngelegtWirdAsync(st, "Export prüfen", "entwicklung", eZu);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        foreach (var sicht in new[] { jb, mi })
        {
            await sicht.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "2"), ("In Arbeit", "1"), ("Erledigt", "0"));
            await sicht.Boardsicht.ZeigtKartenAsync(0, "Export prüfen", "Rechnung prüfen");
        }

        var lesungen = mi.LiveKarte.ZaehleLesungen();
        await mi.Aufgabendialog.OeffneMitNAsync();
        await mi.Aufgabendialog.WennMiAnlegtAsync("Eigene Anlage");
        await mi.Boardsicht.ZeigtKartenAsync(0, "Eigene Anlage", "Export prüfen", "Rechnung prüfen");
        await mi.WarteEinenZeichenschrittAsync();
        await jb.Boardsicht.ZeigtKartenAsync(0, "Eigene Anlage", "Export prüfen", "Rechnung prüfen");
        Assert.That(lesungen().Count(pfad => pfad.Contains($"/spalten/{eZu}/")), Is.InRange(1, 2), "eigene Anlage und ihre Meldung");
        Assert.That(await mi.LiveKarte.AnzahlKartenImBoardAsync(), Is.EqualTo(4), "keine Karte steht doppelt");
    }

    // D3: ein fremder Zug nimmt der Karte den Fokus nicht, und niemand sagt ihn an (PO #70).
    [Test]
    [CancelAfter(180_000)]
    public async Task D3_Wenn_ein_Agent_die_fokussierte_Karte_bewegt_dann_folgt_der_Fokus_ihr_und_nichts_wird_angesagt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var st = await fall.GegebenEinAgentAufEntwicklungAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync();
        await jb.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eErledigt = await fall.SpalteAsync("entwicklung", "Erledigt");
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        await jb.LiveKarte.FokussiereAsync(fall.Login);
        var ansage = await jb.LiveKarte.AnsageAsync();

        for (var runde = 0; runde < 3; runde++)
        {
            Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Login, eErledigt)).Status, Is.EqualTo(200));
            await jb.Boardsicht.ZeigtKartenAsync(2, "Login reparieren");
            await jb.LiveKarte.IstFokussiertAsync(fall.Login);
            Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Login, eZu)).Status, Is.EqualTo(200));
            await jb.Boardsicht.ZeigtKartenAsync(0, "Login reparieren", "Rechnung prüfen");
            await jb.LiveKarte.IstFokussiertAsync(fall.Login);
        }

        Assert.That(await jb.LiveKarte.AnsageAsync(), Is.EqualTo(ansage));
    }

    // D1: Fremdtext in Titel und Label erscheint nach dem Live-Nachlesen als Text — über Anlage, Änderung und Zug —, nie als Markup.
    [Test]
    [CancelAfter(180_000)]
    public async Task D1_Wenn_ein_Agent_Markup_als_Titel_und_Label_setzt_dann_zeigen_alle_Live_Wege_es_als_Text()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var st = await fall.GegebenEinAgentAufEntwicklungAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync();
        await jb.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");

        const string markeImLabel = "<b onclick=\"window.__x=2\">Zebrafink-232</b>";
        var angelegt = await fall.WennAngelegtWirdAsync(st, Marken, "entwicklung", eZu);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        var aufgabe = System.Text.Json.JsonDocument.Parse(angelegt.Inhalt).RootElement.GetProperty("id").GetGuid();
        await jb.Boardsicht.ZeigtKartenAsync(0, Marken, "Rechnung prüfen");
        await fall.WennDerAgentDieFelderSetztAsync(st, aufgabe, new { labels = new[] { markeImLabel } });
        await jb.LiveKarte.ZeigtMetadatumAsync(aufgabe, markeImLabel);
        Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", aufgabe, eIn)).Status, Is.EqualTo(200));
        await jb.Boardsicht.ZeigtKartenAsync(1, Marken, "Login reparieren");
        await jb.LiveKarte.ZeigtMetadatumAsync(aufgabe, markeImLabel);

        Assert.That(await jb.LiveKarte.MarkenCodeLiefAsync(), Is.False);
        Assert.That(await jb.LiveKarte.AnzahlElementeAsync("img[src='x'], script"), Is.Zero);
        Assert.That(await jb.LiveKarte.AnzahlElementeAsync("[onclick]"), Is.Zero);
        Assert.That(jb.Konsolenfehler, Is.Empty);
    }

    // K6: unter dem Zeiger von mi ändert sich nichts, bis sie loslässt; danach zeigen alle Spalten den Serverstand mit beiden Karten, und der
    // Fokus von jb liegt auf der fremd bewegten Karte in ihrer neuen Spalte.
    [Test]
    [CancelAfter(180_000)]
    public async Task K6_Wenn_mi_eine_Karte_haelt_und_ein_Agent_eine_andere_bewegt_dann_zeichnet_die_Sicht_erst_nach_dem_Loslassen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var st = await fall.GegebenEinAgentAufEntwicklungAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await jb.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eErledigt = await fall.SpalteAsync("entwicklung", "Erledigt");
        await jb.LiveKarte.FokussiereAsync(fall.Login);
        await mi.LiveKarte.BeobachteBahnersetzungenAsync();
        await mi.LiveKarte.GreifeKarteAsync(fall.Rechnung);

        var antwort = mi.LiveKarte.WarteAufSpaltenantwortAsync("entwicklung", eErledigt);
        Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Login, eErledigt)).Status, Is.EqualTo(200));
        await antwort;
        await jb.Boardsicht.ZeigtKartenAsync(2, "Login reparieren");
        await jb.LiveKarte.IstGenauEinmalVorhandenUndFokussiertAsync(fall.Login);
        await mi.WarteEinenZeichenschrittAsync();
        Assert.That(await mi.LiveKarte.BahnersetzungenAsync(eErledigt), Is.Zero, "unter dem Zeiger ändert sich nichts");
        await mi.LiveKarte.KarteWirdGehaltenAsync();

        await mi.LiveKarte.LasseAufSpalteFallenAsync(eErledigt);
        foreach (var sicht in new[] { mi, jb })
        {
            await sicht.Boardsicht.ZeigtKartenAsync(2, "Rechnung prüfen", "Login reparieren");
            await sicht.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "0"), ("Erledigt", "2"));
        }

        await jb.LiveKarte.IstGenauEinmalVorhandenUndFokussiertAsync(fall.Login);
    }

    // N3, N4, D2: feindliche und fremde Rahmenwerte lösen keine Lesung aus und setzen nichts ein; der nächste gültige Rahmen wirkt.
    [Test]
    [CancelAfter(240_000)]
    public async Task N3_N4_D2_Wenn_ein_gestellter_Strom_feindliche_Rahmen_sendet_dann_liest_die_Sicht_nichts_und_der_naechste_gueltige_wirkt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync();
        await mi.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var fremd = fall.SpalteInArbeitVonPersonal;
        var lesungen = mi.LiveKarte.ZaehleLesungen();
        var aufgabe = fall.Rechnung.ToString();
        var ungueltigeSpalten = new[]
        {
            "\"1/../../x\"", "\"1?x=y\"", "\"1\\\"] , body [x=\\\"\"", "\"1e0\"", "\"0x1\"", $"\"{eIn}\"", "-1", "0", "1.5",
            "9007199254740993", "2147483648", "true", "null", "[]", "{}", "\"\""
        };
        var ungueltigeAufgaben = new[]
        {
            "\"abc\"", $"\"{{{aufgabe}}}\"", $"\"{aufgabe[..^1]}\\\"\"", $"\"{aufgabe[..^1]}]\"", $"\"{aufgabe.Replace("-", "")}\"", $"\"{aufgabe}0\"",
            "5", "null", "[]", "{}", "true"
        };

        foreach (var art in new[] { "aufgabe.bewegt", "aufgabe.umgeordnet", "aufgabe.angelegt" })
        {
            foreach (var spalte in ungueltigeSpalten)
            {
                await mi.LiveKarte.SendeRahmenAsync(0, art, $$"""{"aufgabe":"{{aufgabe}}","spalte":{{spalte}}}""");
                await mi.LiveKarte.SendeRahmenAsync(0, art, $$"""{"aufgabe":"{{aufgabe}}","spalte":{{eIn}},"vonSpalte":{{spalte}}}""");
            }

            foreach (var wert in ungueltigeAufgaben)
            {
                await mi.LiveKarte.SendeRahmenAsync(0, art, $$"""{"aufgabe":{{wert}},"spalte":{{eIn}},"vonSpalte":{{eZu}}}""");
            }

            foreach (var rahmen in new[] { """{"spalte":%1}""", """{"aufgabe":"%0"}""", "{}", "null", "[]", "kein JSON", "\"text\"" })
            {
                await mi.LiveKarte.SendeRahmenAsync(0, art, rahmen.Replace("%0", aufgabe).Replace("%1", eIn.ToString()));
            }

            // N4: gültige Form, aber keine Spalte dieses Boards (Spalte von Personal, erfundene Zahl): nichts wird gelesen.
            foreach (var unbekannt in new[] { fremd, 99999 })
            {
                await mi.LiveKarte.SendeRahmenAsync(0, art, $$"""{"aufgabe":"{{aufgabe}}","spalte":{{unbekannt}},"vonSpalte":{{unbekannt}}}""");
            }
        }

        await mi.WarteEinenZeichenschrittAsync();
        Assert.That(lesungen(), Is.Empty, "kein einziger der feindlichen Rahmen löst eine Lesung aus");
        Assert.That(mi.Konsolenfehler, Is.Empty);

        // Positivkontrolle und N4: der gültige Rahmen liest genau die bekannte Spalte; die unbekannte Von-Spalte wird nicht gelesen.
        var antwort = mi.LiveKarte.WarteAufSpaltenantwortAsync("entwicklung", eIn);
        await mi.LiveKarte.SendeRahmenAsync(0, "aufgabe.bewegt", $$"""{"aufgabe":"{{aufgabe}}","spalte":{{eIn}},"vonSpalte":99999}""");
        await antwort;
        await mi.WarteEinenZeichenschrittAsync();
        Assert.That(lesungen().Select(pfad => new Uri("http://x" + pfad).AbsolutePath), Is.EqualTo(new[] { $"/api/boards/entwicklung/spalten/{eIn}/karten" }));

        // D2: Marken in allen Feldern und in einem unbekannten Zusatzfeld erreichen weder das DOM noch die Konsole.
        var markenantwort = mi.LiveKarte.WarteAufSpaltenantwortAsync("entwicklung", eIn);
        var markeAlsJson = Marken.Replace("\"", "\\\"");
        await mi.LiveKarte.SendeRahmenAsync(0, "aufgabe.umgeordnet", $$"""
            {"id":"{{markeAlsJson}}","art":"{{markeAlsJson}}","board":"{{Marke}}","zeit":"{{Marke}}","titel":"{{markeAlsJson}}","aufgabe":"{{aufgabe}}","spalte":{{eIn}},"vonSpalte":{{eIn}}}
            """);
        await markenantwort;
        await mi.WarteEinenZeichenschrittAsync();
        Assert.That(await mi.LiveKarte.SeitentextUndMarkupEnthaeltAsync("Zebrafink"), Is.False);
        Assert.That(await mi.LiveKarte.MarkenCodeLiefAsync(), Is.False);
        Assert.That(mi.Konsolenfehler, Is.Empty);
    }

    // N5 und N6: je Sicht genau ein Strom, auch nach Boardwechseln; ein Rahmen des alten Stroms trifft die neue Sicht nicht.
    [Test]
    [CancelAfter(180_000)]
    public async Task N5_N6_Wenn_das_Board_wechselt_dann_ist_je_Sicht_ein_Strom_offen_und_ein_Rahmen_des_alten_liest_nichts()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var sa = await fall.GegebenSuperadminImBrowserAsync();
        await sa.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await sa.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var aufgabe = fall.Rechnung.ToString();
        var lesungen = sa.LiveKarte.ZaehleLesungen();

        var zaehler = 1;
        foreach (var hash in new[] { "personal", "entwicklung", "personal", "entwicklung" })
        {
            await sa.OeffneHashAsync($"#/board/{hash}");
            await sa.Boardsicht.AdresseEndetAufAsync($"/board/{hash}");
            zaehler++;
            await sa.LiveKarte.WarteAufStromzahlAsync(zaehler);
            Assert.That(await sa.LiveKarte.OffeneStroemeAsync(), Is.EqualTo(1), $"nach dem Wechsel auf {hash}");
        }

        await sa.OeffneHashAsync("#/board/personal");
        await sa.Boardsicht.AdresseEndetAufAsync("/board/personal");
        await sa.LiveKarte.WarteAufStromzahlAsync(zaehler + 1);
        await sa.WarteEinenZeichenschrittAsync();
        var vorher = lesungen().Length;
        foreach (var strom in Enumerable.Range(0, zaehler))
        {
            await sa.LiveKarte.SendeRahmenAsync(strom, "aufgabe.bewegt", $$"""{"aufgabe":"{{aufgabe}}","spalte":{{eIn}},"vonSpalte":{{eIn}}}""");
        }

        await sa.WarteEinenZeichenschrittAsync();
        Assert.That(lesungen().Length, Is.EqualTo(vorher), "kein Rahmen eines alten Stroms und keiner mit einer fremden Spalte liest in Personal");
        Assert.That(await sa.LiveKarte.OffeneStroemeAsync(), Is.EqualTo(1));
    }

    // F1, F2, O1: eine Flut von Zügen bündelt sich auf höchstens zwei Lesungen je Spalte, gelesen werden nur die genannten Spalten,
    // und die spätere Lesung zeigt den neueren Stand.
    [Test]
    [CancelAfter(180_000)]
    public async Task F1_F2_O1_Wenn_viele_Zuege_waehrend_einer_Lesung_ankommen_dann_gibt_es_zwei_Lesungen_je_Spalte_und_der_neue_Stand_gewinnt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var st = await fall.GegebenEinAgentAufEntwicklungAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync();
        await jb.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await jb.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var aufgabe = fall.Rechnung.ToString();
        var lesungen = jb.LiveKarte.ZaehleLesungen();
        var gehalten = await jb.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        try
        {
            Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Rechnung, eIn)).Status, Is.EqualTo(200));
            await gehalten.WarteAufAsync(2);
            for (var nummer = 0; nummer < 10; nummer++)
            {
                await jb.LiveKarte.SendeRahmenAsync(0, "aufgabe.bewegt", $$"""{"aufgabe":"{{aufgabe}}","spalte":{{eIn}},"vonSpalte":{{eZu}}}""");
            }

            Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Login, eIn, platz: 1)).Status, Is.EqualTo(200));
            await jb.WarteEinenZeichenschrittAsync();
            Assert.That(lesungen(), Has.Length.EqualTo(2), "Zug und Von-Spalte: je Spalte läuft eine Lesung, die zweite wartet");
            await gehalten.GibFreiAsync(0);
            await gehalten.GibFreiAsync(1);
            await gehalten.WarteAufAsync(4);
            await gehalten.GibFreiAsync(2);
            await gehalten.GibFreiAsync(3);
            await jb.Boardsicht.ZeigtKartenAsync(1, "Login reparieren", "Rechnung prüfen");
            await jb.WarteEinenZeichenschrittAsync();
            Assert.That(lesungen().Select(pfad => pfad.Split('/')[^2]), Is.EquivalentTo(new[] { $"{eIn}", $"{eZu}", $"{eIn}", $"{eZu}" }),
                "nur die genannten Spalten, je höchstens zweimal");
        }
        finally
        {
            gehalten.GibAllesFrei();
        }
    }

    // O5 und O6: eine gehaltene Karte wird nicht umgezeichnet, und jedes Ende des Zugs löst das Warten auf.
    [TestCase("Escape")]
    [TestCase("blur")]
    [TestCase("visibilitychange")]
    [TestCase("pointercancel")]
    [CancelAfter(180_000)]
    public async Task O5_O6_Wenn_eine_Karte_gehalten_wird_dann_zeichnet_die_Sicht_nach_jedem_Ende_des_Zugs_den_Serverstand(string weg)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var st = await fall.GegebenEinAgentAufEntwicklungAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eErledigt = await fall.SpalteAsync("entwicklung", "Erledigt");
        await mi.LiveKarte.BeobachteBahnersetzungenAsync();
        await mi.LiveKarte.GreifeKarteAsync(fall.Rechnung);

        var antwort = mi.LiveKarte.WarteAufSpaltenantwortAsync("entwicklung", eErledigt);
        Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Login, eErledigt)).Status, Is.EqualTo(200));
        await antwort;
        await mi.WarteEinenZeichenschrittAsync();
        Assert.That(await mi.LiveKarte.BahnersetzungenAsync(eErledigt), Is.Zero, "bis zum Ende des Zugs wird nichts umgezeichnet");
        await mi.LiveKarte.KarteWirdGehaltenAsync();

        await mi.LiveKarte.BeendeDenZugAsync(weg);
        await mi.Boardsicht.ZeigtKartenAsync(2, "Login reparieren");
        await mi.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "1"), ("In Arbeit", "0"), ("Erledigt", "1"));
        await mi.WarteEinenZeichenschrittAsync();
        Assert.That(await mi.LiveKarte.BahnersetzungenAsync(eErledigt), Is.EqualTo(1), "genau eine Zeichnung der betroffenen Spalte");
    }

    // F0024 (K7, W1, W2): das Fenster liest bei einem Zug seiner Aufgabe nach und behält den Entwurf; bei einem Umsortieren oder einer
    // anderen Aufgabe liest es nicht.
    [Test]
    [CancelAfter(180_000)]
    public async Task K7_W1_W2_Wenn_ein_Agent_die_offene_Aufgabe_bewegt_dann_nennt_das_Fenster_die_Spalte_und_der_Entwurf_bleibt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var st = await fall.GegebenEinAgentAufEntwicklungAsync();
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Rechnung);
        await mi.Felder.ZeigtAsync("Zu erledigen", "Keine Klasse", [], "Keine Fälligkeit");
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.Felder.WaehleDenTitelstiftAsync();
        await mi.Felder.SchreibeTitelAsync("Login absichern");
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var fensterlesungen = mi.LiveKarte.ZaehleAufgabenlesungen(fall.Rechnung);
        var andereLesungen = mi.LiveKarte.ZaehleAufgabenlesungen(fall.Login);
        var spaltenlesungen = mi.LiveKarte.ZaehleLesungen();

        var eErledigt = await fall.SpalteAsync("entwicklung", "Erledigt");

        // W1: eine andere Aufgabe bewegt sich — die Sicht liest ihre Spalten, das Fenster liest nichts.
        var antwortAndere = mi.LiveKarte.WarteAufSpaltenantwortAsync("entwicklung", eErledigt);
        Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Login, eErledigt)).Status, Is.EqualTo(200));
        await antwortAndere;
        await mi.WarteEinenZeichenschrittAsync();
        Assert.That(fensterlesungen(), Is.Zero);
        Assert.That(andereLesungen(), Is.Zero);

        // K7: die offene Aufgabe wechselt die Spalte — ein Lesen, das Fenster nennt „In Arbeit“, der Entwurf steht weiter da.
        Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Rechnung, eIn)).Status, Is.EqualTo(200));
        await mi.Felder.ZeigtAsync("In Arbeit", "Keine Klasse", [], "Keine Fälligkeit");
        Assert.That(await mi.Felder.TitelfeldwertAsync(), Is.EqualTo("Login absichern"));
        await mi.Felder.FokusLiegtImTitelfeldAsync();
        Assert.That(fensterlesungen(), Is.EqualTo(1));

        // K7: ein Umsortieren der offenen Aufgabe in ihrer Spalte löst im Fenster kein Lesen aus (Kontrolle: die Sicht liest).
        Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Login, eIn, platz: 1)).Status, Is.EqualTo(200));
        await mi.Boardsicht.ZeigtKartenAsync(1, "Login reparieren", "Rechnung prüfen");
        var vorher = spaltenlesungen().Length;
        var antwortUmsortiert = mi.LiveKarte.WarteAufSpaltenantwortAsync("entwicklung", eIn);
        Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Rechnung, eIn, platz: 1)).Status, Is.EqualTo(200));
        await antwortUmsortiert;
        await mi.Boardsicht.ZeigtKartenAsync(1, "Rechnung prüfen", "Login reparieren");
        await mi.WarteEinenZeichenschrittAsync();
        Assert.That(spaltenlesungen().Length, Is.GreaterThan(vorher), "Positivkontrolle: die Sicht las nach");
        Assert.That(fensterlesungen(), Is.EqualTo(1));
        Assert.That(await mi.Felder.TitelfeldwertAsync(), Is.EqualTo("Login absichern"));
        Assert.That(mi.Konsolenfehler, Is.Empty);
    }
}
