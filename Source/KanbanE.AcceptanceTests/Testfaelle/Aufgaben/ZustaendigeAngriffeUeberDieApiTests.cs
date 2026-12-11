using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// Angriffsmatrix I0106, Zeilen A, P, H (Linie L2 roh): Ausweis, Herkunft, Methode, Körper, Reihenfolge, Kürzel im Pfad, Protokoll — gegen das echte
// Programm mit wörtlichem Request-Target. Jede Abweisung lässt Stand, Zuständige und Historie unverändert.
[TestFixture]
[Category("Akzeptanz")]
public sealed class ZustaendigeAngriffeUeberDieApiTests
{
    private const string Marke = "Marke-Name-106";

    [Test]
    public async Task A1_A2_A3_A4_A5_A6_A9_Wenn_Ausweis_Herkunft_Methode_oder_Koerper_nicht_stimmen_dann_abgewiesen_ohne_zu_schreiben()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync();
        var mi = await fall.MiAsync();
        var key = await fall.GegebenMiHatEinenKeyAsync();
        var weg = AufgabeLesen.Zustaendigenweg(fall.Login, "entw");
        var pflicht = await fall.GegebenJbStehtUnterPasswortpflichtAsync();

        var ohneSitzung = new[]
        {
            await fall.WennZustaendigeGesetztWirdAsync(null, fall.Login, "entw"), await fall.WennZustaendigeEntferntWirdAsync(null, Guid.NewGuid(), "MI"),
            await fall.WennZustaendigeGesetztWirdAsync(null, fall.Login, "%FF"), await fall.WennZustaendigeGesetztWirdAsync(null, fall.Login, new string('a', 1000)),
            await fall.WennHerkunftGerufenWirdAsync("PUT", null, $"{AufgabeLesen.Pfadanfang}abc/zustaendige/MI", ["Content-Type: text/plain"], new string('x', 1024 * 1024)),
            await fall.WennHerkunftGerufenWirdAsync("DELETE", "__Host-kanbanE-sitzung=kaputt", weg)
        };
        var mitKey = new[]
        {
            await fall.WennZustaendigeGesetztWirdAsync(null, fall.Login, "%FF", "Authorization: " + key),
            await fall.WennZustaendigeEntferntWirdAsync(null, Guid.NewGuid(), "MI", "Authorization: " + key)
        };
        var mitSitzungVerglichen = new[]
        {
            await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "%FF"), await fall.WennZustaendigeEntferntWirdAsync(mi, Guid.NewGuid(), "MI")
        };
        var unterPflicht = new[]
        {
            await fall.WennZustaendigeGesetztWirdAsync(pflicht, fall.Login, "entw"), await fall.WennZustaendigeEntferntWirdAsync(pflicht, Guid.NewGuid(), "MI")
        };
        var fremdeHerkunft = new[]
        {
            await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "entw", "Origin: https://boese.example"),
            await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "entw", "Origin: null"),
            await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "entw", "Origin: https://127.0.0.1:1"),
            await fall.WennZustaendigeEntferntWirdAsync(mi, fall.Login, "mi", "Sec-Fetch-Site: cross-site"),
            await fall.WennZustaendigeEntferntWirdAsync(mi, fall.Login, "mi", "Sec-Fetch-Site: same-site")
        };
        var methoden = new List<Rohantwort>();
        foreach (var methode in new[] { "GET", "HEAD", "POST", "PATCH", "OPTIONS" })
        {
            methoden.Add(await fall.WennHerkunftGerufenWirdAsync(methode, mi, weg));
        }

        methoden.Add(await fall.WennHerkunftGerufenWirdAsync("POST", mi, weg, ["X-HTTP-Method-Override: PUT"], ""));
        methoden.Add(await fall.WennHerkunftGerufenWirdAsync("POST", mi, weg, ["X-HTTP-Method-Override: DELETE"], ""));
        methoden.Add(await fall.WennHerkunftGerufenWirdAsync("POST", mi, weg + "?_method=DELETE", [], ""));
        var ohneKuerzel = new[]
        {
            await fall.WennHerkunftGerufenWirdAsync("PUT", mi, $"{AufgabeLesen.Pfadanfang}{fall.Login}/zustaendige"),
            await fall.WennHerkunftGerufenWirdAsync("DELETE", mi, $"{AufgabeLesen.Pfadanfang}{fall.Login}/zustaendige"),
            await fall.WennHerkunftGerufenWirdAsync("PUT", mi, $"{AufgabeLesen.Pfadanfang}{fall.Login}/zustaendige/", ["Content-Type: application/json"], """{"zustaendige":["ck"]}"""),
            await fall.WennHerkunftGerufenWirdAsync("PUT", mi, $"{AufgabeLesen.Pfadanfang}{fall.Login}/zustaendige", ["Content-Type: application/json"], """{"zustaendige":["ck"]}""")
        };
        var koerper = new[]
        {
            await fall.WennHerkunftGerufenWirdAsync("PUT", mi, weg, ["Content-Type: application/json"], "x"),
            await fall.WennHerkunftGerufenWirdAsync("PUT", mi, weg, ["Content-Type: application/json"], "{}"),
            await fall.WennHerkunftGerufenWirdAsync("PUT", mi, weg, ["Content-Type: application/json"], """{"zustaendige":["ck"]}"""),
            await fall.WennHerkunftGerufenWirdAsync("PUT", mi, weg, ["Content-Type: application/json"], """{"personId":7,"version":1}"""),
            await fall.WennHerkunftGerufenWirdAsync("DELETE", mi, weg, [], "x"),
            await fall.WennHerkunftGerufenWirdAsync("PUT", mi, weg, ["Content-Type: application/json"], new string('x', 16 * 1024))
        };
        var kopfZuGross = await fall.WennNurDerKopfAngekuendigtWirdAsync(mi, weg, 16_385, "PUT");
        var chunkZuGross = await fall.WennEinUnendlicherChunkAnDenWegKommtAsync(mi, weg, 1024 * 1024, "PUT");

        foreach (var antwort in ohneSitzung)
        {
            AufgabeLesen.DannWurdeRohAbgewiesen(antwort, 401, "anmeldung.erforderlich");
        }

        Assert.That(ohneSitzung.Select(antwort => AufgabeLesen.Text(antwort)).Distinct().Count(), Is.EqualTo(1), "byte-gleich über alle Varianten");
        for (var index = 0; index < mitKey.Length; index++)
        {
            AufgabeLesen.DannAntwortetDerKeyWieDieSitzung(mitKey[index], mitSitzungVerglichen[index], "I0031: der Key kommt durch die Tür, die Abweisung wie bei der Sitzung");
        }

        foreach (var antwort in unterPflicht)
        {
            AufgabeLesen.DannWurdeRohAbgewiesen(antwort, 403, "passwort.wechsel-erforderlich");
        }

        foreach (var antwort in fremdeHerkunft)
        {
            Assert.That((antwort.Status, AufgabeLesen.Text(antwort)), Is.EqualTo((403, "{\"fehler\":\"herkunft.unzulaessig\"}")));
        }

        Assert.That(methoden.Select(antwort => antwort.Status), Is.All.AnyOf(404, 405), "keine andere Methode schreibt");
        Assert.That(methoden.SelectMany(antwort => antwort.Kopfzeilen), Has.None.StartsWith("access-control-allow"));
        Assert.That(ohneKuerzel.Select(antwort => antwort.Status), Is.All.AnyOf(404, 405), "kein Sammelweg, kein Weg ohne Kürzel");
        foreach (var antwort in koerper)
        {
            AufgabeLesen.DannWurdeRohAbgewiesen(antwort, 400, "anfrage.ungueltig");
            Assert.That(antwort.Kopfzeilen, Does.Contain("cache-control: no-store").And.Contain("x-content-type-options: nosniff"));
        }

        var zuGross = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, weg, ["Content-Type: application/json"], new string('x', 16 * 1024 + 1));
        AufgabeLesen.DannWurdeRohAbgewiesen(zuGross, 413, "anfrage.zu-gross");
        Assert.That(kopfZuGross, Does.StartWith("HTTP/1.1 413 "), "Content-Length über 16 KiB ohne Lesen");
        Assert.That(chunkZuGross, Does.StartWith("HTTP/1.1 413 "), "chunked 1 MiB");
        Assert.That(await fall.ZustaendigenbestandVonAsync(fall.Login), Is.EqualTo("1|1|0|1"), "weder Stand noch Zeile noch Historie");
        Assert.That(await fall.ZustaendigeKuerzelVonAsync(fall.Login), Is.EqualTo("mi"));
        var leer = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, weg, ["Content-Length: 0"]);
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(leer, 2, "entw|Entwickler|false", "mi|Mira Imhof|false");

        var handelnder = await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "ck?wer=sa&benutzerId=1&kuerzel=entw", "X-KanbanE-Wer: sa", "X-Forwarded-User: sa");
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(handelnder, 3, "ck|Clara Kentner|false", "entw|Entwickler|false", "mi|Mira Imhof|false");
        Assert.That(await fall.ZustaendigenhistorieVonAsync(fall.Login), Does.EndWith($"|{await fall.BenutzerIdAsync("mi")}|{await fall.PersonIdAsync("mi")}|mi"),
            "A9: Handelnder ist die Sitzung, Kopf und Abfrage ohne Wirkung");
    }

    [Test]
    public async Task A5_Wenn_mehrere_Pruefungen_zugleich_scheitern_dann_gilt_die_feste_Reihenfolge_Ausweis_Kennung_Kuerzel_Koerper_Aufgabe()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync();
        var mi = await fall.MiAsync();
        var einMiB = new string('x', 1024 * 1024);

        var ohneAusweisUndKaputt = await fall.WennHerkunftGerufenWirdAsync("PUT", null, $"{AufgabeLesen.Pfadanfang}abc/zustaendige/MI", ["Content-Type: application/json"], einMiB);
        var kennungKaputt = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, $"{AufgabeLesen.Pfadanfang}abc/zustaendige/MI", ["Content-Type: application/json"], einMiB);
        var kuerzelUndKoerper = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, AufgabeLesen.Zustaendigenweg(fall.Login, "MI"), ["Content-Type: application/json"], einMiB);
        var kuerzelAnUnbekannter = await fall.WennZustaendigeGesetztWirdAsync(mi, Guid.NewGuid(), "MI");
        var kuerzelAnFremder = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, AufgabeLesen.Zustaendigenweg(fall.Gehalt, "MI"), ["Content-Type: application/json"], "{}");
        var gueltigMitMiBAnUnbekannter = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, AufgabeLesen.Zustaendigenweg(Guid.NewGuid(), "entw"), ["Content-Type: application/json"], einMiB);
        var gueltigMitKleinemKoerperAnFremder = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, AufgabeLesen.Zustaendigenweg(fall.Gehalt, "entw"), ["Content-Type: application/json"], "{}");

        AufgabeLesen.DannWurdeRohAbgewiesen(ohneAusweisUndKaputt, 401, "anmeldung.erforderlich");
        AufgabeLesen.DannWurdeRohAbgewiesen(kennungKaputt, 400, "aufgabe.ungueltig");
        AufgabeLesen.DannWurdeRohAbgewiesen(kuerzelUndKoerper, 400, "zustaendige.ungueltig");
        AufgabeLesen.DannWurdeRohAbgewiesen(kuerzelAnUnbekannter, 400, "zustaendige.ungueltig");
        AufgabeLesen.DannWurdeRohAbgewiesen(kuerzelAnFremder, 400, "zustaendige.ungueltig");
        AufgabeLesen.DannWurdeRohAbgewiesen(gueltigMitMiBAnUnbekannter, 413, "anfrage.zu-gross");
        AufgabeLesen.DannWurdeRohAbgewiesen(gueltigMitKleinemKoerperAnFremder, 400, "anfrage.ungueltig");
        Assert.That(await fall.ZustaendigenbestandVonAsync(fall.Gehalt), Is.EqualTo("1|0|0|1"));
    }

    [Test]
    public async Task P1_P2_P3_P4_P5_P6_P8_Wenn_das_Kuerzel_im_Pfad_kaputt_ist_dann_400_ungueltig_und_nie_eine_andere_Person()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync();
        var mi = await fall.MiAsync();
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "entw"), 2, "entw|Entwickler|false", "mi|Mira Imhof|false");
        var personen = await fall.PersonenanzahlAsync();
        var ungueltig = new[]
        {
            "e%256Etw", "e%25256Etw", "%2565ntw", "entw%2F", "entw%2Fx", "%2Fentw", "entw%2F..%2Fck", "%2F",
            "entw%20", "entw+", "%20entw", "entw%09", "entw%0A", "entw%0D%0A", "entw%C2%A0", "entw%E2%80%8B", "entw%3F", "entw%23",
            "MI", "Mi", "ENTW", "Entw", "%EF%BD%85ntw", "%D0%B5ntw", "entw%CC%81", "%C4%B1k", "%C5%BFk", "%E2%84%AAk",
            "abcdefghi", "a-", "-a", "_x", "a.b", new string('a', 1000),
            "%ED%A0%BD", "entw%ED%B8%80", "%F0%9F%98", "%FF", "%C0%AF", "%E0%80%AE", "%", "%G1", "%u0065ntw"
        };

        var abweichungen = new List<string>();
        foreach (var aufgabe in new[] { fall.Login, fall.Zweite })
        {
            foreach (var kuerzel in ungueltig)
            {
                PruefeAbweisung(abweichungen, $"PUT {kuerzel}", await fall.WennZustaendigeGesetztWirdAsync(mi, aufgabe, kuerzel), 400, "zustaendige.ungueltig");
                PruefeAbweisung(abweichungen, $"DELETE {kuerzel}", await fall.WennZustaendigeEntferntWirdAsync(mi, aufgabe, kuerzel), 400, "zustaendige.ungueltig");
            }
        }

        foreach (var kuerzel in new[] { "a", "1", "x0001" })
        {
            PruefeAbweisung(abweichungen, $"PUT {kuerzel}", await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Zweite, kuerzel), 400, "zustaendige.unbekannt");
        }

        Assert.That(abweichungen, Is.Empty);
        Assert.That(await fall.ZustaendigenbestandVonAsync(fall.Login), Is.EqualTo("2|2|1|2"), "entw bleibt zuständig (P3), nichts kam hinzu");
        Assert.That(await fall.ZustaendigenbestandVonAsync(fall.Zweite), Is.EqualTo("1|0|0|1"));
        Assert.That(await fall.PersonenanzahlAsync(), Is.EqualTo(personen), "kein Aufruf legt eine Person an");
        var abgelaufen = await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Zweite, "%00");
        Assert.That(abgelaufen.Status, Is.AnyOf(400, 404), "%00 weist schon Kestrel ab, nie 500");
        var zuLang = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, AufgabeLesen.Zustaendigenweg(fall.Zweite, new string('a', 9000)));
        Assert.That(zuLang.Status, Is.AnyOf(400, 414, 431), "Request-Line über 8 KiB: von Kestrel abgewiesen, nie 500");
        Assert.That(await fall.ZustaendigenbestandVonAsync(fall.Zweite), Is.EqualTo("1|0|0|1"));

        // Positivkontrolle: dieselben Kürzel in gültiger Form wirken.
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Zweite, "%65ntw"), 2, "entw|Entwickler|false");
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Zweite, "e%6Etw"), 2, "entw|Entwickler|false");
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Zweite, "acht8888"), 3, "acht8888|Achtzeichen|false",
            "entw|Entwickler|false");
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Zweite, "ck?kuerzel=pk&x=1"), 4, "acht8888|Achtzeichen|false",
            "ck|Clara Kentner|false", "entw|Entwickler|false");
        var grossWeg = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, $"/API/AUFGABEN/{fall.Zweite.ToString().ToUpperInvariant()}/ZUSTAENDIGE/vl");
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(grossWeg, 5, "acht8888|Achtzeichen|false", "ck|Clara Kentner|false", "entw|Entwickler|false", "vl|Vincent Lohr|false");
        AufgabeLesen.DannWurdeRohAbgewiesen(await fall.WennHerkunftGerufenWirdAsync("PUT", mi, $"/API/AUFGABEN/{fall.Zweite}/ZUSTAENDIGE/ENTW"), 400, "zustaendige.ungueltig");
    }

    [Test]
    public async Task P7_P8_Wenn_Punktsegmente_oder_leere_Abschnitte_im_Pfad_stehen_dann_wirkt_nur_die_aufgeloeste_Route_und_nie_an_einer_fremden_Aufgabe()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync();
        var mi = await fall.MiAsync();
        var login = fall.Login;
        var gehalt = fall.Gehalt;
        string[] keinWeg =
        [
            AufgabeLesen.Zustaendigenweg(login, ".."), AufgabeLesen.Zustaendigenweg(login, "%2e%2e"), AufgabeLesen.Zustaendigenweg(login, "."),
            AufgabeLesen.Zustaendigenweg(login, "entw/.."), $"{AufgabeLesen.Pfadanfang}{login}/zustaendige/", $"{AufgabeLesen.Pfadanfang}{login}/zustaendige//entw"
        ];
        string[] anGehalt =
        [
            $"{AufgabeLesen.Pfadanfang}{login}/../{gehalt}/zustaendige/entw", $"{AufgabeLesen.Pfadanfang}{login}/%2e%2e/{gehalt}/zustaendige/entw",
            $"{AufgabeLesen.Pfadanfang}{gehalt}/../{login}/../{gehalt}/zustaendige/entw"
        ];
        // Ein Punktsegment erreicht nie das Routing (R00118): auch die Ziele, die Kestrel auf eine gültige Route auflösen würde, bekommen 400.
        (string Ziel, string Person)[] aufgeloest =
        [
            (AufgabeLesen.Zustaendigenweg(login, "./entw"), "entw"), (AufgabeLesen.Zustaendigenweg(login, "entw/../ck"), "ck"),
            (AufgabeLesen.Zustaendigenweg(login, "../zustaendige/vl"), "vl"), ($"{AufgabeLesen.Pfadanfang}{gehalt}/../{login}/zustaendige/pk", "pk")
        ];
        var ohneWeg = new List<Rohantwort>();
        foreach (var ziel in keinWeg)
        {
            ohneWeg.Add(await fall.WennHerkunftGerufenWirdAsync("PUT", mi, ziel));
        }

        var fremd = new List<Rohantwort>();
        foreach (var ziel in anGehalt)
        {
            fremd.Add(await fall.WennHerkunftGerufenWirdAsync("PUT", mi, ziel));
        }

        var abfrage = await fall.WennZustaendigeGesetztWirdAsync(mi, login, "entw?kuerzel=acht8888");
        var schraegstrich = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, AufgabeLesen.Zustaendigenweg(login, "xy/"));

        for (var nummer = 0; nummer < ohneWeg.Count; nummer++)
        {
            var hatPunktsegment = System.Text.RegularExpressions.Regex.IsMatch(keinWeg[nummer], @"/(\.|%2[eE]){1,2}(/|$)");
            if (hatPunktsegment)
            {
                AufgabeLesen.DannWurdeRohAbgewiesen(ohneWeg[nummer], 400, "pfad.ungueltig");
            }
            else
            {
                Assert.That(ohneWeg[nummer].Status, Is.AnyOf(400, 404, 405), "kein Weg auf irgendeine Person: " + keinWeg[nummer]);
            }
        }

        foreach (var antwort in fremd)
        {
            AufgabeLesen.DannWurdeRohAbgewiesen(antwort, 400, "pfad.ungueltig");
        }

        Assert.That(await fall.ZustaendigeKuerzelVonAsync(login), Is.EqualTo("entw,mi"), "die Abfrage ändert nicht die Person: nur entw kam hinzu");
        Assert.That(abfrage.Status, Is.EqualTo(200));
        Assert.That(schraegstrich.Status, Is.AnyOf(400, 404, 405), "xy/ wirkt nie auf eine andere Person");
        var kuerzelVorDenPunktzielen = await fall.ZustaendigeKuerzelVonAsync(login);
        foreach (var (ziel, person) in aufgeloest)
        {
            var antwort = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, ziel);
            AufgabeLesen.DannWurdeRohAbgewiesen(antwort, 400, "pfad.ungueltig");
            Assert.That(await fall.ZustaendigeKuerzelVonAsync(login), Is.EqualTo(kuerzelVorDenPunktzielen), $"auch die aufgelöste Route für {person} wirkt nicht");
        }

        Assert.That(await fall.ZustaendigeKuerzelVonAsync(login), Is.EqualTo("entw,mi"), "nur die Abfrage-Probe wirkte (entw), kein Punktziel");
        Assert.That(await fall.ZustaendigenbestandVonAsync(gehalt), Is.EqualTo("1|0|0|1"), "nie ein Schreiben an Gehalt prüfen durch mi");
    }

    [Test]
    public async Task H4_H5_Wenn_Name_und_Kuerzel_eine_Marke_tragen_dann_steht_keine_im_Protokoll_nur_die_Vorlage()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        await fall.GegebenDiePersonAsync("mk106", Marke);
        var gesetzt = await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "mk106");

        await fall.WennZustaendigeEntferntWirdAsync(mi, fall.Login, "mk106");
        await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "Mk-106");
        await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "mk107");
        await fall.WennZustaendigeGesetztWirdAsync(jb, fall.Login, "mk106");
        await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Gehalt, "mk106");
        await fall.WennZustaendigeGesetztWirdAsync(null, fall.Login, "mk106");
        await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "mk106", "Origin: https://boese.example");
        await fall.WennHerkunftGerufenWirdAsync("GET", mi, AufgabeLesen.Zustaendigenweg(fall.Login, "Mk-106"));
        await fall.WennHerkunftGerufenWirdAsync("PUT", mi, AufgabeLesen.Zustaendigenweg(fall.Login, "mk106"), ["Content-Type: text/plain"], "x");
        await fall.WennHerkunftGerufenWirdAsync("PUT", mi, $"{AufgabeLesen.Pfadanfang}{fall.Login}/ZUSTAENDIGE/mk106/Mk-106");

        Assert.That(gesetzt.Status, Is.EqualTo(200));
        Assert.That(AufgabeLesen.Text(gesetzt), Does.Contain(Marke), "Positivkontrolle: die Marke steht im gespeicherten Wert");
        var zeilen = await fall.Zustaendigenzeilen(2);
        Assert.That(zeilen, Has.Count.EqualTo(2), "H5: je Änderung eine Zeile mit Person per Id");
        var protokoll = fall.GanzesProtokoll();
        Assert.That(protokoll.Where(zeile => zeile.Contains("arke-Name", StringComparison.Ordinal)), Is.Empty, "nie der Name");
        Assert.That(protokoll.Where(zeile => zeile.Contains("mk106", StringComparison.OrdinalIgnoreCase) || zeile.Contains("mk107", StringComparison.OrdinalIgnoreCase)
            || zeile.Contains("Mk-106", StringComparison.OrdinalIgnoreCase)), Is.Empty, "nie das Kürzel, auch nicht im Pfad der Abweisungen");
        Assert.That(protokoll, Has.Some.Contains("/api/aufgaben/{guid}/zustaendige/{kuerzel}"), "die Vorlage statt des Pfads (H4)");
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
