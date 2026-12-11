using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00047 K1–K3 über den API-Treiber mit rohem Request-Target gegen das echte Programm (B0538–B0541); Zeilen der Angriffsmatrix I0108 im Namen.
[TestFixture]
[Category("Akzeptanz")]
public sealed class HerkunftAendernTests
{
    private const string Marke = "Marke-Verweis-108";

    [Test]
    public async Task K1_H1_H3_B4_S6_Wenn_mi_setzt_wiederholt_ein_zweites_setzt_entfernt_und_wiederholt_dann_drei_Zeilen_und_je_Board_drei_Meldungen()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        var mi = await fall.MiAsync();
        var antworten = new List<Rohantwort>();
        var beiEntwicklung = new List<Stromrahmen?>();
        var beiPersonal = new List<Stromrahmen?>();

        await fall.LiesStromAsync(mi, "entwicklung", async liesEntwicklung =>
        {
            await fall.LiesStromAsync(fall.Superadmin, "personal", async liesPersonal =>
            {
                antworten.Add(await fall.WennHerkunftGesetztWirdAsync(mi, fall.Rechnung, "kd:I0007"));
                antworten.Add(await fall.WennHerkunftGesetztWirdAsync(mi, fall.Rechnung, "kd:I0007"));
                antworten.Add(await fall.WennHerkunftGesetztWirdAsync(mi, fall.Rechnung, "kd:R00014"));
                antworten.Add(await fall.WennHerkunftEntferntWirdAsync(mi, fall.Rechnung, "kd:I0007"));
                antworten.Add(await fall.WennHerkunftEntferntWirdAsync(mi, fall.Rechnung, "kd:I0007"));
                for (var nummer = 0; nummer < 3; nummer++)
                {
                    beiEntwicklung.Add(await liesEntwicklung());
                    beiPersonal.Add(await liesPersonal());
                }
            });
        });

        AufgabeLesen.DannNenntDieAufgabeDieHerkunft(antworten[0], 2, "kd:I0007");
        AufgabeLesen.DannNenntDieAufgabeDieHerkunft(antworten[1], 2, "kd:I0007");
        AufgabeLesen.DannNenntDieAufgabeDieHerkunft(antworten[2], 3, "kd:I0007", "kd:R00014");
        AufgabeLesen.DannNenntDieAufgabeDieHerkunft(antworten[3], 4, "kd:R00014");
        AufgabeLesen.DannNenntDieAufgabeDieHerkunft(antworten[4], 4, "kd:R00014");
        var gelesen = await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString());
        Assert.That(AufgabeLesen.Text(antworten[4]), Is.EqualTo(gelesen.Inhalt), "die Antwort ist die Leseantwort aus der Sicht von mi, ohne „Personal“ (B4)");
        Assert.That(gelesen.Inhalt, Does.Not.Contain("ersonal"));
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennBeschreibungGespeichertWirdAsync(mi, fall.Rechnung, "x", 3), 409, "aufgabe.veraltet");
        var kd = await fall.AnwendungIdAsync("kd");
        var miId = await fall.BenutzerIdAsync("mi");
        Assert.That(await fall.HerkunftshistorieVonAsync(fall.Rechnung), Does.Match(
            $$"""^\{"anwendungId":{{kd}},"verweis":"I0007"\}\|<null>\|{{miId}}\|\d+\|mi~\{"anwendungId":{{kd}},"verweis":"R00014"\}\|<null>\|{{miId}}\|\d+\|mi~<null>\|\{"anwendungId":{{kd}},"verweis":"I0007"\}\|{{miId}}\|\d+\|mi$"""),
            "drei Zeilen per Primärschlüssel, ohne Kürzel");
        foreach (var rahmen in beiEntwicklung.Concat(beiPersonal))
        {
            Assert.That(rahmen?.Art, Is.EqualTo("aufgabe.geaendert"));
            using var daten = JsonDocument.Parse(rahmen!.Daten);
            Assert.That(AufgabeLesen.Felder(daten.RootElement), Is.EqualTo(new[] { "art", "aufgabe", "board", "id", "zeit" }));
        }

        var zeilen = await fall.HerkunftszeilenAsync(3);
        Assert.That(zeilen.Where(zeile => zeile.Ereignis == "aufgabe.herkunft").Select(zeile => zeile.Roh), Has.Exactly(3).Contains($"\"anwendungid\":{kd}")
            .And.Exactly(2).Contains("\"richtung\":\"gesetzt\"").And.Exactly(1).Contains("\"richtung\":\"entfernt\""));
    }

    [Test]
    public async Task K2_P1_P2_P7_P8_E1_E3_E5_Wenn_das_Element_ungueltig_unbekannt_oder_zu_viel_ist_dann_400_ohne_zu_schreiben_und_Kodiertes_einmal_dekodiert()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        var mi = await fall.MiAsync();
        await fall.GegebenDieHerkuenfteAsync(fall.Rechnung, "kd", Enumerable.Range(1, 20).Select(nummer => $"h{nummer:00}"));
        var hunderteins = new string('a', 101);
        (string Element, string Code)[] abweisungen =
        [
            ("xx:I0007", "herkunft.anwendung-unbekannt"), ("I0007", "herkunft.ungueltig"), (":I0007", "herkunft.ungueltig"),
            ("kd:", "herkunft.ungueltig"), ("kd:I%200007", "herkunft.ungueltig"), ("KD:I0007", "herkunft.ungueltig"),
            ("kd:" + hunderteins, "herkunft.ungueltig"), ("kd:%E2%80%AEI0007", "herkunft.ungueltig"), ("kd:I0007%20", "herkunft.ungueltig"),
            ("kd:%FF", "herkunft.ungueltig"), ("kd:%C0%AF", "herkunft.ungueltig"), ("kd:%ED%A0%BD", "herkunft.ungueltig"), ("kd:%", "herkunft.ungueltig"),
            ("kd:%G1", "herkunft.ungueltig"), ("kd:a%0Ab", "herkunft.ungueltig"), ("kd:a%09b", "herkunft.ungueltig"), ("kd:a%7Fb", "herkunft.ungueltig"),
            ("kd:a%C2%85b", "herkunft.ungueltig"), ("%EF%BD%8B%EF%BD%84:I0007", "herkunft.ungueltig")
        ];

        var abweichungen = new List<string>();
        foreach (var (element, code) in abweisungen)
        {
            foreach (var antwort in new[] { await fall.WennHerkunftGesetztWirdAsync(mi, fall.Login, element), await fall.WennHerkunftEntferntWirdAsync(mi, fall.Login, element) })
            {
                var istRichtig = antwort.Status == 400 && AufgabeLesen.Text(antwort) == $"{{\"fehler\":\"{code}\"}}";
                if (!istRichtig)
                {
                    abweichungen.Add($"{element}: {antwort.Status} {AufgabeLesen.Text(antwort)}");
                }
            }
        }

        var einundzwanzigste = await fall.WennHerkunftGesetztWirdAsync(mi, fall.Rechnung, "kd:h21");

        Assert.That(abweichungen, Is.Empty);
        AufgabeLesen.DannWurdeRohAbgewiesen(einundzwanzigste, 400, "herkunft.zu-viele");
        Assert.That(await fall.HerkunftsbestandVonAsync(fall.Login), Is.EqualTo("1|0|0"), "in jedem Abweisfall bleibt Stand 1 ohne Herkunft");
        Assert.That(await fall.HerkunftsbestandVonAsync(fall.Rechnung), Is.EqualTo("1|20|0"));

        var hundertLachende = string.Concat(Enumerable.Repeat("😀", 100));
        (string Roh, string Verweis)[] positiv =
        [
            ("kd:a:b", "a:b"), ("kd:a%2Fb", "a/b"), ("kd:%2541", "%41"), ("kd:%252F", "%2F"), ("kd:%2F", "/"), ("kd:a%3Fb", "a?b"), ("kd:a%23b", "a#b"),
            ("kd:50%25", "50%"), ("kd:a+b", "a+b"), ("kd:" + Uri.EscapeDataString(hundertLachende), hundertLachende), ("kd%3AI0007", "I0007"),
            ("kd:I0007", "I0007"), ("kd:i0007", "i0007")
        ];
        var stand = 1;
        foreach (var (roh, verweis) in positiv)
        {
            var antwort = await fall.WennHerkunftGesetztWirdAsync(mi, fall.Login, roh);
            Assert.That(antwort.Status, Is.EqualTo(200), $"{roh}: {AufgabeLesen.Text(antwort)}");
            using var json = JsonDocument.Parse(antwort.Koerper);
            Assert.That(AufgabeLesen.Herkunft(json.RootElement), Does.Contain("kd:" + verweis), roh);
            if (roh != "kd:I0007")
            {
                stand++;
            }

            Assert.That(json.RootElement.GetProperty("version").GetInt32(), Is.EqualTo(stand), $"{roh}: kd%3AI0007 und kd:I0007 sind dieselbe Herkunft");
        }

        var gelesen = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Login.ToString()));
        Assert.That(AufgabeLesen.Herkunft(gelesen), Is.EquivalentTo(positiv.Select(eintrag => "kd:" + eintrag.Verweis).Distinct()), "Rücklesen byte-gleich");
        Assert.That(AufgabeLesen.Herkunft(gelesen), Is.Ordered.Using((IComparer<string>)StringComparer.Ordinal), "binär sortiert");
    }

    [Test]
    public async Task K3_B1_B2_B6_R1_Wenn_jb_ohne_Recht_mi_an_fremder_oder_unbekannter_Aufgabe_und_der_Superadmin_die_Anwendung_entfernen_will_dann_403_404_409()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        AufgabeLesen.DannNenntDieAufgabeDieHerkunft(await fall.WennHerkunftGesetztWirdAsync(mi, fall.Login, "kd:I0007"), 2, "kd:I0007");
        await fall.GegebenDieHerkuenfteAsync(fall.Gehalt, "kd", ["h01"]);

        var vonJb = new[]
        {
            await fall.WennHerkunftGesetztWirdAsync(jb, fall.Login, "kd:R00014"), await fall.WennHerkunftGesetztWirdAsync(jb, fall.Login, "kd:I0007"),
            await fall.WennHerkunftEntferntWirdAsync(jb, fall.Login, "kd:I0007"), await fall.WennHerkunftEntferntWirdAsync(jb, fall.Login, "kd:x")
        };
        var unsichtbar = new List<Rohantwort>();
        foreach (var aufgabe in new[] { fall.Gehalt, Guid.NewGuid() })
        {
            foreach (var element in new[] { "kd:I0007", "kd:h01" })
            {
                unsichtbar.Add(await fall.WennHerkunftGesetztWirdAsync(mi, aufgabe, element));
                unsichtbar.Add(await fall.WennHerkunftEntferntWirdAsync(mi, aufgabe, element));
            }
        }

        unsichtbar.Add(await fall.WennHerkunftGesetztWirdAsync(mi, fall.Gehalt, "kd:I0007?board=personal&superadmin=true", "X-KanbanE-Wer: sa",
            "X-Forwarded-User: sa"));
        var unsichtbarUnbekannt = await fall.WennHerkunftGesetztWirdAsync(mi, fall.Gehalt, "xx:I0007");
        var unbekanntUnbekannt = await fall.WennHerkunftGesetztWirdAsync(mi, Guid.NewGuid(), "xx:I0007");
        var inGebrauch = await fall.WennDieAnwendungEntferntWirdAsync(fall.Superadmin, "kd");
        var vonMi = await fall.WennDieAnwendungEntferntWirdAsync(mi, "kd");

        foreach (var antwort in vonJb)
        {
            AufgabeLesen.DannWurdeRohAbgewiesen(antwort, 403, "recht.fehlt");
        }

        foreach (var antwort in unsichtbar)
        {
            AufgabeLesen.DannWurdeRohAbgewiesen(antwort, 404, "aufgabe.nicht-gefunden");
            Assert.That(antwort.VergleichbareKopfzeilen, Is.EqualTo(unsichtbar[0].VergleichbareKopfzeilen), "byte-gleich");
            Assert.That(antwort.Koerper, Is.EqualTo(unsichtbar[0].Koerper));
        }

        AufgabeLesen.DannWurdeRohAbgewiesen(unsichtbarUnbekannt, 400, "herkunft.anwendung-unbekannt");
        Assert.That(unsichtbarUnbekannt.Koerper, Is.EqualTo(unbekanntUnbekannt.Koerper), "das Register verrät nichts über die Aufgabe");
        Assert.That(inGebrauch.Status, Is.EqualTo(409), inGebrauch.Inhalt);
        Assert.That(inGebrauch.Inhalt, Is.EqualTo("{\"fehler\":\"anwendung.verwendet\",\"aufgaben\":2}"), "Aufgaben, nicht Herkünfte");
        Assert.That(vonMi.Status, Is.EqualTo(403), "Recht vor Zählen (B8)");
        Assert.That(vonMi.Inhalt, Is.EqualTo("{\"fehler\":\"recht.fehlt\"}"));
        Assert.That(await fall.HerkunftsbestandVonAsync(fall.Login), Is.EqualTo("2|1|1"));
        Assert.That(await fall.HerkunftsbestandVonAsync(fall.Gehalt), Is.EqualTo("1|1|0"));

        AufgabeLesen.DannNenntDieAufgabeDieHerkunft(await fall.WennHerkunftGesetztWirdAsync(fall.Superadmin, fall.Gehalt, "kd:I0007"), 2, "kd:I0007", "kd:h01");
        AufgabeLesen.DannNenntDieAufgabeDieHerkunft(await fall.WennHerkunftEntferntWirdAsync(mi, fall.Login, "kd:I0007"), 3);
        foreach (var verweis in new[] { "I0007", "h01" })
        {
            Assert.That((await fall.WennHerkunftEntferntWirdAsync(fall.Superadmin, fall.Gehalt, "kd:" + verweis)).Status, Is.EqualTo(200));
        }

        var frei = await fall.WennDieAnwendungEntferntWirdAsync(fall.Superadmin, "kd");
        Assert.That(frei.Status, Is.EqualTo(204), frei.Inhalt);
    }

    [Test]
    public async Task H4_Wenn_ein_Verweis_mit_Marke_ueber_jeden_Ausgang_kommt_dann_steht_er_nie_im_Protokoll_nur_die_Vorlage_und_die_Laenge()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var element = "kd:" + Marke;
        var gesetzt = await fall.WennHerkunftGesetztWirdAsync(mi, fall.Login, element);

        await fall.WennHerkunftEntferntWirdAsync(mi, fall.Login, element);
        await fall.WennHerkunftGesetztWirdAsync(mi, fall.Login, element + "%20");
        await fall.WennHerkunftGesetztWirdAsync(mi, fall.Login, "xx:" + Marke);
        await fall.WennHerkunftGesetztWirdAsync(jb, fall.Login, element);
        await fall.WennHerkunftGesetztWirdAsync(mi, fall.Gehalt, element);
        await fall.WennHerkunftGesetztWirdAsync(null, fall.Login, element);
        await fall.WennHerkunftGesetztWirdAsync(mi, fall.Login, element, "Origin: https://boese.example");
        await fall.WennHerkunftGerufenWirdAsync("GET", mi, AufgabeLesen.Herkunftsweg(fall.Login, element));
        await fall.WennHerkunftGerufenWirdAsync("PUT", mi, AufgabeLesen.Herkunftsweg(fall.Login, element).ToUpperInvariant().Replace("KD:", "kd:"));
        await fall.WennHerkunftGerufenWirdAsync("PUT", mi, "/" + AufgabeLesen.Herkunftsweg(fall.Login, element));
        await fall.WennHerkunftGerufenWirdAsync("PUT", mi, AufgabeLesen.Herkunftsweg(fall.Login, element) + "/zusatz");
        await fall.WennHerkunftGerufenWirdAsync("PUT", mi, AufgabeLesen.Herkunftsweg(fall.Login, element) + "%2Fx");
        await fall.WennHerkunftGerufenWirdAsync("PUT", mi, AufgabeLesen.Herkunftsweg(fall.Login, element), ["Content-Type: text/plain"], "x");

        Assert.That(gesetzt.Status, Is.EqualTo(200));
        Assert.That(AufgabeLesen.Text(gesetzt), Does.Contain(Marke), "Positivkontrolle: die Marke steht im gesendeten Pfad und im gespeicherten Wert");
        var zeilen = await fall.HerkunftszeilenAsync(4);
        var erfolge = zeilen.Where(zeile => zeile.Ereignis == "aufgabe.herkunft").Select(zeile => zeile.Roh).ToList();
        Assert.That(erfolge, Has.Count.EqualTo(4), "gesetzt, entfernt, groß geschriebener Weg, Verweis mit %2Fx");
        Assert.That(erfolge, Has.Exactly(3).Contains($"\"laenge\":{Marke.Length}").And.Exactly(1).Contains($"\"laenge\":{Marke.Length + 2}"));
        Assert.That(fall.GanzesProtokoll().Where(zeile => zeile.Contains(Marke[..8], StringComparison.Ordinal) || zeile.Contains("Verweis-108", StringComparison.Ordinal)),
            Is.Empty, "nie der Verweis im Protokoll");
        Assert.That(fall.GanzesProtokoll(), Has.Some.Contains("/api/aufgaben/{guid}/herkunft/{element}"), "die Vorlage statt des Pfads");
    }

    [Test]
    public async Task B0540_A1_A2_A3_A4_P4_P5_Wenn_Ausweis_Herkunft_Methode_Koerper_oder_Rohpfad_nicht_stimmen_dann_abgewiesen_ohne_zu_schreiben()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        var mi = await fall.MiAsync();
        var key = await fall.GegebenMiHatEinenKeyAsync();
        var weg = AufgabeLesen.Herkunftsweg(fall.Login, "kd:I0007");

        var ohneSitzung = await fall.WennHerkunftGesetztWirdAsync(null, fall.Login, "kd:I0007");
        var mitKey = await fall.WennHerkunftGerufenWirdAsync("PUT", null, $"{AufgabeLesen.Pfadanfang}abc/herkunft/kd:I0007", ["Authorization: " + key]);
        var fremdeHerkunft = await fall.WennHerkunftGesetztWirdAsync(mi, fall.Login, "kd:I0007", "Origin: https://boese.example");
        var querSeitig = await fall.WennHerkunftEntferntWirdAsync(mi, fall.Login, "kd:I0007", "Sec-Fetch-Site: cross-site");
        var abc = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, $"{AufgabeLesen.Pfadanfang}abc/herkunft/kd:I0007");
        var methoden = new List<Rohantwort>();
        foreach (var methode in new[] { "GET", "HEAD", "POST", "PATCH" })
        {
            methoden.Add(await fall.WennHerkunftGerufenWirdAsync(methode, mi, weg));
        }

        var ueberschrieben = await fall.WennHerkunftGerufenWirdAsync("POST", mi, weg, ["X-HTTP-Method-Override: PUT"], "");
        var koerper = new[]
        {
            await fall.WennHerkunftGerufenWirdAsync("PUT", mi, weg, ["Content-Type: application/json"], "{}"),
            await fall.WennHerkunftGerufenWirdAsync("PUT", mi, weg, ["Content-Type: application/json"], "{\"verweis\":\"R00014\"}"),
            await fall.WennHerkunftGerufenWirdAsync("DELETE", mi, weg, [], "x")
        };
        var kopfZuGross = await fall.WennNurDerKopfAngekuendigtWirdAsync(mi, weg, 16_385, "PUT");
        var chunkZuGross = await fall.WennEinUnendlicherChunkAnDenWegKommtAsync(mi, weg, 1024 * 1024, "PUT");
        string[] keinWeg =
        [
            AufgabeLesen.Herkunftsweg(fall.Login, "kd:a/b"), AufgabeLesen.Herkunftsweg(fall.Login, "kd:x/../kd:y"),
            AufgabeLesen.Herkunftsweg(fall.Login, "kd:x/%2e%2e/kd:y"), $"{AufgabeLesen.Pfadanfang}{fall.Gehalt}/../{fall.Login}/herkunft/kd:x",
            $"{AufgabeLesen.Pfadanfang}{fall.Login}/../{fall.Gehalt}/herkunft/kd:x", $"{AufgabeLesen.Pfadanfang}{fall.Login}/%2e%2e/{fall.Gehalt}/herkunft/kd:x",
            AufgabeLesen.Herkunftsweg(fall.Login, "kd:x/"), "/" + weg
        ];
        var punkte = new List<Rohantwort>();
        foreach (var ziel in keinWeg)
        {
            punkte.Add(await fall.WennHerkunftGerufenWirdAsync("PUT", mi, ziel));
        }

        AufgabeLesen.DannWurdeRohAbgewiesen(ohneSitzung, 401, "anmeldung.erforderlich");
        AufgabeLesen.DannAntwortetDerKeyWieDieSitzung(mitKey, abc, "I0031: der Key kommt durch die Tür, die Kennungsform weist ab wie bei der Sitzung");
        Assert.That((fremdeHerkunft.Status, AufgabeLesen.Text(fremdeHerkunft)), Is.EqualTo((403, "{\"fehler\":\"herkunft.unzulaessig\"}")));
        Assert.That((querSeitig.Status, AufgabeLesen.Text(querSeitig)), Is.EqualTo((403, "{\"fehler\":\"herkunft.unzulaessig\"}")));
        AufgabeLesen.DannWurdeRohAbgewiesen(abc, 400, "aufgabe.ungueltig");
        Assert.That(methoden.Select(antwort => antwort.Status), Is.All.EqualTo(405), "keine andere Methode hat einen Weg: 405 statt 404 (R00066)");
        Assert.That(methoden.Select(FalscheMethode.AllowVon), Is.All.EqualTo("PUT, DELETE"), "Allow nennt genau die Wege des Elements");
        Assert.That(ueberschrieben.Status, Is.EqualTo(405), "der Kopf X-HTTP-Method-Override macht aus POST kein PUT");
        Assert.That(FalscheMethode.AllowVon(ueberschrieben), Is.EqualTo("PUT, DELETE"));
        foreach (var antwort in koerper)
        {
            AufgabeLesen.DannWurdeRohAbgewiesen(antwort, 400, "anfrage.ungueltig");
        }

        Assert.That(kopfZuGross, Does.StartWith("HTTP/1.1 413 "), "Content-Length über 16 KiB ohne Lesen");
        Assert.That(chunkZuGross, Does.StartWith("HTTP/1.1 413 "), "chunked 1 MiB");
        for (var nummer = 0; nummer < punkte.Count; nummer++)
        {
            var hatPunktsegment = System.Text.RegularExpressions.Regex.IsMatch(keinWeg[nummer], @"/(\.|%2[eE]){1,2}(/|$)");
            if (hatPunktsegment)
            {
                Assert.That((punkte[nummer].Status, AufgabeLesen.Text(punkte[nummer])), Is.EqualTo((400, "{\"fehler\":\"pfad.ungueltig\"}")), keinWeg[nummer]);
            }
            else
            {
                Assert.That(punkte[nummer].Status, Is.EqualTo(404), keinWeg[nummer] + " " + AufgabeLesen.Text(punkte[nummer]));
            }
        }

        Assert.That(await fall.HerkunftsbestandVonAsync(fall.Login), Is.EqualTo("1|0|0"));
        Assert.That(await fall.HerkunftsbestandVonAsync(fall.Gehalt), Is.EqualTo("1|0|0"));
        var leer = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, weg, ["Content-Length: 0"]);
        AufgabeLesen.DannNenntDieAufgabeDieHerkunft(leer, 2, "kd:I0007");
    }

    private static async Task<AufgabeLesen> GegebenDieTestweltMitRegisterAsync()
    {
        var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        try
        {
            await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
            await fall.GegebenDieAnwendungAsync("gw", "gitreviewA");
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }
}
