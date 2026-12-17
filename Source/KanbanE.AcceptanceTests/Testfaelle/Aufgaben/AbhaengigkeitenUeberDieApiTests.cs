using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// B1793 (R00166 K1, K2, K5, K7, K8, K9; Angriffsmatrix I0109 Z04, Z10–Z14, Z20–Z25, Z40–Z41) über den API-Treiber gegen das echte Programm auf eigener Test-Datenbank. Die Welt aus R00042:
// #1 „Login reparieren“ (nur „Entwicklung“, „In Arbeit“), #2 „Rechnung prüfen“ (auch „Personal“), „Gehalt prüfen“ nur auf „Personal“ (für mi unsichtbar).
[TestFixture]
[Category("Akzeptanz")]
public sealed class AbhaengigkeitenUeberDieApiTests
{
    [Test]
    public async Task K5_K7_Wenn_1_braucht_2_dann_wartet_1_bis_2_in_der_Erledigt_Spalte_liegt_und_2_nennt_1_unter_gebrauchtVon()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var vorher = await fall.KantenAsync();

        var gesetzt = await fall.WennGesetztWirdAsync(mi, AufgabeLesen.Braucht, fall.Login, fall.Rechnung);
        var wiederholt = await fall.WennGesetztWirdAsync(mi, AufgabeLesen.Braucht, fall.Login, fall.Rechnung);
        var nichtVorhanden = await fall.WennEntferntWirdAsync(mi, AufgabeLesen.Verwandt, fall.Login, fall.Rechnung);

        var braucht = AufgabeLesen.Abhaengigkeiten(gesetzt);
        Assert.That(AufgabeLesen.Eintraege(braucht, "braucht"), Is.EqualTo(new[] { $"{fall.Rechnung:D}|Rechnung prüfen|true" }), "#1 wartet auf #2, solange #2 offen ist");
        Assert.That(wiederholt.Status, Is.EqualTo(200));
        Assert.That(nichtVorhanden.Status, Is.EqualTo(200));
        Assert.That(await fall.KantenAsync(), Is.EqualTo(vorher + 1));
        Assert.That(await fall.KantenhistorieAsync(), Is.EqualTo(1), "die Wiederholung und das Entfernen einer nicht bestehenden Kante schreiben keine Zeile");
        var rueckseite = AufgabeLesen.Abhaengigkeiten(await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString()));
        Assert.That(AufgabeLesen.Eintraege(rueckseite, "gebrauchtVon"), Is.EqualTo(new[] { $"{fall.Login:D}|Login reparieren|true" }));

        await fall.WennDieAufgabeInDieSpalteKommtAsync(fall.Rechnung, "Erledigt");
        var personalErledigt = AufgabeLesen.Abhaengigkeiten(await fall.WennGelesenWirdAsync(mi, fall.Login.ToString()));
        Assert.That(AufgabeLesen.Eintraege(personalErledigt, "braucht"), Is.EqualTo(new[] { $"{fall.Rechnung:D}|Rechnung prüfen|true" }),
            "#2 liegt auf „Personal“ noch in „In Arbeit“: nicht erledigt, #1 wartet weiter (K6)");
    }

    [Test]
    public async Task K1_K2_Z04_Z40_Z41_Wenn_ein_Kreis_oder_Selbstbezug_entstuende_dann_nur_der_Code_und_nichts_geaendert()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var drei = await fall.GegebenDieAufgabeAufEntwicklungInAsync("Drei", "Zu erledigen");
        await fall.GegebenBrauchtAsync(fall.Login, fall.Rechnung);
        await fall.GegebenBrauchtAsync(fall.Rechnung, drei);
        var vorher = await fall.KantenAsync();

        var kreis = await fall.WennGesetztWirdAsync(mi, AufgabeLesen.Braucht, drei, fall.Login);
        var selbst = await fall.WennGesetztWirdAsync(mi, AufgabeLesen.Braucht, fall.Login, fall.Login);
        var selbstVerwandt = await fall.WennGesetztWirdAsync(mi, AufgabeLesen.Verwandt, fall.Login, fall.Login);
        var selbstGross = await fall.WennRohKanteGesendetWirdAsync(mi, HttpMethod.Put, $"/api/aufgaben/{fall.Login.ToString("D").ToUpperInvariant()}/braucht/{fall.Login:D}");
        var selbstEntfernen = await fall.WennEntferntWirdAsync(mi, AufgabeLesen.Braucht, fall.Login, fall.Login);

        AufgabeLesen.DannLiefertDieAntwortNurDenCode(kreis, 409, "abhaengigkeit.kreis");
        foreach (var antwort in new[] { selbst, selbstVerwandt, selbstGross, selbstEntfernen })
        {
            AufgabeLesen.DannLiefertDieAntwortNurDenCode(antwort, 400, "abhaengigkeit.selbst");
        }

        Assert.That(await fall.KantenAsync(), Is.EqualTo(vorher), "nichts geändert");
        Assert.That(await fall.KantenhistorieAsync(), Is.EqualTo(2), "nur die zwei Zeilen der gültigen Kanten");
        Assert.That(selbst.Kopfzeilen, Has.None.StartWith("Retry-After").IgnoreCase);
    }

    [Test]
    public async Task K2_Wenn_der_Kreis_ueber_ein_unsichtbares_oder_ein_sichtbares_Glied_laeuft_dann_sind_beide_Antworten_byte_gleich()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var eins = await fall.GegebenDieAufgabeAufEntwicklungInAsync("Eins", "Zu erledigen");
        var drei = await fall.GegebenDieAufgabeAufEntwicklungInAsync("Drei", "Zu erledigen");
        await fall.GegebenBrauchtAsync(eins, fall.Rechnung);
        await fall.GegebenBrauchtAsync(fall.Rechnung, drei);
        var sichtbar = await fall.WennGesetztWirdAsync(mi, AufgabeLesen.Braucht, drei, eins);

        var vier = await fall.GegebenDieAufgabeAufEntwicklungInAsync("Vier", "Zu erledigen");
        var sechs = await fall.GegebenDieAufgabeAufEntwicklungInAsync("Sechs", "Zu erledigen");
        await fall.GegebenDasGliedUeberPersonalAsync(vier, sechs);
        var unsichtbar = await fall.WennGesetztWirdAsync(mi, AufgabeLesen.Braucht, vier, sechs);

        Assert.That(sichtbar.Status, Is.EqualTo(409));
        Assert.That((unsichtbar.Status, unsichtbar.Inhalt), Is.EqualTo((sichtbar.Status, sichtbar.Inhalt)), "Status und Körper byte-gleich; kein Titel, keine Nummer, keine Länge");
        Assert.That(AufgabeLesen.VergleichbareKopfzeilen(unsichtbar), Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(sichtbar)));
    }

    [Test]
    public async Task K8_Z10_Z20_Z21_Z22_Wenn_jb_eingeladen_oder_das_Gegenstueck_unsichtbar_ist_dann_403_bzw_byte_gleich_404_ohne_Wirkung()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var key = await fall.GegebenMiHatEinenKeyAsync();
        var vorher = await fall.KantenAsync();
        var unbekannt = Guid.NewGuid();

        var eingeladen = new[]
        {
            await fall.WennGesetztWirdAsync(jb, AufgabeLesen.Braucht, fall.Login, fall.Rechnung), await fall.WennEntferntWirdAsync(jb, AufgabeLesen.Braucht, fall.Login, fall.Rechnung),
            await fall.WennGesetztWirdAsync(jb, AufgabeLesen.Verwandt, fall.Login, fall.Rechnung), await fall.WennEntferntWirdAsync(jb, AufgabeLesen.Verwandt, fall.Login, fall.Rechnung)
        };
        foreach (var antwort in eingeladen)
        {
            AufgabeLesen.DannLiefertDieAntwortNurDenCode(antwort, 403, "recht.fehlt");
        }

        var unsichtbar = await fall.WennGesetztWirdAsync(mi, AufgabeLesen.Braucht, fall.Login, fall.Gehalt);
        var unbekanntes = await fall.WennGesetztWirdAsync(mi, AufgabeLesen.Braucht, fall.Login, unbekannt);
        var mitKeyUnsichtbar = await fall.WennGesetztWirdAsync(null, AufgabeLesen.Braucht, fall.Login, fall.Gehalt, key);
        var wartendeUnsichtbar = await fall.WennGesetztWirdAsync(mi, AufgabeLesen.Braucht, fall.Gehalt, fall.Login);
        var mitKeyGueltig = await fall.WennGesetztWirdAsync(null, AufgabeLesen.Verwandt, fall.Login, fall.Rechnung, key);

        AufgabeLesen.DannLiefertDieAntwortNurDenCode(unsichtbar, 404, "aufgabe.nicht-gefunden");
        Assert.That(unbekanntes.Inhalt, Is.EqualTo(unsichtbar.Inhalt), "unbekannt und unsichtbar byte-gleich");
        Assert.That(AufgabeLesen.VergleichbareKopfzeilen(unbekanntes), Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(unsichtbar)));
        Assert.That((mitKeyUnsichtbar.Status, mitKeyUnsichtbar.Inhalt), Is.EqualTo((unsichtbar.Status, unsichtbar.Inhalt)));
        Assert.That((wartendeUnsichtbar.Status, wartendeUnsichtbar.Inhalt), Is.EqualTo((unsichtbar.Status, unsichtbar.Inhalt)));
        Assert.That(mitKeyGueltig.Status, Is.EqualTo(200), "der Weg gilt auch mit Key");
        Assert.That(await fall.KantenAsync(), Is.EqualTo(vorher + 1), "nur die eine gültige Verwandtschaft");

        var leseantwort = await fall.WennGelesenWirdAsync(mi, fall.Login.ToString());
        Assert.That(leseantwort.Inhalt, Does.Not.Contain("Gehalt").And.Not.Contain(fall.Gehalt.ToString("D")), "die Leseantwort nennt nie Unsichtbares");
    }

    [Test]
    public async Task Z11_Z12_Z13_Z14_Wenn_Form_Koerper_oder_Methode_falsch_sind_dann_wird_vor_jeder_Wirkung_abgewiesen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var vorher = await fall.KantenAsync();

        var ungueltig = await fall.WennRohKanteGesendetWirdAsync(mi, HttpMethod.Put, $"/api/aufgaben/{fall.Login:D}/braucht/kein-guid");
        var ungueltigLinks = await fall.WennRohKanteGesendetWirdAsync(mi, HttpMethod.Put, $"/api/aufgaben/kein-guid/braucht/{fall.Rechnung:D}");
        var mitKoerper = await fall.WennRohKanteGesendetWirdAsync(mi, HttpMethod.Put, $"/api/aufgaben/{fall.Login:D}/braucht/{fall.Rechnung:D}", """{"x":1}""");
        var ohneAnmeldung = await fall.WennGesetztWirdAsync(null, AufgabeLesen.Braucht, fall.Login, fall.Rechnung);
        var falscheMethode = await fall.WennRohKanteGesendetWirdAsync(mi, HttpMethod.Post, $"/api/aufgaben/{fall.Login:D}/braucht/{fall.Rechnung:D}");

        AufgabeLesen.DannLiefertDieAntwortNurDenCode(ungueltig, 400, "aufgabe.ungueltig");
        AufgabeLesen.DannLiefertDieAntwortNurDenCode(ungueltigLinks, 400, "aufgabe.ungueltig");
        Assert.That(mitKoerper.Status, Is.EqualTo(400), mitKoerper.Inhalt);
        Assert.That(ohneAnmeldung.Status, Is.EqualTo(401));
        Assert.That(falscheMethode.Status, Is.AnyOf(404, 405));
        Assert.That(await fall.KantenAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task K9_Wenn_20_Vorgaenger_da_sind_dann_ist_die_21_Kante_409_zu_viele_und_die_20_Wiederholung_nicht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var vorgaenger = new List<Guid>();
        for (var nummer = 1; nummer <= 21; nummer++)
        {
            vorgaenger.Add(await fall.GegebenDieAufgabeAufEntwicklungInAsync($"V{nummer}", "In Arbeit"));
        }

        foreach (var eintrag in vorgaenger.Take(20))
        {
            Assert.That((await fall.WennGesetztWirdAsync(mi, AufgabeLesen.Braucht, fall.Login, eintrag)).Status, Is.EqualTo(200));
        }

        var wiederholt = await fall.WennGesetztWirdAsync(mi, AufgabeLesen.Braucht, fall.Login, vorgaenger[19]);
        var einundzwanzigste = await fall.WennGesetztWirdAsync(mi, AufgabeLesen.Braucht, fall.Login, vorgaenger[20]);

        Assert.That(wiederholt.Status, Is.EqualTo(200));
        AufgabeLesen.DannLiefertDieAntwortNurDenCode(einundzwanzigste, 409, "abhaengigkeit.zu-viele");
        using var leseantwort = JsonDocument.Parse((await fall.WennGelesenWirdAsync(mi, fall.Login.ToString())).Inhalt);
        Assert.That(leseantwort.RootElement.GetProperty("abhaengigkeiten").GetProperty("braucht").GetArrayLength(), Is.EqualTo(20));
    }

    // K11 (Messprobe, ADR-0120 N2 Schreibplatz): ein Fremdhalter hält die Sperre; 150 gleichzeitige gültige PUT gehen hinaus, im Takt werden Board und Aufgabe gelesen. Die Datenbank sieht höchstens eine
    // wartende Sitzung (die eine, die den Platz hält), jede Antwort ist 200, 409 oder 503 mit Retry-After: 1 und nie 500, mindestens 117 sind 503 (150 − 1 Halter − 32 Wartende), alle Lesungen 200.
    // Mutant W20 (kein Schreibplatz): alle 150 gehen an die Sperre, die Messung „höchstens eine wartende Sitzung“ wird rot.
    [Test]
    [CancelAfter(240_000)]
    public async Task K11_Wenn_ein_Fremdhalter_die_Sperre_haelt_und_150_PUT_kommen_dann_wartet_hoechstens_eine_Sitzung_und_der_Rest_bekommt_503_ohne_dass_Lesen_stockt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var kette = new List<Guid> { fall.Login };
        for (var nummer = 1; nummer <= 150; nummer++)
        {
            kette.Add(await fall.GegebenDieAufgabeAufEntwicklungInAsync($"K{nummer}", "Zu erledigen"));
        }

        Apiantwort[] antworten;
        var spitze = 0L;
        var lesungen = new List<int>();
        await using (var halter = await fall.GegebenEinFremdhalterHaeltDieSperreAsync())
        {
            var schreiben = kette.Zip(kette.Skip(1)).Select(paar => fall.WennGesetztWirdAsync(mi, AufgabeLesen.Braucht, paar.First, paar.Second)).ToArray();
            // Gemessen wird höchstens 2,5 s lang, weit unter der Sperrfrist von 5 s: danach gibt der erste Schreiber den Platz ab, und im Wechsel zum nächsten sähe die Datenbank kurz zwei Wartende.
            var messung = System.Diagnostics.Stopwatch.StartNew();
            while (messung.Elapsed < TimeSpan.FromSeconds(2.5))
            {
                lesungen.Add((await fall.WennDasBoardGelesenWirdAsync(mi)).Status);
                lesungen.Add((await fall.WennGelesenWirdAsync(mi, fall.Login.ToString())).Status);
                spitze = Math.Max(spitze, await fall.SperrWartendeAsync());
                await Task.Delay(100);
            }

            await halter.GibFreiAsync();
            antworten = await Task.WhenAll(schreiben);
        }

        Assert.That(spitze, Is.LessThanOrEqualTo(1), "höchstens eine Sitzung der Instanz wartet auf die Sperre — die anderen warten im Schreibplatz ohne Verbindung");
        Assert.That(antworten.Select(antwort => antwort.Status), Is.All.AnyOf(200, 409, 503), "nie 500");
        Assert.That(antworten.Count(antwort => antwort.Status == 503), Is.GreaterThanOrEqualTo(117));
        foreach (var abgewiesen in antworten.Where(antwort => antwort.Status == 503))
        {
            AufgabeLesen.DannLiefertDieAntwortNurDenCode(abgewiesen, 503, "abhaengigkeit.beschaeftigt");
            Assert.That(abgewiesen.Kopfzeilen, Has.Some.StartWith("Retry-After: 1").IgnoreCase);
        }

        Assert.That(lesungen, Is.All.EqualTo(200), "das Lesen stockt nicht, solange geschrieben wird");
    }
}
