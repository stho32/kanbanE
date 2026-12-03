using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00045 K1–K4 über den API-Treiber gegen das echte Programm (B0514, B0518, B0519); Zeilen der Angriffsmatrix I0101 im Namen.
[TestFixture]
[Category("Akzeptanz")]
public sealed class FelderAendernTests
{
    private const string MarkeTitel = "Marke-Titel-101";
    private const string MarkeLabel = "Marke-Label-101";

    [Test]
    public async Task K1_H2_Wenn_mi_vier_Felder_mit_Stand_1_setzt_dann_Stand_2_vier_Historienzeilen_und_je_Board_eine_Meldung_ohne_Inhalt()
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        var vier = new { titel = "Login absichern", klasse = "bug", labels = new[] { " ui ", "UI", "Team Web" }, faellig = "2026-12-24", version = 1 };
        Apiantwort? gespeichert = null;
        Stromrahmen? beiEntwicklung = null;
        Stromrahmen? beiPersonal = null;

        await fall.LiesStromAsync(mi, "entwicklung", async liesEntwicklung =>
        {
            await fall.LiesStromAsync(fall.Superadmin, "personal", async liesPersonal =>
            {
                gespeichert = await fall.WennFelderGesendetWerdenAsync(mi, fall.Login, vier);
                beiEntwicklung = await liesEntwicklung();
                beiPersonal = await liesPersonal();
            });
        });

        var aufgabe = AufgabeLesen.DannStehenDieFelder(gespeichert!, "Login absichern", "bug", ["ui", "Team Web"], "2026-12-24", 2);
        Assert.That(aufgabe.GetProperty("klasse").GetRawText(), Is.EqualTo("""{"schluessel":"bug","bezeichnung":"Fehler","farbe":"red"}"""));
        var bug = await fall.KlasseIdAsync("bug");
        var miId = await fall.BenutzerIdAsync("mi");
        Assert.That((await fall.FelderhistorieVonAsync(fall.Login)).Split('~'), Has.Length.EqualTo(4));
        Assert.That(await fall.FelderhistorieVonAsync(fall.Login), Does.Match(
            $@"^aufgabe\.titel\|Login reparieren\|Login absichern\|{miId}\|\d+\|mi~aufgabe\.klasse\|<null>\|{{""klasseId"":{bug}}}\|{miId}\|\d+\|mi~"
            + $@"aufgabe\.labels\|\[\]\|\[""ui"",""Team Web""\]\|{miId}\|\d+\|mi~aufgabe\.faellig\|<null>\|2026-12-24\|{miId}\|\d+\|mi$"));
        foreach (var rahmen in new[] { beiEntwicklung, beiPersonal })
        {
            Assert.That(rahmen?.Art, Is.EqualTo("aufgabe.geaendert"));
            Assert.That(rahmen!.Daten, Does.Not.Contain("Login").And.Not.Contain("ui").And.Not.Contain("2026-12-24"), "nur die Kennung");
        }

        var nochmal = await fall.WennFelderGesendetWerdenAsync(mi, fall.Login, vier with { version = 2 });
        var entfernt = await fall.WennFelderGesendetWerdenAsync(mi, fall.Login, new { klasse = (string?)null, labels = (string[]?)null, faellig = (string?)null, version = 2 });

        AufgabeLesen.DannStehenDieFelder(nochmal, "Login absichern", "bug", ["ui", "Team Web"], "2026-12-24", 2);
        AufgabeLesen.DannStehenDieFelder(entfernt, "Login absichern", null, [], null, 3);
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Is.EqualTo("3|Login absichern|<keine>|<keine>|<keine>|7"), "vier plus drei Zeilen");
    }

    [Test]
    public async Task K2_C1_C2_C4_C5_Wenn_ein_Feld_ungueltig_falsch_typisiert_doppelt_oder_unbekannt_ist_dann_400_mit_seinem_Code_und_nichts_geschrieben()
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        var faelle = new (string Koerper, string Code)[]
        {
            ("""{"titel":""}""", "titel.ungueltig"), ("""{"titel":"   "}""", "titel.ungueltig"),
            ($$"""{"titel":"{{new string('a', 201)}}"}""", "titel.ungueltig"), ("""{"titel":null}""", "titel.ungueltig"),
            ("""{"titel":5}""", "titel.ungueltig"), ("""{"titel":true}""", "titel.ungueltig"), ("""{"titel":[]}""", "titel.ungueltig"),
            ("""{"titel":{}}""", "titel.ungueltig"), ("""{"titel":"\ud83d"}""", "anfrage.ungueltig"), ("""{"titel":"a\ude00"}""", "anfrage.ungueltig"),
            ("""{"klasse":7}""", "klasse.unbekannt"), ("""{"klasse":true}""", "klasse.unbekannt"), ("""{"klasse":["bug"]}""", "klasse.unbekannt"),
            ("""{"klasse":{}}""", "klasse.unbekannt"), ("""{"klasse":"\ud83d"}""", "anfrage.ungueltig"),
            ($"{{\"labels\":[{string.Join(',', Enumerable.Range(1, 21).Select(nummer => $"\"l{nummer}\""))}]}}", "labels.ungueltig"),
            ($$"""{"labels":["{{new string('a', 51)}}"]}""", "labels.ungueltig"), ("""{"labels":["a\nb"]}""", "labels.ungueltig"),
            ("""{"labels":"ui"}""", "labels.ungueltig"), ("""{"labels":5}""", "labels.ungueltig"), ("""{"labels":{}}""", "labels.ungueltig"),
            ("""{"labels":["ui",3]}""", "labels.ungueltig"), ("""{"labels":["ui",null]}""", "labels.ungueltig"),
            ("""{"labels":[["ui"]]}""", "labels.ungueltig"), ("""{"labels":[{}]}""", "labels.ungueltig"), ("""{"labels":[""]}""", "labels.ungueltig"),
            ("""{"labels":["\ud83d"]}""", "anfrage.ungueltig"),
            ("""{"faellig":"24.12.2026"}""", "faellig.ungueltig"), ("""{"faellig":"2026-02-30"}""", "faellig.ungueltig"),
            ("""{"faellig":"2026-12-24T10:00"}""", "faellig.ungueltig"), ("""{"faellig":20261224}""", "faellig.ungueltig"),
            ("""{"faellig":true}""", "faellig.ungueltig"), ("""{"faellig":[]}""", "faellig.ungueltig"), ("""{"faellig":{}}""", "faellig.ungueltig"),
            ("""{"faellig":"2026-12-2\ud83d"}""", "anfrage.ungueltig"),
            ("""{"nummer":5}""", "anfrage.ungueltig"), ("""{"titel":"a","titel":"b"}""", "anfrage.ungueltig"),
            ("""{"klasse":"bug","klasse":"feature"}""", "anfrage.ungueltig"), ("""{"labels":[],"labels":[]}""", "anfrage.ungueltig"),
            ("""{"faellig":null,"faellig":null}""", "anfrage.ungueltig"), ("""{"Titel":"a"}""", "anfrage.ungueltig"),
            ("""{"LABELS":[]}""", "anfrage.ungueltig"), ("""{"Faellig":"2026-12-24"}""", "anfrage.ungueltig"),
            ("""{"fällig":"2026-12-24"}""", "anfrage.ungueltig"), ("""{"faellig ":"2026-12-24"}""", "anfrage.ungueltig"),
            ("""{"titel\u0000":"a"}""", "anfrage.ungueltig"), ("""{"klasse":"bug","Klasse":"feature"}""", "anfrage.ungueltig"),
            ("""{"klasseId":1}""", "anfrage.ungueltig"), ("""{"spalte":1}""", "anfrage.ungueltig"), ("""{"boards":[]}""", "anfrage.ungueltig"),
            ("""{"version":"1"}""", "version.ungueltig"),
            ("""{"titel":"Neu","labels":["ui"],"faellig":"24.12.2026","version":1}""", "faellig.ungueltig"),
            ("""{"titel":"Neu","klasse":"xyz"}""", "klasse.unbekannt"), ("""{"titel":"Neu","beschreibung":5}""", "beschreibung.ungueltig")
        };

        foreach (var (koerper, code) in faelle)
        {
            var antwort = await fall.WennRohGesendetWirdAsync(mi, fall.Login, koerper);
            Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((400, $"{{\"fehler\":\"{code}\"}}")), koerper);
        }

        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Is.EqualTo("1|Login reparieren|<keine>|<keine>|<keine>|0"));
        var grenzen = await fall.WennFelderGesendetWerdenAsync(mi, fall.Login, new
        {
            titel = string.Concat(Enumerable.Repeat("😀", 200)),
            labels = Enumerable.Range(1, 19).Select(nummer => $"l{nummer}").Append(string.Concat(Enumerable.Repeat("😀", 50))).ToArray(),
            faellig = "2024-02-29",
            version = 1
        });
        Assert.That(grenzen.Status, Is.EqualTo(200), "Positivkontrolle: Grenzen auf beiden Seiten");
    }

    [Test]
    public async Task K3_Wenn_der_Superadmin_bug_aus_der_Vorgabe_entfernt_dann_behaelt_die_Aufgabe_bug_ohne_Farbe_und_eine_andere_bekommt_es_nicht()
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        var vorgabeVorher = (await fall.ListeDerKlassenAsync()).Inhalt;
        Assert.That((await fall.WennFelderGesendetWerdenAsync(mi, fall.Login, new { klasse = "bug" })).Status, Is.EqualTo(200));
        await fall.GegebenDerSuperadminEntferntDieKlasseAsync("bug");

        var gelesen = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Login.ToString()));
        var titelMitAlterKlasse = await fall.WennFelderGesendetWerdenAsync(mi, fall.Login, new { titel = "Neu", klasse = "bug" });
        var anDerZweiten = await fall.WennFelderGesendetWerdenAsync(mi, fall.Rechnung, new { klasse = "bug" });
        var xyz = await fall.WennFelderGesendetWerdenAsync(mi, fall.Rechnung, new { klasse = "xyz" });
        var gross = await fall.WennFelderGesendetWerdenAsync(mi, fall.Rechnung, new { klasse = "BUG" });
        await fall.GegebenDerSuperadminLegtDieKlasseWiederAnAsync("bug", "Fehler", "red");
        var wieder = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Login.ToString()));

        Assert.That(gelesen.GetProperty("klasse").GetRawText(), Is.EqualTo("""{"schluessel":"bug"}"""), "ohne Bezeichnung und Farbe");
        Assert.That(gelesen.GetProperty("klassen").EnumerateArray().Select(klasse => klasse.GetProperty("schluessel").GetString()), Is.EqualTo(new[] { "feature" }));
        AufgabeLesen.DannStehenDieFelder(titelMitAlterKlasse, "Neu", "bug", [], null, 3);
        foreach (var abgewiesen in new[] { anDerZweiten, xyz, gross })
        {
            AufgabeLesen.DannWurdeAbgewiesen(abgewiesen, 400, "klasse.unbekannt");
        }

        Assert.That(await fall.FelderbestandVonAsync(fall.Rechnung), Is.EqualTo("1|Rechnung prüfen|<keine>|<keine>|<keine>|0"));
        Assert.That(wieder.GetProperty("klasse").GetRawText(), Is.EqualTo("""{"schluessel":"bug","bezeichnung":"Fehler","farbe":"red"}"""));
        Assert.That(wieder.GetProperty("version").GetInt32(), Is.EqualTo(3), "#1 wurde durch das Wiederanlegen nicht geändert");
        Assert.That(vorgabeVorher, Does.Contain("\"bug\"").And.Contain("\"feature\""));
    }

    [Test]
    public async Task K4_B1_B2_H3_Wenn_jb_mi_an_fremder_oder_unbekannter_Aufgabe_oder_zwei_mit_demselben_Stand_aendern_dann_403_gleiche_404_409_und_kein_Inhalt_im_Protokoll()
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var unbekannt = Guid.NewGuid();

        var vonJb = await fall.WennFelderGesendetWerdenAsync(jb, fall.Login, new { titel = "Von jb" });
        var vonJbKlasse = await fall.WennFelderGesendetWerdenAsync(jb, fall.Login, new { klasse = "xyz" });
        var koerper = new object[] { new { titel = "x" }, new { klasse = "bug" }, new { klasse = "xyz" }, new { labels = new[] { "a" } },
            new { faellig = "2026-12-24" }, new { klasse = "bug", version = 99 }, new { titel = "Gehalt prüfen" } };
        foreach (var anfrage in koerper)
        {
            var gehalt = await fall.WennFelderGesendetWerdenAsync(mi, fall.Gehalt, anfrage);
            var fremd = await fall.WennFelderGesendetWerdenAsync(mi, unbekannt, anfrage);
            AufgabeLesen.DannWurdeAbgewiesen(gehalt, 404, "aufgabe.nicht-gefunden");
            Assert.That(AufgabeLesen.Koerper(gehalt), Is.EqualTo(AufgabeLesen.Koerper(fremd)), JsonSerializer.Serialize(anfrage));
            Assert.That(AufgabeLesen.VergleichbareKopfzeilen(gehalt), Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(fremd)));
        }

        var vomSuperadmin = await fall.WennFelderGesendetWerdenAsync(fall.Superadmin, fall.Gehalt, new { titel = "Gehalt prüfen 2026" });
        var erster = await fall.WennFelderGesendetWerdenAsync(mi, fall.Login, new { titel = MarkeTitel, labels = new[] { MarkeLabel }, faellig = "1999-09-09", version = 1 });
        var zweiter = await fall.WennFelderGesendetWerdenAsync(mi, fall.Login, new { titel = "Zweiter", version = 1 });
        var ohneStand = await fall.WennFelderGesendetWerdenAsync(mi, fall.Login, new { titel = "Ohne Stand" });

        AufgabeLesen.DannWurdeAbgewiesen(vonJb, 403, "recht.fehlt");
        AufgabeLesen.DannWurdeAbgewiesen(vonJbKlasse, 403, "recht.fehlt");
        Assert.That(vomSuperadmin.Status, Is.EqualTo(200));
        Assert.That(erster.Inhalt, Does.Contain(MarkeTitel).And.Contain(MarkeLabel), "Positivkontrolle: die Marke steht im gesendeten Wert");
        AufgabeLesen.DannWurdeAbgewiesen(zweiter, 409, "aufgabe.veraltet");
        AufgabeLesen.DannStehenDieFelder(ohneStand, "Ohne Stand", null, [MarkeLabel], "1999-09-09", 3);
        var zeilen = await fall.AenderungszeilenAsync(3);
        var markenzeile = zeilen.First(zeile => zeile.Ereignis == "aufgabe.geaendert" && zeile.Roh.Contains("\"version\":2", StringComparison.Ordinal)
            && zeile.Roh.Contains(fall.Login.ToString(), StringComparison.Ordinal));
        Assert.That(markenzeile.Roh, Does.Contain("\"feld\":\"titel,labels,faellig\"").And.Contain("\"titellaenge\":15").And.Contain("\"labelsanzahl\":1")
            .And.Contain("\"labelslaenge\":15"));
        Assert.That(fall.GanzesProtokoll().Where(zeile => zeile.Contains("Marke-Ti", StringComparison.Ordinal) || zeile.Contains("Marke-La", StringComparison.Ordinal)
            || zeile.Contains("1999-09-09", StringComparison.Ordinal)), Is.Empty, "nie Titel, Label oder Fälligkeit im Protokoll");
    }

    [Test]
    public async Task SP1_SP2_SP6_Wenn_mi_ueber_bewegen_eine_fremde_Spalte_oder_Aufgabe_nennt_dann_abgewiesen_und_bewegen_aendert_den_Stand_nicht()
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        var zuErledigen = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        Assert.That((await fall.WennFelderGesendetWerdenAsync(mi, fall.Login, new { titel = "Eins", version = 1 })).Status, Is.EqualTo(200));

        var fremdeSpalte = await fall.WennBewegtWirdAsync(mi, "entwicklung", fall.Login.ToString(), fall.SpalteInArbeitVonPersonal);
        var fremdeAufgabe = await fall.WennBewegtWirdAsync(mi, "entwicklung", fall.Gehalt.ToString(), zuErledigen);
        var unbekannteAufgabe = await fall.WennBewegtWirdAsync(mi, "entwicklung", Guid.NewGuid().ToString(), zuErledigen);
        var bewegt = await fall.WennBewegtWirdAsync(mi, "entwicklung", fall.Login.ToString(), zuErledigen);
        var mitStand2 = await fall.WennFelderGesendetWerdenAsync(mi, fall.Login, new { titel = "Zwei", version = 2 });

        AufgabeAnlegen.DannWurdeAbgewiesen(fremdeSpalte, 400, "spalte.ungueltig");
        AufgabeAnlegen.DannWurdeAbgewiesen(fremdeAufgabe, 404, "aufgabe.nicht-gefunden");
        Assert.That(AufgabeLesen.Koerper(fremdeAufgabe), Is.EqualTo(AufgabeLesen.Koerper(unbekannteAufgabe)));
        Assert.That(bewegt.Status, Is.EqualTo(200), bewegt.Inhalt);
        AufgabeLesen.DannStehenDieFelder(mitStand2, "Zwei", null, [], null, 3);
    }

    private static async Task<AufgabeLesen> GegebenAsync()
    {
        var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        try
        {
            await fall.GegebenLoginLiegtAuchAufPersonalAsync();
            await fall.GegebenDieVorgabeBugUndFeatureAsync();
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }
}
