using System.Diagnostics;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards.Rechte;

[TestFixture]
[Category("Akzeptanz")]
public sealed class RechteApiTests
{
    private const string Board = Rechtevergabe.Board;

    [Test]
    public async Task Wenn_mi_drei_Kollegen_Rechte_gibt_und_tk_entzieht_dann_sieht_tk_das_Board_nicht_mehr_und_die_Historie_nennt_alles()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();

        Assert.That((await vergabe.WennGibtAsync("mi", "jb", "eingeladen")).Status, Is.EqualTo(200));
        Assert.That((await vergabe.WennGibtAsync("mi", "tk", "bearbeiten")).Status, Is.EqualTo(200));
        Assert.That((await vergabe.WennGibtAsync("mi", "ab", "administrator")).Status, Is.EqualTo(200));
        Assert.That(await vergabe.UmschalterVonAsync("tk"), Does.Contain(Board), "Positivkontrolle: tk sieht das Board vor dem Entzug");
        var entzogen = await vergabe.WennEntziehtAsync("mi", "tk");

        Assert.That(entzogen.Status, Is.EqualTo(204));
        var jb = await vergabe.WennDasBoardLiestAsync("jb");
        Assert.That(jb.Status, Is.EqualTo(200));
        Assert.That(RechteApi.Felder(jb)["recht"], Is.EqualTo("eingeladen"));
        Rechtevergabe.DannAbgewiesen(await vergabe.WennDasBoardLiestAsync("tk"), 404, "board.nicht-gefunden", "tk nach Entzug");
        Assert.That(await vergabe.UmschalterVonAsync("tk"), Does.Not.Contain(Board));
        Assert.That((await vergabe.WennGibtAsync("ab", "fr", "eingeladen")).Status, Is.EqualTo(200), "ab verwaltet mit");
        Assert.That((await vergabe.WennEntziehtAsync("ab", "fr")).Status, Is.EqualTo(204));
        var ereignisse = await vergabe.RechtereignisseAsync();
        Assert.That(ereignisse.Take(4).Select(e => (e.Art, e.AlteStufe, e.NeueStufe, e.Ziel, e.Handelnder)), Is.EqualTo(new[]
        {
            ("recht.gewaehrt", (string?)null, (string?)"eingeladen", "jb", "mi"),
            ("recht.gewaehrt", null, "bearbeiten", "tk", "mi"),
            ("recht.gewaehrt", null, "administrator", "ab", "mi"),
            ("recht.entzogen", "bearbeiten", null, "tk", "mi")
        }));
        Assert.That(await Testumgebung.Rechtebestand.AlleEreigniswerteAsync(vergabe.Verbindung), Does.Not.Contain("kuerzel"),
            "Ziele stehen als Benutzer-Id, nie als Kürzel");
        Assert.That(await Testumgebung.Rechtebestand.AlleEreigniswerteAsync(vergabe.Verbindung), Does.Not.Contain(Rechtevergabe.MarkeAnmeldename));
    }

    [Test]
    public async Task Wenn_jeder_Akteur_liest_setzt_und_entzieht_dann_weist_kanbanE_in_der_festen_Reihenfolge_ab_und_aendert_nichts()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("tk", "bearbeiten");
        await vergabe.GegebenHatAsync("jb", "eingeladen");
        var keyVonMi = await vergabe.KeyVonAsync("mi");
        var vorher = await vergabe.ZustandAsync();
        var unbekanntesBoard = await vergabe.SendeAsync(RechteApi.Liste("board-gibt-es-nicht", vergabe.Cookie("fr")));

        foreach (var (name, anfrage) in Je_Weg(Board, "fr", null))
        {
            Rechtevergabe.DannAbgewiesen(await vergabe.SendeAsync(anfrage), 401, "anmeldung.erforderlich", "ohne Sitzung " + name);
        }

        foreach (var (name, anfrage) in Je_Weg(Board, "fr", null))
        {
            // I0046 (ADR-0101): Lesen bleibt Sitzung; Setzen und Entziehen bedient der Key als eigene Person wie die Sitzung (Körper „{“ ⇒ 400, das Ziel „fr“ hat kein Recht ⇒ 204 ohne Wirkung).
            var mitKey = anfrage with { Autorisierung = keyVonMi, Inhalt = anfrage.Inhalt is null ? null : "{" };
            var mitSitzung = anfrage with { Cookie = vergabe.Cookie("mi"), Inhalt = mitKey.Inhalt };
            if (name == "GET")
            {
                Rechtevergabe.DannAbgewiesen(await vergabe.SendeAsync(mitKey), 403, "anmeldung.sitzung-erforderlich", "Key " + name);
                Rechtevergabe.DannAbgewiesen(await vergabe.SendeAsync(mitKey with { Cookie = vergabe.Cookie("mi") }), 403, "anmeldung.sitzung-erforderlich", "Key mit Cookie " + name);
                continue;
            }

            var keyAntwort = await vergabe.SendeAsync(mitKey);
            var sitzungAntwort = await vergabe.SendeAsync(mitSitzung);
            Assert.That((keyAntwort.Status, keyAntwort.Inhalt), Is.EqualTo((sitzungAntwort.Status, sitzungAntwort.Inhalt)), "Key wie Sitzung " + name);
            Assert.That(keyAntwort.Status, Is.AnyOf(400, 204), "Key " + name);
        }

        foreach (var (name, anfrage) in Je_Weg(Board, "fr", vergabe.Cookie("fr")))
        {
            var antwort = await vergabe.SendeAsync(anfrage);
            Rechtevergabe.DannAbgewiesen(antwort, 404, "board.nicht-gefunden", "fr " + name);
            Assert.That(antwort.Inhalt, Is.EqualTo(unbekanntesBoard.Inhalt));
        }

        foreach (var wer in new[] { "tk", "jb" })
        {
            foreach (var (name, anfrage) in Je_Weg(Board, "fr", vergabe.Cookie(wer)))
            {
                Rechtevergabe.DannAbgewiesen(await vergabe.SendeAsync(anfrage with { Inhaltstyp = "text/plain", Inhalt = anfrage.Inhalt is null ? null : "{" }),
                    403, "recht.fehlt", $"{wer} {name}");
            }
        }

        var mi = vergabe.Cookie("mi");
        Rechtevergabe.DannAbgewiesen(await vergabe.SendeAsync(RechteApi.Setze(Board, "fr", "stufe=administrator", mi, "application/x-www-form-urlencoded")),
            415, "anfrage.kein-json");
        foreach (var koerper in new[] { """{"stufe":3}""", """{"stufe":null}""", """{"stufe":"Administrator"}""" })
        {
            Rechtevergabe.DannAbgewiesen(await vergabe.SendeAsync(RechteApi.Setze(Board, "fr", koerper, mi)), 400, "stufe.ungueltig", koerper);
        }

        foreach (var koerper in new[] { """{"stufe":"eingeladen","kuerzel":"tk"}""", """{"stufe":"eingeladen","stufe":"administrator"}""", "{" })
        {
            Rechtevergabe.DannAbgewiesen(await vergabe.SendeAsync(RechteApi.Setze(Board, "fr", koerper, mi)), 400, "anfrage.ungueltig", koerper);
        }

        var unbekannt = await vergabe.SendeAsync(RechteApi.Setze(Board, "zz87zz", RechteApi.Stufe("eingeladen"), mi));
        Rechtevergabe.DannAbgewiesen(unbekannt, 404, "benutzer.unbekannt", "zz87zz");
        // Ein Punktsegment (%2e%2e) erreicht den Rechteweg nie (R00118): 400 pfad.ungueltig, nichts ändert sich.
        // Kestrel weist ein Nullzeichen im Pfad selbst mit 400 ab.
        foreach (var punktsegment in new[] { "%2e%2e", "..", "%2e", "jb%00" })
        {
            var antwort = await vergabe.SendeAsync(RechteApi.Setze(Board, punktsegment, RechteApi.Stufe("eingeladen"), mi));
            var weistKestrelAb = punktsegment.Contains("%00", StringComparison.Ordinal);
            Assert.That(antwort.Status, Is.EqualTo(400), $"{punktsegment}: Punktsegment 400 pfad.ungueltig, Nullzeichen 400 von Kestrel");
            if (!weistKestrelAb)
            {
                Assert.That(antwort.Inhalt, Is.EqualTo("{\"fehler\":\"pfad.ungueltig\"}"), punktsegment);
            }
        }

        foreach (var kuerzel in new[] { "JB", "..%2F", "abcdefghi", "jb%0a", "jb'--", "marke-kuerzel-87", "%C3%9F", "j%20b" })
        {
            var antwort = await vergabe.SendeAsync(RechteApi.Setze(Board, kuerzel, RechteApi.Stufe("eingeladen"), mi));
            Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), kuerzel);
            var entzug = await vergabe.SendeAsync(RechteApi.Entziehe(Board, kuerzel, mi));
            Assert.That((entzug.Status, entzug.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), "DELETE " + kuerzel);
        }

        Rechtevergabe.DannAbgewiesen(await vergabe.WennGibtAsync("mi", "sa", "eingeladen"), 409, "recht.superadmin");
        Rechtevergabe.DannAbgewiesen(await vergabe.WennEntziehtAsync("mi", "sa"), 409, "recht.superadmin");
        Rechtevergabe.DannAbgewiesen(await vergabe.WennGibtAsync("mi", "mi", "bearbeiten"), 409, "recht.letzter-administrator");
        Rechtevergabe.DannAbgewiesen(await vergabe.WennEntziehtAsync("sa", "mi"), 409, "recht.letzter-administrator");

        Assert.That(await vergabe.ZustandAsync(), Is.EqualTo(vorher));
        Assert.That((await vergabe.WennGibtAsync("mi", "fr", "eingeladen")).Status, Is.EqualTo(200), "Positivkontrolle");
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_Koerper_1024_oder_1025_Byte_hat_dann_gilt_er_bzw_wird_vor_dem_Puffern_abgewiesen(bool gestueckelt)
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        var mi = vergabe.Cookie("mi");
        var kern = RechteApi.Stufe("eingeladen");
        var genau1024 = kern[..^1] + new string(' ', 1024 - kern.Length) + "}";
        var genau1025 = kern[..^1] + new string(' ', 1025 - kern.Length) + "}";
        var vorher = await vergabe.ZustandAsync();

        var zuGross = await vergabe.SendeAsync(RechteApi.Setze(Board, "jb", genau1025, mi, gestueckelt: gestueckelt));
        var zuGrossOhneJson = await vergabe.SendeAsync(RechteApi.Setze(Board, "jb", new string('x', 1025), mi, gestueckelt: gestueckelt));
        var zuGrossOhneJsonTyp = await vergabe.SendeAsync(RechteApi.Setze(Board, "jb", new string('x', 1025), mi, "text/plain", gestueckelt));

        Rechtevergabe.DannAbgewiesen(zuGross, 413, "anfrage.zu-gross");
        Rechtevergabe.DannAbgewiesen(zuGrossOhneJson, 413, "anfrage.zu-gross", "413 vor 400");
        Rechtevergabe.DannAbgewiesen(zuGrossOhneJsonTyp, 415, "anfrage.kein-json", "415 vor 413");
        Assert.That(await vergabe.ZustandAsync(), Is.EqualTo(vorher));
        var gerade = await vergabe.SendeAsync(RechteApi.Setze(Board, "jb", genau1024, mi, gestueckelt: gestueckelt));
        Assert.That(gerade.Status, Is.EqualTo(200), gerade.Inhalt);
    }

    [Test]
    public async Task Wenn_mi_die_Rechte_liest_dann_genau_die_Felder_in_der_Reihenfolge_und_Setzen_nennt_vorher()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("ab", "administrator");
        await vergabe.GegebenHatAsync("tk", "bearbeiten");
        await vergabe.GegebenHatAsync("jb", "eingeladen");

        var liste = await vergabe.WennLiestAsync("mi");

        Assert.That(liste.Status, Is.EqualTo(200));
        Assert.That(RechteApi.Felder(liste).Keys, Is.EquivalentTo(new[] { "board", "rechte" }));
        var rechte = RechteApi.Rechte(liste);
        Assert.That(rechte.Select(r => (r["name"], r["kuerzel"], r["stufe"], r["ich"])), Is.EqualTo(new[]
        {
            ("Anna Berg", "ab", "administrator", "False"),
            ("Mira Imhof", "mi", "administrator", "True"),
            ("Jonas Bauer", "jb", "eingeladen", "False"),
            ("Tom Kraus", "tk", "bearbeiten", "False")
        }));
        Assert.That(rechte.Select(r => r.Keys.Order()), Is.All.EqualTo(new[] { "ich", "kuerzel", "name", "seit", "stufe" }));
        Assert.That(liste.Inhalt, Does.Not.Contain(Rechtevergabe.MarkeAnmeldename));
        var alsSuperadmin = RechteApi.Rechte(await vergabe.WennLiestAsync("sa"));
        Assert.That(alsSuperadmin.Select(r => r["kuerzel"]), Is.EqualTo(new[] { "ab", "mi", "jb", "tk" }));

        var gleich = await vergabe.WennGibtAsync("mi", "jb", "eingeladen");
        Assert.That(RechteApi.Felder(gleich)["vorher"], Is.EqualTo("eingeladen"));
        Assert.That(RechteApi.Felder(gleich)["seit"], Is.EqualTo(rechte[2]["seit"]), "gleiche Stufe behält Seit");
        var herab = await vergabe.WennGibtAsync("mi", "tk", "eingeladen");
        Assert.That(RechteApi.Felder(herab)["vorher"], Is.EqualTo("bearbeiten"));
        var neu = await vergabe.WennGibtAsync("mi", "fr", "eingeladen");
        Assert.That(RechteApi.Felder(neu).Keys, Is.EquivalentTo(new[] { "kuerzel", "name", "stufe", "seit", "vorher" }));
        Assert.That(RechteApi.Felder(neu)["vorher"], Is.Empty, "vorher ist null bei neuer Vergabe");
        Assert.That((await vergabe.WennEntziehtAsync("mi", "jk")).Status, Is.EqualTo(204), "ohne Zeile still");
        Assert.That((await vergabe.RechtereignisseAsync()).Select(e => e.Art).TakeLast(2), Is.EqualTo(new[] { "recht.geaendert", "recht.gewaehrt" }));
    }

    [Test]
    public async Task Wenn_tk_das_Recht_verliert_dann_endet_sein_offener_Strom_sofort_und_jb_hoert_weiter()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("tk", "bearbeiten");
        await vergabe.GegebenHatAsync("jb", "eingeladen");

        await vergabe.LiesStromAsync("jb", async liesJb =>
        {
            await vergabe.LiesStromAsync("tk", async liesTk =>
            {
                Assert.That((await vergabe.WennGibtAsync("mi", "tk", "eingeladen")).Status, Is.EqualTo(200));
                Assert.That((await liesTk())?.Art, Is.EqualTo("recht.geaendert"), "Herabstufung beendet nichts");
                Assert.That((await liesJb())?.Art, Is.EqualTo("recht.geaendert"));

                var uhr = Stopwatch.StartNew();
                Assert.That((await vergabe.WennEntziehtAsync("mi", "tk")).Status, Is.EqualTo(204));
                var schluss = await liesTk();
                var ende = await liesTk();
                uhr.Stop();

                Assert.That(schluss, Is.EqualTo(new Stromrahmen("zugriff.beendet", """{"grund":"recht"}""")));
                Assert.That(ende, Is.Null, "danach ist der Strom zu");
                Assert.That(uhr.Elapsed, Is.LessThan(TimeSpan.FromSeconds(1)), "nicht erst am Herzschlag (20 s)");
            });

            var beiJb = await liesJb();
            Assert.That(beiJb?.Art, Is.EqualTo("recht.entzogen"));
            Assert.That(beiJb?.Daten, Does.Not.Contain("kuerzel").And.Not.Contain("tk"));
            await vergabe.LegeBoardAnAsync("mi", "Folge");
            Assert.That((await vergabe.WennGibtAsync("mi", "fr", "eingeladen")).Status, Is.EqualTo(200));
            Assert.That((await liesJb())?.Art, Is.EqualTo("recht.gewaehrt"), "der Strom von jb bleibt offen");
        });
    }

    [Test]
    public async Task Wenn_Marken_in_Slug_Kuerzel_und_Koerper_stehen_dann_nennt_das_Protokoll_nur_Vorlagen()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        var mi = vergabe.Cookie("mi");

        await vergabe.SendeAsync(RechteApi.Liste("marke-slug-87", mi));
        await vergabe.SendeAsync(RechteApi.Setze(Board, "marke-kuerzel-87", """{"stufe":"marke-stufe-87"}""", mi));
        await vergabe.SendeAsync(RechteApi.Setze(Board, "info", RechteApi.Stufe("eingeladen"), mi));
        await vergabe.SendeAsync(RechteApi.Entziehe("marke-slug-87", "zz87zz", null));
        await vergabe.SendeAsync(RechteApi.Setze(Board, "jb", RechteApi.Stufe("eingeladen"), mi));
        await vergabe.Instanz.BeendeGeordnetAsync();

        // Die Anmeldung selbst nennt den Anmeldenamen (Bestand, anmeldung.angemeldet); jede andere Zeile darf ihn nie tragen.
        var zeilen = vergabe.Instanz.RoheDateizeilen().Where(zeile => !zeile.Contains("anmeldung.angemeldet", StringComparison.Ordinal)).ToArray();
        foreach (var marke in new[] { "marke-slug-87", "marke-kuerzel-87", "marke-stufe-87", "zz87zz", Rechtevergabe.MarkeAnmeldename, "Jonas Bauer" })
        {
            Assert.That(zeilen.Count(zeile => zeile.Contains(marke, StringComparison.Ordinal)), Is.Zero, marke);
        }

        var protokoll = vergabe.Instanz.Dateiprotokoll();
        var abgewiesen = protokoll.Where(zeile => zeile.Ereignis == "anfrage.abgewiesen").Select(zeile => zeile.Text("pfad")).ToArray();
        Assert.That(abgewiesen, Does.Contain("/api/boards/{slug}/rechte").And.Contain("/api/boards/{slug}/rechte/{kuerzel}"));
        Assert.That(abgewiesen, Does.Not.Contain("/api/boards/{slug}/info"), "Kürzel info ist kein Info-Weg");
        Assert.That(protokoll.Select(zeile => zeile.Text("grund")),
            Does.Contain("board-unbekannt").And.Contain("ungueltig").And.Contain("unbekannt"));
        Assert.That(protokoll.Any(zeile => zeile.Ereignis == "recht.gewaehrt" && zeile.Text("boardstufe") == "eingeladen"), Is.True);
    }

    [Test]
    public async Task Wenn_ein_Agent_die_Wege_nachliest_dann_steht_Lesen_nur_mit_Sitzung_und_Setzen_und_Entziehen_auch_mit_Key_darin()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();

        var wege = vergabe.Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.endpunkt")
            .Select(zeile => (Weg: $"{zeile.Text("methode")} {zeile.Text("pfad")}", Grenze: zeile.Text("zugangsgrenze"))).ToArray();

        Assert.That(wege.Length, Is.GreaterThanOrEqualTo(4), "Positivkontrolle: die Abtastung findet Wege");
        foreach (var (weg, grenze) in new[] { ("GET /api/boards/{slug}/rechte", "sitzung"), ("PUT /api/boards/{slug}/rechte/{kuerzel}", "auch-key"), ("DELETE /api/boards/{slug}/rechte/{kuerzel}", "auch-key") })
        {
            Assert.That(wege.Where(eintrag => eintrag.Weg == weg).Select(eintrag => eintrag.Grenze), Is.EqualTo(new[] { grenze }), weg);
        }

        var mi = vergabe.Cookie("mi");
        var methoden = new[]
        {
            await vergabe.SendeAsync(new Apianfrage(HttpMethod.Get, RechteApi.Einzelweg(Board, "jb"), Cookie: mi)),
            await vergabe.SendeAsync(new Apianfrage(HttpMethod.Post, RechteApi.Listenweg(Board), "{}", RechteApi.Json, mi)),
            await vergabe.SendeAsync(new Apianfrage(HttpMethod.Put, RechteApi.Listenweg(Board), "{}", RechteApi.Json, mi)),
            await vergabe.SendeAsync(new Apianfrage(HttpMethod.Patch, RechteApi.Einzelweg(Board, "jb"), "{}", RechteApi.Json, mi))
        };
        Assert.That(methoden.Select(antwort => antwort.Status), Is.All.AnyOf(404, 405));
    }

    // Angriffsmatrix I0087 Zeile A9: die Rechte-Wege tragen keine Freigabe für die Passwortpflicht (ADR-0045).
    [Test]
    public async Task Wenn_ein_Administrator_unter_der_Passwortpflicht_die_Rechte_Wege_ruft_dann_sperrt_jeder_mit_Sitzung_und_Key_und_nichts_aendert_sich()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("tk", "bearbeiten");
        var keyVonMi = await vergabe.KeyVonAsync("mi");
        var pflicht = new PasswortpflichtApi(vergabe.Instanz);
        Assert.That((await vergabe.WennLiestAsync("mi")).Status, Is.EqualTo(200), "Positivkontrolle: ohne Pflicht liest mi die Liste");
        await Testumgebung.Passwortpflichtsetzer.SetzeAsync(vergabe.Verbindung, "mira");
        Assert.That((await vergabe.SendeAsync(RechteApi.Liste(Board, vergabe.Cookie("mi")))).Status, Is.EqualTo(401),
            "Positivkontrolle: das Setzen der Pflicht löscht die Sitzungen von mi");
        var sitzung = await pflicht.MeldeAnAsync("mira", Rechtevergabe.Passwort);
        var vorher = await vergabe.ZustandAsync();

        foreach (var (name, anfrage) in Je_Weg(Board, "tk", sitzung))
        {
            var antwort = await vergabe.SendeAsync(anfrage with { Inhaltstyp = "text/plain", Inhalt = anfrage.Inhalt is null ? null : "{" });
            PasswortpflichtApi.PruefeGesperrt(antwort, "Sitzung " + name);
        }

        foreach (var (name, anfrage) in Je_Weg(Board, "tk", null))
        {
            var antwort = await vergabe.SendeAsync(anfrage with { Autorisierung = keyVonMi });
            var code = name == "GET" ? "anmeldung.sitzung-erforderlich" : "passwort.wechsel-erforderlich";
            Rechtevergabe.DannAbgewiesen(antwort, 403, code, "Key " + name);
        }

        Assert.That(await vergabe.ZustandAsync(), Is.EqualTo(vorher));
        var wechsel = await pflicht.WechselAsync(sitzung, Rechtevergabe.Passwort, "mira-neues-passwort-87");
        Assert.That(wechsel.Status, Is.EqualTo(204), wechsel.Inhalt);
        Assert.That((await vergabe.SendeAsync(RechteApi.Liste(Board, sitzung))).Status, Is.EqualTo(200), "Kontrolle: nach dem Wechsel dieselbe Sitzung");
    }

    private static IEnumerable<(string Name, Apianfrage Anfrage)> Je_Weg(string board, string ziel, string? cookie)
    {
        yield return ("GET", RechteApi.Liste(board, cookie));
        yield return ("PUT", RechteApi.Setze(board, ziel, RechteApi.Stufe("administrator"), cookie));
        yield return ("DELETE", RechteApi.Entziehe(board, ziel, cookie));
    }
}
