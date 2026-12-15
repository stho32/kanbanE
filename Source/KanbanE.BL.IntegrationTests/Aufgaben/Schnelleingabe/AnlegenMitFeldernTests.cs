using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Schnelleingabe;

// F0123 (R00150 US-2): die strukturierten Felder `klasse`, `labels`, `faellig`, `herkunft` beim Anlegen, ohne Schnelleingabe — der Titel bleibt wörtlich.
[TestFixture]
public sealed class AnlegenMitFeldernTests
{
    [Test]
    public async Task Wenn_der_Agent_Felder_ohne_Flag_sendet_dann_bleibt_der_Titel_woertlich_und_die_Felder_stehen_in_Stand_1_mit_je_einer_Historienzeile()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var felder = new Anlagefelder("bug", ["ui"], "2026-12-16", ["kd:I0007"]);

        var ergebnis = await welt.LegeAnAsync("Login @jb due:morgen", felder, ["jb"]);

        var aufgabe = Schnelleingabewelt.Angelegt(ergebnis);
        Assert.That(await welt.ZeileAsync(aufgabe.Id), Is.EqualTo("Login @jb due:morgen|1|bug|2026-12-16|jb|ui|kd:I0007"));
        var bug = await welt.KlasseIdAsync("bug");
        var historie = await welt.HistorieAsync(aufgabe.Id);
        Assert.That(historie.Select(zeile => zeile.Split('|')[0]), Is.EqualTo(new[]
            { "aufgabe.angelegt", "aufgabe.klasse", "aufgabe.labels", "aufgabe.faellig", "aufgabe.herkunft" }), "je gesetztem Feld genau eine Zeile in der Reihenfolge des Änderungsweges");
        Assert.That(historie[1], Is.EqualTo($"aufgabe.klasse|<null>|{{\"klasseId\":{bug}}}"));
        Assert.That(historie[2], Is.EqualTo("aufgabe.labels|<null>|[\"ui\"]"));
        Assert.That(historie[3], Is.EqualTo("aufgabe.faellig|<null>|2026-12-16"));
        Assert.That(historie[4], Is.EqualTo($"aufgabe.herkunft|<null>|{{\"anwendungId\":{welt.Kd},\"verweis\":\"I0007\"}}"));
        Assert.That(aufgabe.Felder, Is.EqualTo(new AngelegteFelder("bug", ["ui"], "2026-12-16", ["kd:I0007"])).Using<AngelegteFelder>(GleicheFelder), "die Antwort nennt die Felder");
        Assert.That(welt.Verteiler.Meldungen.Select(meldung => meldung.Ereignis.Art), Is.EqualTo(new[] { "aufgabe.angelegt" }), "eine Meldung je Anlage");
    }

    [Test]
    public async Task Wenn_keine_Felder_gesendet_werden_dann_ist_nichts_gesetzt_und_nur_aufgabe_angelegt_steht_in_der_Historie()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();

        var aufgabe = Schnelleingabewelt.Angelegt(await welt.LegeAnAsync("Login reparieren"));

        Assert.That(await welt.ZeileAsync(aufgabe.Id), Is.EqualTo("Login reparieren|1|-|-|mi|-|-"));
        Assert.That((await welt.HistorieAsync(aufgabe.Id)).Length, Is.EqualTo(1));
        Assert.That(aufgabe.Felder, Is.Null);
    }

    [TestCase("ops")]
    [TestCase("gibtsnicht")]
    [TestCase("")]
    [TestCase("BUG")]
    [TestCase("bug ")]
    [TestCase("none")]
    public async Task Wenn_die_Klasse_auf_dem_Anlageboard_nicht_besteht_dann_ist_sie_unbekannt_und_nichts_entsteht(string schluessel)
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var vorher = await welt.StandAsync();

        var ergebnis = await welt.LegeAnAsync("Login", new Anlagefelder(Klasse: schluessel));

        Assert.That(ergebnis, Is.EqualTo(new Aufgabenanlageergebnis.FeldAbgelehnt(welt.Entwicklung.Id, "klasse.unbekannt")));
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "keine Aufgabe, keine Nummer, keine Historie");
        Assert.That(Schnelleingabewelt.Angelegt(await welt.LegeAnAsync("Login", new Anlagefelder(Klasse: "bug"))).Nummer, Is.EqualTo(1), "Positivkontrolle");
    }

    [Test]
    public async Task Wenn_die_Klasse_nur_ein_anderes_Board_fuehrt_dann_ist_sie_auch_fuer_den_Superadmin_unbekannt_und_bug_gilt_mit_der_Klasse_des_Anlageboards()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();

        var ops = await welt.LegeAnAsync("Login", new Anlagefelder(Klasse: "ops"), ["sa"], welt.Superadmin);
        var bug = await welt.LegeAnAsync("Login", new Anlagefelder(Klasse: "bug"), ["sa"], welt.Superadmin);

        Assert.That(ops, Is.TypeOf<Aufgabenanlageergebnis.FeldAbgelehnt>(), "die Klassen des Anlageboards zählen, nicht die Summe der sichtbaren Boards");
        Assert.That(await welt.ZeileAsync(Schnelleingabewelt.Angelegt(bug).Id), Does.Contain("|bug|"));
    }

    [Test]
    public async Task Wenn_20_oder_21_Labels_oder_Herkuenfte_gesendet_werden_dann_gehen_20_und_21_ist_ein_Fehler()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var zwanzigLabels = Enumerable.Range(1, 20).Select(zahl => $"l{zahl}").ToArray();
        var zwanzigHerkuenfte = Enumerable.Range(1, 20).Select(zahl => $"kd:{zahl}").ToArray();

        var labelsGehen = await welt.LegeAnAsync("A", new Anlagefelder(Labels: zwanzigLabels));
        var herkuenfteGehen = await welt.LegeAnAsync("B", new Anlagefelder(Herkunft: zwanzigHerkuenfte));
        var einundzwanzigLabels = await welt.LegeAnAsync("C", new Anlagefelder(Labels: [.. zwanzigLabels, "l21"]));
        var einundzwanzigHerkuenfte = await welt.LegeAnAsync("D", new Anlagefelder(Herkunft: [.. zwanzigHerkuenfte, "kd:21"]));

        Assert.That(labelsGehen, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>());
        Assert.That(herkuenfteGehen, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>());
        Assert.That(einundzwanzigLabels, Is.EqualTo(new Aufgabenanlageergebnis.FeldAbgelehnt(welt.Entwicklung.Id, "labels.ungueltig")));
        Assert.That(einundzwanzigHerkuenfte, Is.EqualTo(new Aufgabenanlageergebnis.FeldAbgelehnt(welt.Entwicklung.Id, "herkunft.zu-viele")));
    }

    [TestCase("labels", "labels.ungueltig")]
    [TestCase("faellig", "faellig.ungueltig")]
    [TestCase("herkunft", "herkunft.ungueltig")]
    [TestCase("anwendung", "herkunft.anwendung-unbekannt")]
    public async Task Wenn_ein_Feld_ungueltig_ist_dann_gilt_der_Code_des_Einzelwegs_und_es_entsteht_nichts_auch_nicht_fuer_die_gueltigen_Felder(string feld, string code)
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var vorher = await welt.StandAsync();
        var felder = feld switch
        {
            "labels" => new Anlagefelder("bug", [new string('x', 51)], "2026-12-16", ["kd:I0007"]),
            "faellig" => new Anlagefelder("bug", ["ui"], "2026-13-01", ["kd:I0007"]),
            "herkunft" => new Anlagefelder("bug", ["ui"], "2026-12-16", ["kd I0007"]),
            _ => new Anlagefelder("bug", ["ui"], "2026-12-16", ["kd:I0007", "zz:1"])
        };

        var ergebnis = await welt.LegeAnAsync("Login", felder);

        Assert.That(ergebnis, Is.EqualTo(new Aufgabenanlageergebnis.FeldAbgelehnt(welt.Entwicklung.Id, code)));
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "eine Transaktion: weder Aufgabe noch Nummer noch Historie");
    }

    [TestCase("2026-12-16T00:00")]
    [TestCase("2026-02-29")]
    [TestCase("16.12.2026")]
    [TestCase(" 2026-12-16")]
    [TestCase("")]
    public async Task Wenn_die_Faelligkeit_nicht_genau_JJJJ_MM_TT_ist_dann_ist_sie_ungueltig(string faellig)
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();

        var ergebnis = await welt.LegeAnAsync("Login", new Anlagefelder(Faellig: faellig));

        Assert.That(ergebnis, Is.EqualTo(new Aufgabenanlageergebnis.FeldAbgelehnt(welt.Entwicklung.Id, "faellig.ungueltig")));
    }

    [Test]
    public async Task Wenn_der_Verweis_ungueltig_ist_aber_die_Anwendung_besteht_dann_ist_es_herkunft_ungueltig_und_bei_unbekannter_Anwendung_anwendung_unbekannt()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();

        var zuLang = await welt.LegeAnAsync("A", new Anlagefelder(Herkunft: ["kd:" + new string('x', 101)]));
        var unbekannt = await welt.LegeAnAsync("B", new Anlagefelder(Herkunft: ["zz:" + new string('x', 101)]));

        Assert.That(zuLang, Is.EqualTo(new Aufgabenanlageergebnis.FeldAbgelehnt(welt.Entwicklung.Id, "herkunft.ungueltig")));
        Assert.That(unbekannt, Is.EqualTo(new Aufgabenanlageergebnis.FeldAbgelehnt(welt.Entwicklung.Id, "herkunft.ungueltig")),
            "ein Element ohne gültige Form (hier der zu lange Verweis) ist ungültig, bevor das Register gefragt wird");
    }

    [Test]
    public async Task Wenn_ein_Feld_falschen_Typs_gelesen_wurde_dann_gilt_Recht_vor_Wert_und_erst_dann_der_Code_des_Feldes()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var felder = new Anlagefelder(Lesefehler: "labels.ungueltig");
        var vorher = await welt.StandAsync();

        var ohneSicht = await welt.LegeAnAsync("Login", felder, wer: welt.Jb);
        await welt.Lese.Welt.GewaehreAsync(welt.Entwicklung, welt.Jb, 1);
        var eingeladen = await welt.LegeAnAsync("Login", felder, wer: welt.Jb);
        var bearbeiter = await welt.LegeAnAsync("Login", felder);

        Assert.That(ohneSicht, Is.TypeOf<Aufgabenanlageergebnis.OhneSichtbaresBoard>());
        Assert.That(eingeladen, Is.TypeOf<Aufgabenanlageergebnis.OhneBearbeitungsrecht>());
        Assert.That(bearbeiter, Is.EqualTo(new Aufgabenanlageergebnis.FeldAbgelehnt(welt.Entwicklung.Id, "labels.ungueltig")));
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));
    }

    // Angriffsmatrix W3: die Anlage hält die nachgeschlagene Anwendung bis zum Commit; das Entfernen wartet und findet danach die Herkunft (409 statt einer Aufgabe ohne Anwendung).
    [Test]
    public async Task Wenn_die_Anwendung_waehrend_der_Anlage_entfernt_werden_soll_dann_wartet_das_Entfernen_und_scheitert_mit_verwendet()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var pflege = new AnwendungsregisterPflegen(new AnwendungRepository(welt.Verbindung), welt.Lese.Welt.Uhr, Logger.None);
        Task<AnwendungspflegeErgebnis>? entfernen = null;

        var ergebnis = await welt.LegeAnAsync("Login", new Anlagefelder(Herkunft: ["kd:I0007"]), nachDemNachschlag: async () =>
        {
            entfernen = Task.Run(() => pflege.EntfernenAsync(welt.Superadmin, "kd"));
            await Task.WhenAny(entfernen, Task.Delay(TimeSpan.FromSeconds(1)));
        });
        var entfernt = await entfernen!;

        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>());
        Assert.That(entfernt.Fehlercode, Is.EqualTo("anwendung.verwendet"));
        Assert.That(await welt.ZeileAsync(Schnelleingabewelt.Angelegt(ergebnis).Id), Does.EndWith("|kd:I0007"));
    }

    [Test]
    public async Task Wenn_die_Anwendung_vorher_entfernt_wurde_dann_ist_sie_unbekannt_und_nichts_entsteht()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var pflege = new AnwendungsregisterPflegen(new AnwendungRepository(welt.Verbindung), welt.Lese.Welt.Uhr, Logger.None);
        await pflege.EntfernenAsync(welt.Superadmin, "kd");
        var vorher = await welt.StandAsync();

        var ergebnis = await welt.LegeAnAsync("Login", new Anlagefelder(Herkunft: ["kd:I0007"]));

        Assert.That(ergebnis, Is.EqualTo(new Aufgabenanlageergebnis.FeldAbgelehnt(welt.Entwicklung.Id, "herkunft.anwendung-unbekannt")));
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_die_Klasse_zwischen_Nachschlag_und_Schreiben_aus_der_Liste_entfernt_wird_dann_ist_der_Ausgang_gueltig_und_nie_ein_Absturz()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var pflege = new KlassenvorgabePflegen(new KlassenRepository(welt.Verbindung), welt.Lese.Welt.Uhr, Logger.None);

        var ergebnis = await welt.LegeAnAsync("Login", new Anlagefelder(Klasse: "bug"), nachDemNachschlag: () => pflege.EntfernenAsync(welt.Superadmin, "bug"));

        var aufgabe = Schnelleingabewelt.Angelegt(ergebnis);
        Assert.That(await welt.ZeileAsync(aufgabe.Id), Does.Contain("|bug|"), "die Karte behält den Schlüssel, die Klassenzeile besteht");
        Assert.That((await welt.HistorieAsync(aufgabe.Id)).Select(zeile => zeile.Split('|')[0]), Does.Contain("aufgabe.klasse"));
    }

    [Test]
    public async Task Wenn_Felder_gesetzt_werden_dann_tragen_alle_Zeilen_einer_Anlage_denselben_Zeitpunkt()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();

        var ergebnis = await welt.LegeAnAsync("Login", new Anlagefelder("bug", ["ui"], "2026-12-16", ["kd:I0007"]));

        var zeiten = (string)(await Datenbank.LiesWertAsync(welt.Verbindung,
            $"SELECT STRING_AGG(FORMAT(Zeitpunkt, 'O'), ',') FROM dbo.AufgabeEreignis WHERE AufgabeId = '{Schnelleingabewelt.Angelegt(ergebnis).Id}';"))!;
        Assert.That(zeiten.Split(',').Distinct().Count(), Is.EqualTo(1), "alle Zeilen einer Anlage tragen denselben Zeitpunkt");
    }

    private static bool GleicheFelder(AngelegteFelder links, AngelegteFelder rechts) =>
        links.Klasse == rechts.Klasse && links.Faellig == rechts.Faellig && links.Labels.SequenceEqual(rechts.Labels) && links.Herkunft.SequenceEqual(rechts.Herkunft);
}
