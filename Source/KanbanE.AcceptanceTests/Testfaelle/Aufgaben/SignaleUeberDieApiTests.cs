using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00050 K1–K3 über den API-Treiber mit rohem Request-Target gegen das echte Programm (B0588–B0590); Zeilen der Angriffsmatrix I0110 im Namen.
[TestFixture]
[Category("Akzeptanz")]
public sealed class SignaleUeberDieApiTests
{
    private const string Marke = "Marke-Bezeichnung-110";

    [Test]
    public async Task K1_S1_H1_H2_H3_B4_S7_Wenn_mi_setzt_wiederholt_ein_zweites_setzt_zuruecknimmt_und_wiederholt_dann_drei_Zeilen_und_je_Board_drei_Meldungen()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        var mi = await fall.MiAsync();
        var antworten = new List<Rohantwort>();
        var beiEntwicklung = new List<Stromrahmen?>();
        var beiPersonal = new List<Stromrahmen?>();

        await fall.LiesStromAsync(mi, "entwicklung", async liesEntwicklung =>
        {
            await fall.LiesStromAsync(fall.Superadmin, "personal", async liesPersonal =>
            {
                antworten.Add(await fall.WennSignalGesetztWirdAsync(mi, fall.Login, "fragen"));
                antworten.Add(await fall.WennSignalGesetztWirdAsync(mi, fall.Login, "fragen"));
                antworten.Add(await fall.WennSignalGesetztWirdAsync(mi, fall.Login, "wartet"));
                antworten.Add(await fall.WennSignalZurueckgenommenWirdAsync(mi, fall.Login, "fragen"));
                antworten.Add(await fall.WennSignalZurueckgenommenWirdAsync(mi, fall.Login, "fragen"));
                for (var nummer = 0; nummer < 3; nummer++)
                {
                    beiEntwicklung.Add(await liesEntwicklung());
                    beiPersonal.Add(await liesPersonal());
                }
            });
        });

        const string fragen = "fragen|Ich habe Fragen|violet";
        const string wartet = "wartet|Wartet auf Systemressourcen|grey";
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(antworten[0], 2, fragen);
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(antworten[1], 2, fragen);
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(antworten[2], 3, fragen, wartet);
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(antworten[3], 4, wartet);
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(antworten[4], 4, wartet);
        var gelesen = await fall.WennGelesenWirdAsync(mi, fall.Login.ToString());
        Assert.That(AufgabeLesen.Text(antworten[4]), Is.EqualTo(gelesen.Inhalt), "die Antwort ist die Leseantwort aus der Sicht von mi, ohne „Personal“ (B4)");
        Assert.That(gelesen.Inhalt, Does.Not.Contain("ersonal"));
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennBeschreibungGespeichertWirdAsync(mi, fall.Login, "x", 3), 409, "aufgabe.veraltet");
        var fragenId = await fall.SignalIdAsync("fragen");
        var wartetId = await fall.SignalIdAsync("wartet");
        var miId = await fall.BenutzerIdAsync("mi");
        Assert.That(await fall.SignalhistorieVonAsync(fall.Login), Does.Match(
            $$"""^\{"signalId":{{fragenId}}\}\|<null>\|{{miId}}\|\d+\|mi~\{"signalId":{{wartetId}}\}\|<null>\|{{miId}}\|\d+\|mi~<null>\|\{"signalId":{{fragenId}}\}\|{{miId}}\|\d+\|mi$"""),
            "drei Zeilen per Primärschlüssel, ohne Schlüssel");
        foreach (var rahmen in beiEntwicklung.Concat(beiPersonal))
        {
            Assert.That(rahmen?.Art, Is.EqualTo("aufgabe.geaendert"));
            using var daten = JsonDocument.Parse(rahmen!.Daten);
            Assert.That(AufgabeLesen.Felder(daten.RootElement), Is.EqualTo(new[] { "art", "aufgabe", "board", "id", "zeit" }));
            Assert.That(rahmen.Daten, Does.Not.Contain("fragen").And.Not.Contain("Fragen"), "die Meldung trägt nur Kennungen (H2)");
        }

        var zeilen = await fall.SignalzeilenAsync(3);
        Assert.That(zeilen.Select(zeile => zeile.Roh), Has.Exactly(2).Contains($"\"signalid\":{fragenId}").And.Exactly(2).Contains("\"richtung\":\"gesetzt\"")
            .And.Exactly(1).Contains("\"richtung\":\"zurueckgenommen\""));
        var patchMitSignalen = await fall.WennMitMethodeGerufenWirdAsync(HttpMethod.Patch, mi, fall.Login.ToString(), """{"signale":["fragen"],"version":4}""");
        AufgabeLesen.DannWurdeAbgewiesen(patchMitSignalen, 400, "anfrage.ungueltig");
    }

    [Test]
    public async Task K2_P1_P2_P3_P4_P5_P6_P8_P9_E1_E2_E6_Wenn_das_Element_ungueltig_eingebaut_oder_unbekannt_ist_dann_400_ohne_zu_schreiben()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        var mi = await fall.MiAsync();
        await fall.GegebenDasSignalAsync("fragen-x", "Fragen x", "red");
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(await fall.WennSignalGesetztWirdAsync(mi, fall.Rechnung, "fragen"), 2, "fragen|Ich habe Fragen|violet");
        var identitaeten = await fall.SignalidentitaetenAsync();
        var ungueltig = new[]
        {
            "Fragen", "FRAGEN", "fRAGEN", "DUE", "Due", "s234567890123456789012345", "a-", "-a", "1a", "fragen-", new string('a', 1000),
            "fr%2561gen", "fr%252561gen", "d%2575e", "fragen%2F", "fragen%2Fx", "%2Ffragen", "fragen%2F..%2Fwartet", "%2F",
            "fragen%20", "fragen+", "%20fragen", "fragen%09", "fragen%0A", "fragen%0D%0A", "fragen%C2%A0", "fragen%E2%80%8B",
            "%EF%BD%86ragen", "fr%D0%B0gen", "wartet%CC%81", "%ED%A0%BD", "fragen%ED%B8%80", "%F0%9F%98", "%FF", "%C0%AF", "%E0%80%AE",
            "%25", "%G1", "%u0066ragen", "fragen%3F", "fragen%23"
        };
        (string Element, string Code)[] abweisungen =
        [
            .. ungueltig.Select(element => (element, "signal.schluessel-ungueltig")), ("due", "signal.eingebaut"), ("d%75e", "signal.eingebaut")
        ];

        var abweichungen = new List<string>();
        foreach (var aufgabe in new[] { fall.Login, fall.Rechnung, fall.Gehalt, Guid.NewGuid() })
        {
            foreach (var (element, code) in abweisungen)
            {
                foreach (var antwort in new[] { await fall.WennSignalGesetztWirdAsync(mi, aufgabe, element), await fall.WennSignalZurueckgenommenWirdAsync(mi, aufgabe, element) })
                {
                    PruefeAbweisung(abweichungen, element, antwort, 400, code);
                }
            }

            foreach (var element in new[] { "xyz", "any", "marke-signal-110", "a", "frag", "fragenx", "f" })
            {
                PruefeAbweisung(abweichungen, element, await fall.WennSignalGesetztWirdAsync(mi, aufgabe, element), 400, "signal.unbekannt");
            }
        }

        Assert.That(abweichungen, Is.Empty);
        Assert.That(await fall.SignalbestandVonAsync(fall.Login), Is.EqualTo("1|0|0"), "in jedem Abweisfall bleibt Stand 1 ohne Signal");
        Assert.That(await fall.SignalbestandVonAsync(fall.Rechnung), Is.EqualTo("2|1|1"), "fragen mit Leerraum nimmt fragen nie zurück (P3)");
        Assert.That(await fall.SignalidentitaetenAsync(), Is.EqualTo(identitaeten), "kein Aufruf legt eine Identität an (E3)");
        foreach (var element in new[] { "xyz", "any" })
        {
            AufgabeLesen.DannTraegtDieAufgabeDieSignale(await fall.WennSignalZurueckgenommenWirdAsync(mi, fall.Login, element), 1);
        }

        var vierundzwanzig = new string('s', 24);
        await fall.GegebenDasSignalAsync(vierundzwanzig, "Vierundzwanzig", "teal");
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(await fall.WennSignalGesetztWirdAsync(mi, fall.Login, vierundzwanzig), 2, $"{vierundzwanzig}|Vierundzwanzig|teal");
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(await fall.WennSignalGesetztWirdAsync(mi, fall.Login, "fr%61gen"), 3,
            "fragen|Ich habe Fragen|violet", $"{vierundzwanzig}|Vierundzwanzig|teal");
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(await fall.WennSignalGesetztWirdAsync(mi, fall.Login, "%66ragen"), 3,
            "fragen|Ich habe Fragen|violet", $"{vierundzwanzig}|Vierundzwanzig|teal");
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(await fall.WennSignalGesetztWirdAsync(mi, fall.Login, "fragen?schluessel=wartet&x=1"), 3,
            "fragen|Ich habe Fragen|violet", $"{vierundzwanzig}|Vierundzwanzig|teal");
        var gross = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, $"/API/AUFGABEN/{fall.Login.ToString().ToUpperInvariant()}/SIGNALE/wartet");
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(gross, 4, "fragen|Ich habe Fragen|violet", "wartet|Wartet auf Systemressourcen|grey",
            $"{vierundzwanzig}|Vierundzwanzig|teal");
        AufgabeLesen.DannWurdeRohAbgewiesen(await fall.WennHerkunftGerufenWirdAsync("PUT", mi, $"/API/AUFGABEN/{fall.Login}/SIGNALE/FRAGEN"), 400,
            "signal.schluessel-ungueltig");
        var zuViele = await fall.WennSignalGesetztWirdAsync(mi, fall.Rechnung, "wartet");
        await fall.GegebenDieGetragenenSignaleAsync(fall.Rechnung, Enumerable.Range(1, 49).Select(nummer => $"v{nummer:00}"));
        AufgabeLesen.DannWurdeRohAbgewiesen(await fall.WennSignalGesetztWirdAsync(mi, fall.Rechnung, "fragen-x"), 400, "signal.zu-viele");
        Assert.That(zuViele.Status, Is.EqualTo(200), "Positivkontrolle vor der Obergrenze");
    }

    [Test]
    public async Task K3_E4_E5_M3_M9_Wenn_der_Superadmin_ein_getragenes_Signal_entfernt_und_neu_einrichtet_dann_bleibt_es_ohne_Bezeichnung_und_gilt_wieder()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        var mi = await fall.MiAsync();
        var dritte = await fall.GegebenDieAufgabeAufEntwicklungAsync("Login prüfen");
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(await fall.WennSignalGesetztWirdAsync(mi, fall.Login, "fragen"), 2, "fragen|Ich habe Fragen|violet");
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(await fall.WennSignalGesetztWirdAsync(mi, fall.Rechnung, "fragen"), 2, "fragen|Ich habe Fragen|violet");

        await fall.WennDerSuperadminDasSignalEntferntAsync("fragen");

        AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Login.ToString()));
        Assert.That(AufgabeLesen.Signale(AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Login.ToString()))),
            Is.EqualTo(new[] { "fragen|null|null" }));
        Assert.That(await fall.SignalbestandVonAsync(fall.Login), Is.EqualTo("2|1|1"), "Entfernen ändert keine Aufgabe (M9)");
        Assert.That(await fall.SignalbestandVonAsync(fall.Rechnung), Is.EqualTo("2|1|1"));
        var anDerDritten = await fall.WennSignalGesetztWirdAsync(mi, dritte, "fragen");
        var nieDagewesen = await fall.WennSignalGesetztWirdAsync(mi, dritte, "xyz");
        AufgabeLesen.DannWurdeRohAbgewiesen(anDerDritten, 400, "signal.unbekannt");
        Assert.That((anDerDritten.VergleichbareKopfzeilen, anDerDritten.Koerper), Is.EqualTo((nieDagewesen.VergleichbareKopfzeilen, nieDagewesen.Koerper)),
            "entfernt und nie eingerichtet sind beim Setzen gleich (E5)");
        AufgabeLesen.DannWurdeRohAbgewiesen(await fall.WennSignalGesetztWirdAsync(mi, fall.Login, "fragen"), 400, "signal.unbekannt");
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(await fall.WennSignalZurueckgenommenWirdAsync(mi, fall.Login, "fragen"), 3);
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(await fall.WennSignalZurueckgenommenWirdAsync(mi, dritte, "fragen"), 1);
        await fall.GegebenDasSignalAsync("neu", "Neu", "teal");
        Assert.That(AufgabeLesen.Signale(AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString()))),
            Is.EqualTo(new[] { "fragen|null|null" }), "ein anderer Schlüssel bekommt nie die Identität eines entfernten");
        await fall.GegebenDasSignalAsync("fragen", "Fragen offen", "blue");
        var rechnung = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString()));
        Assert.That(AufgabeLesen.Signale(rechnung), Is.EqualTo(new[] { "fragen|Fragen offen|blue" }), "neu eingerichtet gilt wieder (PO #110)");
        Assert.That(rechnung.GetProperty("version").GetInt32(), Is.EqualTo(2));
        Assert.That(await fall.SignalhistorieVonAsync(fall.Login), Does.EndWith($"<null>|{{\"signalId\":{await fall.SignalIdAsync("fragen")}}}|{await fall.BenutzerIdAsync("mi")}|{await fall.PersonIdAsync("mi")}|mi"));
    }

    [Test]
    public async Task K2_B1_B2_B3_B6_Wenn_jb_ohne_Recht_oder_mi_an_fremder_unbekannter_Aufgabe_aendert_dann_403_und_byte_gleiche_404()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(await fall.WennSignalGesetztWirdAsync(fall.Superadmin, fall.Gehalt, "wartet"), 2,
            "wartet|Wartet auf Systemressourcen|grey");
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(await fall.WennSignalGesetztWirdAsync(mi, fall.Login, "wartet"), 2,
            "wartet|Wartet auf Systemressourcen|grey");

        var vonJb = new[]
        {
            await fall.WennSignalGesetztWirdAsync(jb, fall.Login, "fragen"), await fall.WennSignalGesetztWirdAsync(jb, fall.Login, "wartet"),
            await fall.WennSignalZurueckgenommenWirdAsync(jb, fall.Login, "wartet"), await fall.WennSignalZurueckgenommenWirdAsync(jb, fall.Login, "fragen"),
            await fall.WennSignalZurueckgenommenWirdAsync(jb, fall.Login, "xyz")
        };
        var unsichtbar = new List<Rohantwort>();
        foreach (var aufgabe in new[] { fall.Gehalt.ToString(), fall.Gehalt.ToString().ToUpperInvariant(), Guid.NewGuid().ToString() })
        {
            foreach (var methode in new[] { "PUT", "DELETE" })
            {
                foreach (var element in new[] { "fragen", "wartet" })
                {
                    unsichtbar.Add(await fall.WennHerkunftGerufenWirdAsync(methode, mi, $"{AufgabeLesen.Pfadanfang}{aufgabe}/signale/{element}"));
                }
            }

            unsichtbar.Add(await fall.WennHerkunftGerufenWirdAsync("DELETE", mi, $"{AufgabeLesen.Pfadanfang}{aufgabe}/signale/xyz"));
        }

        unsichtbar.Add(await fall.WennSignalGesetztWirdAsync(mi, fall.Gehalt, "fragen?board=personal&superadmin=true", "X-KanbanE-Wer: sa",
            "X-Forwarded-User: sa"));
        var unsichtbarFremd = new[]
        {
            (await fall.WennSignalGesetztWirdAsync(mi, fall.Gehalt, "xyz"), await fall.WennSignalGesetztWirdAsync(mi, Guid.NewGuid(), "xyz")),
            (await fall.WennSignalGesetztWirdAsync(mi, fall.Gehalt, "due"), await fall.WennSignalGesetztWirdAsync(mi, Guid.NewGuid(), "due")),
            (await fall.WennSignalGesetztWirdAsync(mi, fall.Gehalt, "Fragen"), await fall.WennSignalGesetztWirdAsync(mi, Guid.NewGuid(), "Fragen"))
        };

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

        foreach (var (anGehalt, anUnbekannter) in unsichtbarFremd)
        {
            Assert.That((anGehalt.Status, anGehalt.VergleichbareKopfzeilen, anGehalt.Koerper),
                Is.EqualTo((anUnbekannter.Status, anUnbekannter.VergleichbareKopfzeilen, anUnbekannter.Koerper)), "was nicht von der Aufgabe abhängt, ist für alle gleich");
        }

        Assert.That(await fall.SignalbestandVonAsync(fall.Login), Is.EqualTo("2|1|1"));
        Assert.That(await fall.SignalbestandVonAsync(fall.Gehalt), Is.EqualTo("2|1|1"));
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(await fall.WennSignalGesetztWirdAsync(fall.Superadmin, fall.Gehalt, "fragen"), 3,
            "fragen|Ich habe Fragen|violet", "wartet|Wartet auf Systemressourcen|grey");
    }

    [Test]
    public async Task A1_A2_A3_A4_A5_A6_Wenn_Ausweis_Herkunft_Methode_oder_Koerper_nicht_stimmen_dann_abgewiesen_ohne_zu_schreiben()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        var mi = await fall.MiAsync();
        var key = await fall.GegebenMiHatEinenKeyAsync();
        var weg = AufgabeLesen.Signalweg(fall.Login, "fragen");

        var ohneSitzung = new[]
        {
            await fall.WennSignalGesetztWirdAsync(null, fall.Login, "fragen"), await fall.WennSignalZurueckgenommenWirdAsync(null, Guid.NewGuid(), "Fragen"),
            await fall.WennHerkunftGerufenWirdAsync("PUT", null, $"{AufgabeLesen.Pfadanfang}abc/signale/%FF", ["Content-Type: text/plain"], "x")
        };
        var mitKey = await fall.WennHerkunftGerufenWirdAsync("PUT", null, $"{AufgabeLesen.Pfadanfang}abc/signale/Fragen",
            ["Content-Type: text/plain", "Authorization: " + key], "x");
        var fremdeHerkunft = new[]
        {
            await fall.WennSignalGesetztWirdAsync(mi, fall.Login, "fragen", "Origin: https://boese.example"),
            await fall.WennSignalGesetztWirdAsync(mi, fall.Login, "fragen", "Origin: null"),
            await fall.WennSignalZurueckgenommenWirdAsync(mi, fall.Login, "fragen", "Sec-Fetch-Site: cross-site"),
            await fall.WennSignalZurueckgenommenWirdAsync(mi, fall.Login, "fragen", "Sec-Fetch-Site: same-site")
        };
        var abc = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, $"{AufgabeLesen.Pfadanfang}abc/signale/Fragen", ["Content-Type: text/plain"], "x");
        var methoden = new List<Rohantwort>();
        foreach (var methode in new[] { "GET", "HEAD", "POST", "PATCH", "OPTIONS" })
        {
            methoden.Add(await fall.WennHerkunftGerufenWirdAsync(methode, mi, weg));
        }

        methoden.Add(await fall.WennHerkunftGerufenWirdAsync("POST", mi, weg, ["X-HTTP-Method-Override: PUT"], ""));
        methoden.Add(await fall.WennHerkunftGerufenWirdAsync("POST", mi, weg + "?_method=DELETE", [], ""));
        var koerper = new[]
        {
            await fall.WennHerkunftGerufenWirdAsync("PUT", mi, weg, ["Content-Type: application/json"], "{}"),
            await fall.WennHerkunftGerufenWirdAsync("PUT", mi, AufgabeLesen.Signalweg(fall.Login, "fragen"), ["Content-Type: application/json"], "{\"schluessel\":\"wartet\"}"),
            await fall.WennHerkunftGerufenWirdAsync("PUT", mi, weg, ["Content-Type: application/json"], "{\"version\":1}"),
            await fall.WennHerkunftGerufenWirdAsync("DELETE", mi, weg, [], "x")
        };
        var kopfZuGross = await fall.WennNurDerKopfAngekuendigtWirdAsync(mi, weg, 16_385, "PUT");
        var chunkZuGross = await fall.WennEinUnendlicherChunkAnDenWegKommtAsync(mi, weg, 1024 * 1024, "PUT");
        foreach (var antwort in ohneSitzung)
        {
            AufgabeLesen.DannWurdeRohAbgewiesen(antwort, 401, "anmeldung.erforderlich");
        }

        AufgabeLesen.DannAntwortetDerKeyWieDieSitzung(mitKey, abc, "I0031: der Key kommt durch die Tür, die Kennungsform weist ab wie bei der Sitzung");
        foreach (var antwort in fremdeHerkunft)
        {
            Assert.That((antwort.Status, AufgabeLesen.Text(antwort)), Is.EqualTo((403, "{\"fehler\":\"herkunft.unzulaessig\"}")));
        }

        AufgabeLesen.DannWurdeRohAbgewiesen(abc, 400, "aufgabe.ungueltig");
        Assert.That(methoden.Select(antwort => antwort.Status), Is.All.AnyOf(404, 405), "keine andere Methode schreibt");
        Assert.That(methoden.SelectMany(antwort => antwort.Kopfzeilen), Has.None.StartsWith("access-control-allow"));
        foreach (var antwort in koerper)
        {
            AufgabeLesen.DannWurdeRohAbgewiesen(antwort, 400, "anfrage.ungueltig");
            Assert.That(antwort.Kopfzeilen, Does.Contain("cache-control: no-store").And.Contain("x-content-type-options: nosniff"));
        }

        Assert.That(kopfZuGross, Does.StartWith("HTTP/1.1 413 "), "Content-Length über 16 KiB ohne Lesen");
        Assert.That(chunkZuGross, Does.StartWith("HTTP/1.1 413 "), "chunked 1 MiB");
        Assert.That(await fall.SignalbestandVonAsync(fall.Login), Is.EqualTo("1|0|0"));
        Assert.That(await fall.SignalbestandVonAsync(fall.Gehalt), Is.EqualTo("1|0|0"));
        var leer = await fall.WennHerkunftGerufenWirdAsync("DELETE", mi, weg, ["Content-Length: 0"]);
        AufgabeLesen.DannTraegtDieAufgabeDieSignale(leer, 1);
    }

    // Ein Punktsegment erreicht nie das Routing (R00118): 400 pfad.ungueltig, nichts wirkt, weder am Eltern- noch am Geschwisterweg. Was kein
    // Punktsegment trägt und nicht auf einen Signalweg führt, ist 404 oder 405.
    [Test]
    public async Task P7_P8_Wenn_Punktsegmente_oder_leere_Abschnitte_im_Pfad_stehen_dann_wirkt_nur_die_aufgeloeste_Route_und_nie_an_einer_fremden_Aufgabe()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        var mi = await fall.MiAsync();
        var login = fall.Login;
        var gehalt = fall.Gehalt;
        string[] keinSignalweg =
        [
            AufgabeLesen.Signalweg(login, ".."), AufgabeLesen.Signalweg(login, "%2e%2e"), AufgabeLesen.Signalweg(login, "."),
            AufgabeLesen.Signalweg(login, "fragen/.."), "/" + AufgabeLesen.Signalweg(login, "fragen"), $"{AufgabeLesen.Pfadanfang}{login}/signale/",
            $"{AufgabeLesen.Pfadanfang}{login}/signale//fragen"
        ];
        string[] anGehalt =
        [
            $"{AufgabeLesen.Pfadanfang}{login}/../{gehalt}/signale/fragen", $"{AufgabeLesen.Pfadanfang}{login}/%2e%2e/{gehalt}/signale/fragen",
            $"{AufgabeLesen.Pfadanfang}{login}/signale/../../{gehalt}/signale/fragen", $"{AufgabeLesen.Pfadanfang}{login}/signale/%2e%2e/%2e%2e/{gehalt}/signale/fragen"
        ];
        string[] anLogin =
        [
            AufgabeLesen.Signalweg(login, "fragen/../wartet"), $"{AufgabeLesen.Pfadanfang}{gehalt}/../{login}/signale/wartet",
            AufgabeLesen.Signalweg(login, "../signale/fragen")
        ];

        var signaleVorher = AufgabeLesen.Signale(AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, login.ToString())));
        var ohneWeg = new List<Rohantwort>();
        foreach (var ziel in keinSignalweg)
        {
            ohneWeg.Add(await fall.WennHerkunftGerufenWirdAsync("PUT", mi, ziel));
        }

        var fremd = new List<Rohantwort>();
        foreach (var ziel in anGehalt)
        {
            fremd.Add(await fall.WennHerkunftGerufenWirdAsync("PUT", mi, ziel));
        }

        var aufgeloest = new List<Rohantwort>();
        foreach (var ziel in anLogin)
        {
            aufgeloest.Add(await fall.WennHerkunftGerufenWirdAsync("PUT", mi, ziel));
        }

        for (var nummer = 0; nummer < ohneWeg.Count; nummer++)
        {
            var hatPunktsegment = System.Text.RegularExpressions.Regex.IsMatch(keinSignalweg[nummer], @"/(\.|%2[eE]){1,2}(/|$)");
            if (hatPunktsegment)
            {
                AufgabeLesen.DannWurdeRohAbgewiesen(ohneWeg[nummer], 400, "pfad.ungueltig");
            }
            else
            {
                Assert.That(ohneWeg[nummer].Status, Is.AnyOf(404, 405), keinSignalweg[nummer]);
            }
        }

        foreach (var antwort in fremd.Concat(aufgeloest))
        {
            AufgabeLesen.DannWurdeRohAbgewiesen(antwort, 400, "pfad.ungueltig");
        }

        Assert.That(fremd, Has.Count.EqualTo(anGehalt.Length), "Positivkontrolle: alle Ziele wurden gesendet");
        Assert.That(await fall.SignalbestandVonAsync(gehalt), Is.EqualTo("1|0|0"), "nie ein Schreiben an Gehalt prüfen durch mi");
        Assert.That(AufgabeLesen.Signale(AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, login.ToString()))),
            Is.EqualTo(signaleVorher), "kein Weg hat ein Signal gesetzt, auch nicht der aufgelöste");
    }

    [Test]
    public async Task H3_H4_Wenn_Bezeichnung_und_Schluessel_eine_Marke_tragen_dann_steht_keine_im_Protokoll_nur_die_Vorlage()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        await fall.GegebenDasSignalAsync("marke-signal-110", Marke, "red");
        var gesetzt = await fall.WennSignalGesetztWirdAsync(mi, fall.Login, "marke-signal-110");

        await fall.WennSignalZurueckgenommenWirdAsync(mi, fall.Login, "marke-signal-110");
        await fall.WennSignalGesetztWirdAsync(mi, fall.Login, "Marke-Signal-110");
        await fall.WennSignalGesetztWirdAsync(mi, fall.Login, "marke-signal-111");
        await fall.WennSignalGesetztWirdAsync(jb, fall.Login, "marke-signal-110");
        await fall.WennSignalGesetztWirdAsync(mi, fall.Gehalt, "marke-signal-110");
        await fall.WennSignalGesetztWirdAsync(null, fall.Login, "marke-signal-110");
        await fall.WennSignalGesetztWirdAsync(mi, fall.Login, "marke-signal-110", "Origin: https://boese.example");
        await fall.WennHerkunftGerufenWirdAsync("GET", mi, AufgabeLesen.Signalweg(fall.Login, "Marke-Signal-110"));
        await fall.WennHerkunftGerufenWirdAsync("PUT", mi, AufgabeLesen.Signalweg(fall.Login, "marke-signal-110"), ["Content-Type: text/plain"], "x");

        Assert.That(gesetzt.Status, Is.EqualTo(200));
        Assert.That(AufgabeLesen.Text(gesetzt), Does.Contain(Marke), "Positivkontrolle: die Marke steht im gespeicherten Wert");
        var zeilen = await fall.SignalzeilenAsync(2);
        Assert.That(zeilen, Has.Count.EqualTo(2));
        var ohnePflege = fall.GanzesProtokoll().Where(zeile => !zeile.Contains("\"ereignis\":\"signal.angelegt\"", StringComparison.Ordinal)).ToList();
        Assert.That(ohnePflege.Where(zeile => zeile.Contains("arke-Bezeichnung", StringComparison.Ordinal)
                || zeile.Contains("arke-signal-11", StringComparison.OrdinalIgnoreCase)), Is.Empty,
            "nie Bezeichnung oder Schlüssel im Protokoll der Signalwege (die Pflege nennt den Schlüssel als Kennung)");
        Assert.That(fall.GanzesProtokoll().Where(zeile => zeile.Contains("arke-Bezeichnung", StringComparison.Ordinal)), Is.Empty, "nie die Bezeichnung");
        Assert.That(fall.GanzesProtokoll(), Has.Some.Contains("/api/aufgaben/{guid}/signale/{schluessel}"), "die Vorlage statt des Pfads");
    }

    private static void PruefeAbweisung(List<string> abweichungen, string element, Rohantwort antwort, int status, string code)
    {
        var istRichtig = antwort.Status == status && AufgabeLesen.Text(antwort) == $"{{\"fehler\":\"{code}\"}}";
        if (!istRichtig)
        {
            abweichungen.Add($"{element}: {antwort.Status} {AufgabeLesen.Text(antwort)}");
        }
    }
}
