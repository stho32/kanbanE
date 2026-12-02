using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

[TestFixture]
[Category("Akzeptanz")]
public sealed class AufgabeAnlegenTests
{
    private const string ZuErledigen = "Zu erledigen";
    private static string[] Mi => [AnmeldenUndAbmelden.Mi];

    [Test]
    public async Task Wenn_ein_Client_mit_der_Sitzung_von_mi_ohne_Zustaendige_anlegt_dann_hat_die_Aufgabe_eine_GUID_die_Nummer_1_und_keine_Zustaendigen()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();

        var antwort = await fall.WennEinClientAnlegtAsync(mi, "Login reparieren");

        AufgabeAnlegen.DannIstAngelegt(antwort, "entwicklung#1", "Login reparieren", ZuErledigen);
        Assert.That(await fall.KartenAsync(ZuErledigen), Is.EqualTo(new[] { new Karteninhalt("#1", "Login reparieren", "") }));
        Assert.That(await fall.KuerzelAusWerAsync(mi), Is.EqualTo("mi"));
    }

    [Test]
    public async Task Wenn_michaela_mit_dem_Kuerzel_mi_angemeldet_ist_dann_nennt_wer_den_Anmeldenamen_und_das_Kuerzel()
    {
        await using var fall = await AufgabeAnlegen.GegebenMichaelaMitKuerzelMiAufEntwicklungAsync();

        var kuerzel = await fall.KuerzelAusWerAsync(await fall.MiAsync());

        Assert.That(kuerzel, Is.EqualTo("mi"));
    }

    [Test]
    public async Task Wenn_Zustaendige_doppelt_unbekannt_oder_zu_viele_sind_dann_zaehlen_Doppel_einmal_und_Fehlfaelle_legen_nichts_an()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenAufgabenAsync("Datenbank sichern");
        var mi = await fall.MiAsync();
        var bestandVorher = await fall.BestandAsync();
        var einundzwanzig = Enumerable.Range(1, 21).Select(nummer => $"k{nummer}").ToArray();

        var unbekannt = await fall.WennEinClientAnlegtAsync(mi, "Login reparieren", zustaendige: ["mi", "xy"]);
        var zuViele = await fall.WennEinClientAnlegtAsync(mi, "Login reparieren", zustaendige: einundzwanzig);
        var keineListe = await fall.WennEinClientDenRumpfSendetAsync(mi, """{"titel":"Login reparieren","board":"entwicklung","zustaendige":"mi"}""");

        AufgabeAnlegen.DannWurdeAbgewiesen(unbekannt, 400, "zustaendige.unbekannt");
        AufgabeAnlegen.DannWurdeAbgewiesen(zuViele, 400, "zustaendige.ungueltig");
        AufgabeAnlegen.DannWurdeAbgewiesen(keineListe, 400, "zustaendige.ungueltig");
        Assert.That(await fall.BestandAsync(), Is.EqualTo(bestandVorher), "in keinem Fehlfall entsteht etwas, der Kreis steht");
        var doppelt = await fall.WennEinClientAnlegtAsync(mi, "Logout reparieren", zustaendige: ["mi", "mi"]);
        var angelegt = AufgabeAnlegen.DannIstAngelegt(doppelt, "entwicklung#2", "Logout reparieren", ZuErledigen, "mi");
        Assert.That(await fall.ZustaendigeInDerDatenbankAsync(angelegt.Id), Is.EqualTo("mi"));
        var ohne = await fall.WennEinClientAnlegtAsync(mi, "Passwort vergessen", zustaendige: []);
        AufgabeAnlegen.DannIstAngelegt(ohne, "entwicklung#3", "Passwort vergessen", ZuErledigen);
    }

    [Test]
    public async Task Wenn_mi_X_Y_und_Z_in_In_Arbeit_anlegt_dann_liegen_sie_oben_in_ihrer_Spalte_und_eine_fremde_Spalte_ist_ungueltig()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenAufgabenAsync("B", "A");
        await fall.GegebenMiHatPlanungAngelegtAsync();
        var mi = await fall.MiAsync();
        var inArbeit = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var fremd = await fall.SpalteAsync("planung", "In Arbeit");

        await fall.WennEinClientAnlegtAsync(mi, "X", zustaendige: Mi);
        await fall.WennEinClientAnlegtAsync(mi, "Y", zustaendige: Mi);
        var z = await fall.WennEinClientAnlegtAsync(mi, "Z", zustaendige: Mi, spalte: inArbeit);
        var fremdeSpalte = await fall.WennEinClientAnlegtAsync(mi, "W", zustaendige: Mi, spalte: fremd);

        Assert.That((await fall.KartenAsync(ZuErledigen)).Select(karte => karte.Titel), Is.EqualTo(new[] { "Y", "X", "A", "B" }));
        AufgabeAnlegen.DannIstAngelegt(z, "entwicklung#5", "Z", "In Arbeit", "mi");
        Assert.That(await fall.KartenAsync("In Arbeit"), Is.EqualTo(new[] { new Karteninhalt("#5", "Z", "mi") }));
        AufgabeAnlegen.DannWurdeAbgewiesen(fremdeSpalte, 400, "spalte.ungueltig");
        Assert.That(await fall.AnzahlImKopfAsync("In Arbeit"), Is.EqualTo(1));
    }

    [TestCase("  Login reparieren  ", "Login reparieren")]
    [TestCase("Ein Titel aus genau zweihundert Zeichen", null)]
    [TestCase("Zweihundert Zeichen außerhalb der Grundebene", null)]
    public async Task Wenn_mi_einen_gueltigen_Titel_sendet_dann_entsteht_die_Aufgabe_mit_dem_getrimmten_Titel(string beschreibung, string? erwartet)
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var titel = GueltigerTitel(beschreibung);

        var antwort = await fall.WennEinClientAnlegtAsync(await fall.MiAsync(), titel, zustaendige: Mi);

        var gespeichert = erwartet;
        if (gespeichert is null)
        {
            gespeichert = titel;
        }

        AufgabeAnlegen.DannIstAngelegt(antwort, "entwicklung#1", gespeichert, ZuErledigen, "mi");
        Assert.That((await fall.KartenAsync(ZuErledigen)).Single().Titel, Is.EqualTo(gespeichert));
    }

    // Angriffsmatrix I0196 A1–A6 über die API: ein Kürzel wird Zeichen für Zeichen aufgelöst oder abgewiesen, nie über
    // Groß/Klein, Leerraum, ähnlich aussehende Zeichen, Breitenvarianten oder eine Zahl, die zufällig eine Id ist.
    [Test]
    public async Task Wenn_ein_Zustaendiger_nur_aehnlich_aussieht_eine_Id_ist_oder_kein_Text_ist_dann_ist_es_400_und_es_entsteht_nichts()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        var bestandVorher = await fall.BestandAsync();
        string[][] unbekannte =
        [
            ["MI"], ["Mi"], ["mI"], [" mi"], ["mi "], ["mi\t"], ["mi\u00a0"], ["mi\u200b"], ["mi\n"], ["m\u0456"], ["\uff4d\uff49"],
            ["m\u0131"], ["\u217fi"], ["mi\u0307"], [""], ["abcdefghi"], ["1"], ["2"], ["mi", "mi "]
        ];
        string[] ungueltige = ["[2]", "[2.0]", "[true]", "[null]", """[["mi"]]""", """[{"id":2}]""", "\"mi\""];

        var erwartet = new List<string>();
        var bekommen = new List<string>();
        foreach (var zustaendige in unbekannte)
        {
            var rumpf = JsonSerializer.Serialize(new { titel = "Login reparieren", board = "entwicklung", zustaendige });
            erwartet.Add($"{rumpf} -> 400 zustaendige.unbekannt");
            bekommen.Add($"{rumpf} -> {Abweisung(await fall.WennEinClientDenRumpfSendetAsync(mi, rumpf))}");
        }

        foreach (var zustaendige in ungueltige)
        {
            var rumpf = $$"""{"titel":"Login reparieren","board":"entwicklung","zustaendige":{{zustaendige}}}""";
            erwartet.Add($"{rumpf} -> 400 zustaendige.ungueltig");
            bekommen.Add($"{rumpf} -> {Abweisung(await fall.WennEinClientDenRumpfSendetAsync(mi, rumpf))}");
        }

        Assert.That(bekommen, Is.EqualTo(erwartet));
        Assert.That(await fall.BestandAsync(), Is.EqualTo(bestandVorher), "in keinem Fehlfall entsteht etwas, der Kreis steht");
        var angelegt = AufgabeAnlegen.DannIstAngelegt(await fall.WennEinClientAnlegtAsync(mi, "Login reparieren", zustaendige: ["mi"]),
            "entwicklung#1", "Login reparieren", ZuErledigen, "mi");
        Assert.That(await fall.ZustaendigeInDerDatenbankAsync(angelegt.Id), Is.EqualTo("mi"), "Positivkontrolle: das genaue Kürzel");
    }

    [TestCase("""{"titel":"","board":"entwicklung"}""", "titel.ungueltig")]
    [TestCase("""{"titel":"   ","board":"entwicklung"}""", "titel.ungueltig")]
    [TestCase("""{"titel":"Login\nreparieren","board":"entwicklung"}""", "titel.ungueltig")]
    [TestCase("""{"titel":"Login\u0007reparieren","board":"entwicklung"}""", "titel.ungueltig")]
    [TestCase("""{"titel":"\u200b\ufeff\u00ad","board":"entwicklung"}""", "titel.ungueltig")]
    [TestCase("""{"titel":"Login\u202ereparieren","board":"entwicklung"}""", "titel.ungueltig")]
    [TestCase("""{"board":"entwicklung"}""", "titel.ungueltig")]
    [TestCase("""{"titel":3,"board":"entwicklung"}""", "titel.ungueltig")]
    [TestCase("""{"titel":"Login reparieren"}""", "board.fehlt")]
    [TestCase("""{"titel":"Login reparieren","board":""}""", "board.fehlt")]
    [TestCase("""{"titel":"Login reparieren","board":"entwicklung","spalte":"In Arbeit"}""", "spalte.ungueltig")]
    [TestCase("""{"titel":"Login reparieren","board":"entwicklung","spalte":999999}""", "spalte.ungueltig")]
    [TestCase("""{"titel":"Login reparieren","board":"entwicklung","zustaendige":[3]}""", "zustaendige.ungueltig")]
    [TestCase("""[]""", "anfrage.ungueltig")]
    [TestCase("""kein json""", "anfrage.ungueltig")]
    public async Task Wenn_mi_einen_ungueltigen_Rumpf_sendet_dann_ist_es_400_und_es_entsteht_nichts(string rumpf, string fehler)
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        var bestandVorher = await fall.BestandAsync();

        var antwort = await fall.WennEinClientDenRumpfSendetAsync(mi, rumpf);

        AufgabeAnlegen.DannWurdeAbgewiesen(antwort, 400, fehler);
        Assert.That(await fall.BestandAsync(), Is.EqualTo(bestandVorher));
    }

    [Test]
    public async Task Wenn_ein_Titel_aus_201_Zeichen_kommt_dann_ist_es_400_titel_ungueltig()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();

        var antwort = await fall.WennEinClientAnlegtAsync(await fall.MiAsync(), new string('a', 201), zustaendige: Mi);

        AufgabeAnlegen.DannWurdeAbgewiesen(antwort, 400, "titel.ungueltig");
        Assert.That(await fall.KartenAsync(ZuErledigen), Is.Empty);
    }

    [Test]
    public async Task Wenn_jb_ohne_Recht_auf_Entwicklung_und_gibtsnicht_anlegt_dann_ist_es_beide_Male_dieselbe_404()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var jb = await fall.JbAsync();
        var bestandVorher = await fall.BestandAsync();

        var entwicklung = await fall.WennEinClientAnlegtAsync(jb, "Login reparieren", "entwicklung", ["jb"]);
        var gibtsnicht = await fall.WennEinClientAnlegtAsync(jb, "Login reparieren", "gibtsnicht", ["jb"]);
        var unbekannteZustaendige = await fall.WennEinClientAnlegtAsync(jb, "Login reparieren", "entwicklung", ["xy"]);

        Assert.That(entwicklung.Status, Is.EqualTo(404));
        Assert.That(entwicklung.Inhalt, Is.EqualTo(AufgabeAnlegen.NichtGefunden));
        Assert.That(gibtsnicht.Status, Is.EqualTo(404));
        Assert.That(gibtsnicht.Inhalt, Is.EqualTo(entwicklung.Inhalt), "Byte für Byte derselbe Rumpf");
        Assert.That(unbekannteZustaendige.Inhalt, Is.EqualTo(AufgabeAnlegen.NichtGefunden), "ohne Recht verrät das Board nichts über Kürzel");
        Assert.That(await fall.BestandAsync(), Is.EqualTo(bestandVorher));
        Assert.That(await fall.KartenAsync(ZuErledigen), Is.Empty, "mi sieht keine neue Karte");
    }

    [Test]
    public async Task Wenn_jb_eingeladen_ist_dann_ist_es_403_und_mit_bearbeiten_legt_er_an()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        var jb = await fall.JbAsync();

        var eingeladen = await fall.WennEinClientAnlegtAsync(jb, "Login reparieren", zustaendige: ["jb"]);

        AufgabeAnlegen.DannWurdeAbgewiesen(eingeladen, 403, "recht.fehlt");
        Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.Zero);
        await using var zweiter = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await zweiter.GegebenJbHatAufEntwicklungDieStufeAsync(2);
        var bearbeiten = await zweiter.WennEinClientAnlegtAsync(await zweiter.JbAsync(), "Login reparieren", zustaendige: ["jb", "mi"]);
        AufgabeAnlegen.DannIstAngelegt(bearbeiten, "entwicklung#1", "Login reparieren", ZuErledigen, "jb", "mi");
    }

    [Test]
    public async Task Wenn_ohne_Sitzung_oder_mit_fremder_Herkunft_angelegt_wird_dann_401_bzw_403_und_der_Superadmin_legt_ohne_Rechtezeile_an()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();

        var anonym = await fall.WennEinClientAnlegtAsync(null, "Login reparieren");
        var fremd = await fall.WennEinClientDenRumpfSendetAsync(await fall.MiAsync(), """{"titel":"Login reparieren","board":"entwicklung"}""",
            herkunft: AnmeldenUndAbmelden.FremdeHerkunft);
        var superadmin = await fall.WennEinClientAnlegtAsync(fall.Superadmin, "Login reparieren", zustaendige: ["sa"]);

        AufgabeAnlegen.DannWurdeAbgewiesen(anonym, 401, "anmeldung.erforderlich");
        AufgabeAnlegen.DannWurdeAbgewiesen(fremd, 403, "herkunft.unzulaessig");
        AufgabeAnlegen.DannIstAngelegt(superadmin, "entwicklung#1", "Login reparieren", ZuErledigen, "sa");
        Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.EqualTo(1));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_Rumpf_die_Grenze_von_16_KiB_ueberschreitet_dann_413_und_ein_Rumpf_knapp_darunter_legt_an(bool gestueckelt)
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        const string json = """{"titel":"Login reparieren","board":"entwicklung","zustaendige":["mi"]}""";

        var zuGross = await fall.WennEinClientDenRumpfSendetAsync(mi, json.PadRight(16 * 1024 + 1), gestueckelt: gestueckelt);
        var anzahlNachAbweisung = await fall.AnzahlImKopfAsync(ZuErledigen);
        var passend = await fall.WennEinClientDenRumpfSendetAsync(mi, json.PadRight(16000), gestueckelt: gestueckelt);

        AufgabeAnlegen.DannWurdeAbgewiesen(zuGross, 413, "anfrage.zu-gross");
        Assert.That(anzahlNachAbweisung, Is.Zero);
        AufgabeAnlegen.DannIstAngelegt(passend, "entwicklung#1", "Login reparieren", ZuErledigen, "mi");
    }

    [Test]
    public async Task Wenn_ein_Mebibyte_gestueckelt_kommt_dann_wird_es_abgewiesen_ohne_dass_der_Speicher_um_die_Koerpergroesse_waechst()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        var mebibyte = new string(' ', 1024 * 1024);
        var zweiunddreissigMebibyte = new string(' ', 32 * 1024 * 1024);

        var einMebibyte = await fall.WennEinClientDenRumpfSendetAsync(mi, mebibyte, gestueckelt: true);
        var speicherVorher = fall.AnonymerProzessspeicherInByte();
        var gross = await fall.WennEinClientDenRumpfSendetAsync(mi, zweiunddreissigMebibyte, gestueckelt: true);
        var zuwachs = fall.AnonymerProzessspeicherInByte() - speicherVorher;

        AufgabeAnlegen.DannWurdeAbgewiesen(einMebibyte, 413, "anfrage.zu-gross");
        Assert.That(gross.Status, Is.AnyOf(413, 0), "abgewiesen oder Verbindung beendet, nie 201");
        Prozessspeicher.PruefeGegenVollpufferung(zuwachs);
        Assert.That(await fall.WirdDerRumpfVorDemEndeAbgewiesenAsync(mi), Is.True,
            "413 muss eintreffen, bevor der Client das angekündigte MiB vollständig sendet.");
        Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.Zero);
    }

    [Test]
    public async Task Wenn_ein_Client_keinen_JSON_Inhaltstyp_sendet_dann_415_und_nichts_entsteht()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();

        var antwort = await fall.WennEinClientDenRumpfSendetAsync(await fall.MiAsync(), """{"titel":"Login reparieren","board":"entwicklung"}""",
            "text/plain");

        AufgabeAnlegen.DannWurdeAbgewiesen(antwort, 415, "anfrage.kein-json");
        Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.Zero);
    }

    [Test]
    public async Task Wenn_angelegt_und_abgewiesen_wird_dann_nennt_jede_Zeile_Board_Aufgabe_und_Ergebnis_aber_nie_den_Titel()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        const string marke = "Prüfmarke-Zebra-4711";

        var angelegt = await fall.WennEinClientAnlegtAsync(mi, marke, zustaendige: Mi);
        await fall.WennEinClientAnlegtAsync(mi, marke + new string('x', 200), zustaendige: Mi);
        await fall.WennEinClientAnlegtAsync(await fall.JbAsync(), marke, zustaendige: Mi);
        var zeilen = await fall.ZeilenDesAnlegensAsync(3);

        var aufgabe = AufgabeAnlegen.DannIstAngelegt(angelegt, "entwicklung#1", marke, ZuErledigen, "mi");
        var angelegtZeile = zeilen.Single(zeile => zeile.Ereignis == "aufgabe.angelegt");
        Assert.That(angelegtZeile.Text("aufgabeid"), Is.EqualTo(aufgabe.Id.ToString()));
        Assert.That(angelegtZeile.Zahl("boardid"), Is.Not.Null);
        var abgewiesen = zeilen.Where(zeile => zeile.Ereignis == "aufgabe.abgewiesen").Select(zeile => zeile.Text("grund")).ToArray();
        Assert.That(abgewiesen, Is.EqualTo(new[] { "titel.ungueltig", "board.nicht-gefunden" }));
        Assert.That(fall.Konsolenausgabe(), Has.None.Contains(marke), "der Titel steht auf keiner Stufe im Protokoll");
    }

    // R00009 „Protokoll“: auch eine Abweisung nennt das Board (die ID, nie den Slug), kennzeichnet die fehlende Aufgabe und nie den Titel;
    // wer das Board nicht kennt oder nicht sehen darf, bekommt keine Board-ID ins Protokoll.
    [Test]
    public async Task Wenn_die_Anlage_nach_dem_Board_abgewiesen_wird_dann_nennt_die_Zeile_die_Board_ID_den_Grund_und_die_fehlende_Aufgabe_aber_weder_Titel_noch_Slug()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var boardId = await fall.BoardIdAsync("entwicklung");
        const string marke = "Prüfmarke-Zebra-4711";

        var ungueltigeSpalte = await fall.WennEinClientAnlegtAsync(mi, marke, zustaendige: Mi, spalte: 999999);
        var unbekanntesKuerzel = await fall.WennEinClientAnlegtAsync(mi, marke, zustaendige: ["xy"]);
        var eingeladen = await fall.WennEinClientAnlegtAsync(jb, marke, zustaendige: ["jb"]);
        var kontrolle = await fall.WennEinClientAnlegtAsync(mi, marke, zustaendige: Mi, spalte: await fall.SpalteAsync("entwicklung", "In Arbeit"));
        var ohneBoard = await fall.WennEinClientAnlegtAsync(mi, marke, "gibtsnicht", Mi);
        var zeilen = await fall.ZeilenDesAnlegensAsync(5);

        AufgabeAnlegen.DannWurdeAbgewiesen(ungueltigeSpalte, 400, "spalte.ungueltig");
        AufgabeAnlegen.DannWurdeAbgewiesen(unbekanntesKuerzel, 400, "zustaendige.unbekannt");
        AufgabeAnlegen.DannWurdeAbgewiesen(eingeladen, 403, "recht.fehlt");
        AufgabeAnlegen.DannIstAngelegt(kontrolle, "entwicklung#1", marke, "In Arbeit", "mi");
        var abweisungen = zeilen.Where(zeile => zeile.Ereignis == "aufgabe.abgewiesen").ToList();
        Assert.That(abweisungen.Select(zeile => zeile.Text("grund")),
            Is.EqualTo(new[] { "spalte.ungueltig", "zustaendige.unbekannt", "recht.fehlt", "board.nicht-gefunden" }));
        Assert.That(abweisungen.Take(3).Select(zeile => zeile.Zahl("boardid")), Is.All.EqualTo(boardId), "ein bekanntes Board steht mit seiner ID in der Zeile");
        Assert.That(abweisungen.Select(zeile => zeile.Text("aufgabeid")), Is.All.EqualTo("keine"), "keine Aufgabe, und die Zeile sagt es");
        Assert.That(abweisungen[3].Zahl("boardid"), Is.Null, "ein Board, das der Mensch nicht sehen darf, steht nicht im Protokoll");
        Assert.That(abweisungen[3].Text("boardid"), Is.EqualTo("keines"));
        Assert.That(zeilen.Single(zeile => zeile.Ereignis == "aufgabe.angelegt").Zahl("boardid"), Is.EqualTo(boardId), "Positivkontrolle: die Angelegt-Zeile nennt dieselbe ID");
        Assert.That(abweisungen.Select(zeile => zeile.Roh), Has.None.Contains("entwicklung").IgnoreCase, "kein Slug");
        Assert.That(fall.Konsolenausgabe(), Has.None.Contains(marke), "kein Titel");
    }

    private static string GueltigerTitel(string beschreibung) => beschreibung switch
    {
        "Ein Titel aus genau zweihundert Zeichen" => new string('a', 200),
        "Zweihundert Zeichen außerhalb der Grundebene" => string.Concat(Enumerable.Repeat(char.ConvertFromUtf32(0x1F600), 200)),
        _ => beschreibung
    };

    private static string Abweisung(Apiantwort antwort)
    {
        var fehler = "";
        if (antwort.Status == 400)
        {
            using var json = JsonDocument.Parse(antwort.Inhalt);
            fehler = json.RootElement.GetProperty("fehler").GetString()!;
        }

        return $"{antwort.Status} {fehler}";
    }
}
