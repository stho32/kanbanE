using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture, Category("Akzeptanz"), Category("Browser")]
public sealed class KartenmetadatenImBrowserTests
{
    [TestCase("red", 320, false, "Pacific/Honolulu")]
    [TestCase("#b04a8c", 360, true, "Pacific/Kiritimati")]
    [TestCase("red", 360, true, "Pacific/Honolulu")]
    [TestCase("#b04a8c", 320, false, "Pacific/Kiritimati")]
    public async Task Wenn_mi_das_Board_ansieht_dann_bleiben_Farben_und_alle_Angaben_lesbar(string farbe, int breite, bool dunkel, string zeitzone)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDerSuperadminLegtDieKlasseWiederAnAsync("bug", "Fehler", farbe);
        await fall.GegebenDerSuperadminLegtDieKlasseWiederAnAsync("feature", "Funktion", "blue");
        await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
        var labels = Enumerable.Range(0, 20).Select(nummer => $"{nummer:00}{new string('x', 48)}").ToArray();
        labels[0] = """<img src=x onerror="window.__x=1">""".PadRight(50, 'x');
        var lang = new string('v', 100);
        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { klasse = "bug", labels, faellig = "2026-01-05" });
        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Rechnung, new { klasse = "feature" });
        await fall.GegebenDerSuperadminEntferntDieKlasseAsync("feature");
        await fall.GegebenDieHerkuenfteAsync(fall.Login, "kd", ["I0007", "R00014", lang]);
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:" + Uri.EscapeDataString("<b>x</b>"));
        var neutral = await fall.GegebenEineAufgabeAsync("Neutral");
        await fall.GegebenDasSignalAsync("fragen", "Ich habe Fragen", "violet");
        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "fragen");
        await using var seite = dunkel
            ? await fall.GegebenMiImDunklenBrowserAsync(AufgabeLesen.Brett)
            : await fall.GegebenMiImBrowserAsync();
        var board = seite.Boardsicht;
        await board.StellKartengroesseEinAsync(breite);
        await board.StelleZeitzoneEinAsync(zeitzone);
        await seite.LadeNeuAsync();

        await board.KlasseIstAsync(fall.Login, "Fehler", bekannt: true);
        await board.KlasseIstAsync(fall.Rechnung, "feature", bekannt: false);
        await board.KlasseFehltAsync(neutral);
        Assert.That(await board.KartenfarbenAsync(fall.Rechnung), Is.EqualTo(await board.KartenfarbenAsync(neutral)));
        await board.KeineMetadatenzeileAsync(neutral);
        await board.ZeigtZeilenfolgeAsync(fall.Login);
        var mitSignal = await board.KartenfarbenAsync(fall.Login);
        Assert.That(mitSignal[0], Is.Not.EqualTo((await board.KartenfarbenAsync(neutral))[0]));
        await board.ZeigtMetadatenAsync(fall.Login, labels, "05.01.2026", ["kd:<b>x</b>", "kd:I0007", "kd:R00014", $"kd:{lang}"]);
        await board.KartePasstAsync(fall.Login);
        await using var admin = await fall.GegebenDerSuperadminImBrowserAsync(AufgabeLesen.Brett);
        await admin.Klassen.OeffneUeberKontoAsync();
        Assert.That(mitSignal, Is.EqualTo(await admin.Klassen.VorschaufarbenAsync("Fehler", dunkel)));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_mi_das_Board_ansieht_dann_erreichen_Nummer_Titel_Faelligkeit_und_Herkunft_auf_jedem_Klassengrund_4_5_zu_1(bool dunkel)
    {
        string[] palette =
        [
            "yellow", "amber", "orange", "red", "rose", "pink", "magenta", "violet", "indigo", "blue", "sky", "cyan", "teal", "green", "lime", "grey",
            "#000000", "#ffffff", "#b04a8c"
        ];
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
        var karten = new Dictionary<string, Guid>();
        for (var index = 0; index < palette.Length; index++)
        {
            var schluessel = $"k{index:00}";
            await fall.GegebenDerSuperadminLegtDieKlasseWiederAnAsync(schluessel, $"Klasse {index}", palette[index]);
            var aufgabe = await fall.GegebenEineAufgabeAsync($"Karte {index}");
            await fall.WennDerSuperadminDieFelderSetztAsync(aufgabe, new { klasse = schluessel, faellig = "2026-01-05" });
            await fall.GegebenDieHerkuenfteAsync(aufgabe, "kd", ["I0007"]);
            karten[palette[index]] = aufgabe;
        }

        await using var seite = dunkel
            ? await fall.GegebenMiImDunklenBrowserAsync(AufgabeLesen.Brett)
            : await fall.GegebenMiImBrowserAsync();

        foreach (var (farbe, aufgabe) in karten)
        {
            var kontraste = await seite.Boardsicht.TextkontrasteAsync(aufgabe);
            foreach (var (text, verhaeltnis) in kontraste)
            {
                Assert.That(verhaeltnis, Is.GreaterThanOrEqualTo(4.5), $"{text} auf {farbe} im {(dunkel ? "dunklen" : "hellen")} Thema");
            }
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_ein_Bildschirmleser_die_Linkliste_liest_dann_nennt_der_Kartenlink_Nummer_Titel_und_Klasse(bool dunkel)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDerSuperadminLegtDieKlasseWiederAnAsync("bug", "Fehler", "red");
        await fall.GegebenDerSuperadminLegtDieKlasseWiederAnAsync("feature", "Funktion", "blue");
        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { klasse = "bug" });
        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Rechnung, new { klasse = "feature" });
        await fall.GegebenDerSuperadminEntferntDieKlasseAsync("feature");
        var neutral = await fall.GegebenEineAufgabeAsync("Neutral");

        await using var seite = dunkel
            ? await fall.GegebenMiImDunklenBrowserAsync(AufgabeLesen.Brett)
            : await fall.GegebenMiImBrowserAsync();

        var board = seite.Boardsicht;
        await board.KartenlinkHeisstAsync(fall.Login, "#1 Login reparieren, Klasse: Fehler");
        await board.KartenlinkHeisstAsync(fall.Rechnung, "#2 Rechnung prüfen, Klasse: feature");
        await board.KartenlinkHeisstAsync(neutral, "#3 Neutral");
    }

    [Test]
    public async Task Wenn_mi_Felder_speichert_dann_liest_die_Karte_je_Erfolg_einmal_nach_und_behaelt_den_Fokus()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieVorgabeBugUndFeatureAsync();
        await using var seite = await fall.GegebenMiImBrowserOhneStromAsync();
        var board = seite.Boardsicht;
        var lesungen = board.ZaehleSpaltenlesungen();
        var boardlesungen = seite.Leseanfragen;
        await board.OeffneKarteAsync(fall.Login);
        var felder = seite.Felder;
        await felder.VerzoegereDasSpeichernAsync(2000);

        await felder.WaehleAsync("klasse", "Fehler");
        await board.KlasseIstAsync(fall.Login, "Fehler", bekannt: true, hinterDemFenster: true);
        await felder.SchreibeLabelsAsync("ui");
        await felder.DrueckeAsync("Enter");
        await felder.ZeigtStatusAsync("labels", "Labels gespeichert.");
        await felder.SchreibeDatumAsync("24.12.2026");
        await felder.DrueckeAsync("Enter");
        await board.ZeigtMetadatenAsync(fall.Login, ["ui"], "24.12.2026", []);
        await felder.BeantworteDasSpeichernMitAsync(400, """{"fehler":"klasse.unbekannt"}""");
        await felder.WaehleAsync("klasse", "Funktion");
        await felder.ZeigtMeldungAsync("klasse", "Diese Klasse ist nicht mehr wählbar. Wähle eine andere Klasse.");
        await felder.DrueckeAsync("Escape");
        Assert.That(lesungen(), Is.EqualTo(3), "Abweisung liest nicht nach");
        await felder.HebeUmleitungenAufAsync();

        var spaltenlesung = await board.HalteDieNaechsteSpaltenlesungAnAsync();
        try
        {
            await felder.WaehleAsync("klasse", "Keine Klasse");
            await spaltenlesung.Angefragt.WaitAsync(TimeSpan.FromSeconds(10));
            await seite.Aufgabenfenster.KlickeSchliessenAsync();
            await board.KartenlinkHatFokusAsync(fall.Login);
        }
        finally
        {
            spaltenlesung.Freigeben();
        }

        await board.KlasseFehltAsync(fall.Login);
        await board.KartenlinkHatFokusAsync(fall.Login);
        Assert.That(lesungen(), Is.EqualTo(4));
        Assert.That(seite.Leseanfragen, Is.EqualTo(boardlesungen));
    }

    [Test]
    public async Task Wenn_mi_Herkunft_entfernt_wiederherstellt_und_hinzufuegt_dann_zieht_die_Karte_jeweils_nach()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
        await fall.GegebenDieAnwendungAsync("gw", "gitreviewA");
        await fall.GegebenDieHerkuenfteAsync(fall.Login, "kd", ["I0007", "R00014"]);
        await using var seite = await fall.GegebenMiImBrowserOhneStromAsync(AufgabeLesen.Fensteradresse(fall.Login));
        var board = seite.Boardsicht;
        var lesungen = board.ZaehleSpaltenlesungen();
        var herkunft = seite.Herkunft;
        await herkunft.VerzoegereAsync(2000);

        await board.ZeigtHerkunftAsync(fall.Login, ["kd:I0007", "kd:R00014"]);
        await herkunft.KlickeEntfernenAsync("kd:I0007");
        await board.ZeigtHerkunftAsync(fall.Login, ["kd:R00014"]);
        await herkunft.KlickeRueckgaengigAsync();
        await board.ZeigtHerkunftAsync(fall.Login, ["kd:I0007", "kd:R00014"]);
        await herkunft.WaehleHinzufuegenAsync();
        await herkunft.WaehleAnwendungAsync("gw");
        await herkunft.TippeUndDrueckeEnterAsync("9");
        await board.ZeigtHerkunftAsync(fall.Login, ["gw:9", "kd:I0007", "kd:R00014"]);

        await herkunft.VerweisIstLeerUndFokussiertAsync();
        Assert.That(lesungen(), Is.EqualTo(3));
    }

    [TestCase("klasse")]
    [TestCase("labels")]
    public async Task Wenn_ein_Feld_mit_409_abgewiesen_wird_dann_liest_die_Karte_nicht_nach(string feld)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieVorgabeBugUndFeatureAsync();
        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { klasse = "bug" });
        // Der fremde Schreiber stellt den Konflikt her. Hier zählt nur die Reaktion auf die eigene 409-Antwort.
        await using var seite = await fall.GegebenMiImBrowserOhneStromAsync();
        var board = seite.Boardsicht;
        var ablauf = board.ProtokolliereAenderungenUndSpaltenlesungen();
        await board.OeffneKarteAsync(fall.Login);
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        if (feld == "klasse")
        {
            await felder.BeantworteDieErsteAenderungMit409NachAsync(() => fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { klasse = "feature" }));
            await felder.WaehleAsync("klasse", "Keine Klasse");
            await felder.ZeigtMeldungMitAsync("klasse", "Die Klasse wurde inzwischen geändert.");
        }
        else
        {
            await felder.BeantworteDieErsteAenderungMit409NachAsync(() => fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { labels = new[] { "fremd" } }));
            await felder.SchreibeLabelsAsync("ui");
            await felder.DrueckeAsync("Enter");
            await felder.ZeigtMeldungMitAsync("labels", "Die Labels wurden inzwischen geändert.");
        }

        await seite.WarteEinenZeichenschrittAsync();
        Assert.That(ablauf(), Is.EqualTo(new[] { "PATCH 409" }), "die Abweisung liest die Spalte nicht nach");
    }

    [TestCase("klasse")]
    [TestCase("labels")]
    public async Task Wenn_ein_Feld_mit_409_und_stillem_Retry_gespeichert_wird_dann_liest_die_Karte_genau_einmal_nach_dem_200_nach(string feld)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieVorgabeBugUndFeatureAsync();
        await using var seite = await fall.GegebenMiImBrowserOhneStromAsync();
        var board = seite.Boardsicht;
        var ablauf = board.ProtokolliereAenderungenUndSpaltenlesungen();
        await board.OeffneKarteAsync(fall.Login);
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        await felder.BeantworteDieErsteAenderungMit409NachAsync(() => fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { faellig = "2026-03-03" }));
        if (feld == "klasse")
        {
            await felder.WaehleAsync("klasse", "Fehler");
            await board.KlasseIstAsync(fall.Login, "Fehler", bekannt: true, hinterDemFenster: true);
        }
        else
        {
            await felder.SchreibeLabelsAsync("ui");
            await felder.DrueckeAsync("Enter");
            await board.ZeigtMetadatenAsync(fall.Login, ["ui"], "03.03.2026", []);
        }

        await seite.WarteEinenZeichenschrittAsync();
        Assert.That(ablauf(), Is.EqualTo(new[] { "PATCH 409", "PATCH 200", "SPALTE" }), "eine Spaltenlesung, erst nach dem 200");
    }

    [TestCase("hinzufuegen", 400, "{\"fehler\":\"herkunft.ungueltig\"}")]
    [TestCase("hinzufuegen", 403, "{\"fehler\":\"recht.fehlt\"}")]
    [TestCase("hinzufuegen", 404, "{\"fehler\":\"aufgabe.nicht-gefunden\"}")]
    [TestCase("entfernen", 403, "{\"fehler\":\"recht.fehlt\"}")]
    [TestCase("entfernen", 404, "{\"fehler\":\"aufgabe.nicht-gefunden\"}")]
    public async Task Wenn_die_Herkunftsaenderung_abgewiesen_wird_dann_liest_die_Karte_nicht_nach(string art, int status, string koerper)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
        await fall.GegebenDieHerkuenfteAsync(fall.Login, "kd", ["I0007"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login));
        var board = seite.Boardsicht;
        var lesungen = board.ZaehleSpaltenlesungen();
        var herkunft = seite.Herkunft;
        await herkunft.ZeigtAsync("kd:I0007");
        await herkunft.BeantworteAsync(art == "hinzufuegen" ? "PUT" : "DELETE", status, koerper);
        var nachgelesen = board.BeobachteDasNachlesenDerAufgabeAsync(fall.Login);

        if (art == "hinzufuegen")
        {
            await herkunft.WaehleHinzufuegenAsync();
            await herkunft.WaehleAnwendungAsync("kd");
            await herkunft.TippeUndDrueckeEnterAsync("R00014");
        }
        else
        {
            await herkunft.EntferneMitTastaturAsync("kd:I0007");
        }

        if (status == 400)
        {
            await herkunft.VerweisFehlerAsync("Der Verweis braucht 1 bis 100 Zeichen und darf keine Leer-, Steuer- oder Formatzeichen enthalten.");
        }
        else if (status == 403)
        {
            await herkunft.MeldungAsync("Du darfst die Herkunft dieser Aufgabe nicht mehr ändern.");
        }
        else
        {
            await herkunft.MeldungAsync("Die Aufgabe ist nicht mehr verfügbar.");
        }

        if (status != 400)
        {
            await nachgelesen;
        }

        await seite.WarteEinenZeichenschrittAsync();
        Assert.That(lesungen(), Is.Zero, "die Abweisung liest die Spalte nicht nach");
    }

    [Test]
    public async Task Wenn_die_Spaltenantwort_nach_dem_Boardwechsel_ankommt_dann_bleibt_das_andere_Board_unberuehrt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieVorgabeBugUndFeatureAsync();
        var anderes = await fall.GegebenMiHatDasBoardAsync("Zweitboard");
        await fall.GegebenEineAufgabeAsync("Karte im Zweitboard", anderes);
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var board = seite.Boardsicht;
        await board.OeffneKarteAsync(fall.Login);
        await seite.Felder.IstGeladenAsync();
        var lesungenImAnderen = board.ZaehleSpaltenlesungen(anderes);
        var spaltenlesung = await board.HalteDieNaechsteSpaltenlesungAnAsync();

        try
        {
            await seite.Felder.WaehleAsync("klasse", "Fehler");
            await spaltenlesung.Angefragt.WaitAsync(TimeSpan.FromSeconds(10));
            await board.WechsleZurAdresseAsync($"#/board/{anderes}");
            await board.AdresseEndetAufAsync($"/board/{anderes}");
            await board.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "1"), ("Erledigt", "0"));
        }
        finally
        {
            spaltenlesung.Freigeben();
        }

        var davor = await board.SichtUndFokusAsync();
        await seite.WarteEinenZeichenschrittAsync();
        await seite.WarteEinenZeichenschrittAsync();

        Assert.That(await board.SichtUndFokusAsync(), Is.EqualTo(davor), "Karten und Fokus des anderen Boards bleiben");
        Assert.That(davor, Does.Not.Contain("Login reparieren"));
        Assert.That(lesungenImAnderen(), Is.Zero, "aus dem alten Vorgang entsteht keine Lesung für das andere Board");
    }

    [Test]
    public async Task Wenn_die_Herkunftsaenderung_bestaetigt_ist_und_die_Spaltenantwort_haengt_dann_bleiben_Hinweis_Entwurf_und_Fokus()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
        await fall.GegebenDieHerkuenfteAsync(fall.Login, "kd", ["I0007", "R00014"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login));
        var board = seite.Boardsicht;
        var herkunft = seite.Herkunft;
        await herkunft.ZeigtAsync("kd:I0007", "kd:R00014");
        await herkunft.WaehleHinzufuegenAsync();
        await herkunft.WaehleAnwendungAsync("kd");
        await herkunft.TippeAsync("R0 15");
        var spaltenlesung = await board.HalteDieNaechsteSpaltenlesungAnAsync();
        string fokusDavor;

        try
        {
            await herkunft.KlickeEntfernenAsync("kd:I0007");
            await spaltenlesung.Angefragt.WaitAsync(TimeSpan.FromSeconds(10));
            await herkunft.HinweisAsync("Herkunft kd:I0007 entfernt.");
            await herkunft.ZeigtAsync("kd:R00014");
            Assert.That(await herkunft.VerweisAsync(), Is.EqualTo("R0 15"));
            fokusDavor = await seite.Felder.FokusAsync();
        }
        finally
        {
            spaltenlesung.Freigeben();
        }

        await board.ZeigtHerkunftAsync(fall.Login, ["kd:R00014"]);
        await herkunft.HinweisAsync("Herkunft kd:I0007 entfernt.");
        await herkunft.ZeigtAsync("kd:R00014");
        Assert.That(await herkunft.VerweisAsync(), Is.EqualTo("R0 15"), "der Entwurf bleibt");
        Assert.That(await seite.Felder.FokusAsync(), Is.EqualTo(fokusDavor), "der Fokus bleibt");
    }
}
