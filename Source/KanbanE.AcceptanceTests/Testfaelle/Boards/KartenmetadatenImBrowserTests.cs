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

    private static readonly string[] Palette =
    [
        "yellow", "amber", "orange", "red", "rose", "pink", "magenta", "violet", "indigo", "blue", "sky", "cyan", "teal", "green", "lime", "grey",
        "#000000", "#ffffff", "#b04a8c"
    ];

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_mi_das_Board_ansieht_dann_erreichen_Nummer_Titel_Faelligkeit_und_Herkunft_auf_jedem_Klassengrund_4_5_zu_1(bool dunkel)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
        var karten = new Dictionary<string, Guid>();
        for (var index = 0; index < Palette.Length; index++)
        {
            var schluessel = $"k{index:00}";
            await fall.GegebenDerSuperadminLegtDieKlasseWiederAnAsync(schluessel, $"Klasse {index}", Palette[index]);
            var aufgabe = await fall.GegebenEineAufgabeAsync($"Karte {index}");
            await fall.WennDerSuperadminDieFelderSetztAsync(aufgabe, new { klasse = schluessel, faellig = "2026-01-05" });
            await fall.GegebenDieHerkuenfteAsync(aufgabe, "kd", ["I0007"]);
            karten[Palette[index]] = aufgabe;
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
        await using var seite = await fall.GegebenMiImBrowserAsync();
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
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login));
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
}
