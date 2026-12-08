using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Protokoll;
using KanbanE.AcceptanceTests.Testsprache.Start;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Protokoll;

[TestFixture]
[Category("Akzeptanz")]
[Category("I0006")]
public class ProtokollSchreibenTests
{
    private const string ZeitMitVersatz = @"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.\d{3}[+-]\d\d:\d\d$";
    private const string Ereignisname = @"^[a-z]+(\.[a-z-]+)+$";

    [Test]
    public async Task Wenn_ohne_anmeldung_mit_marke_und_key_gesendet_wird_dann_steht_je_genau_eine_abweisungszeile_in_konsole_und_datei()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineEingerichteteInstanzMitLogStufeAsync("Information");

        var antwort = await lauf.WennOhneAnmeldungMitRumpfUndKeyGesendetWirdAsync();
        var gesehen = await lauf.WarteBisAsync(ansicht => ansicht.AnzahlAbweisungenInKonsoleUndDatei() >= 1);
        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        Assert.That(antwort.Status, Is.EqualTo(401));
        Assert.That(gesehen, Is.True, "die Abweisungszeile erscheint in Konsole und Datei");
        Assert.That(Directory.GetFiles(lauf.Logordner), Has.Some.EndsWith($"kanbanE-{DateTime.Now:yyyyMMdd}.json"));
        foreach (var zeilen in new[] { ansicht.KonsoleAlsZeilen, ansicht.DateiAlsZeilen })
        {
            var abweisungen = ansicht.Abweisungen(zeilen);
            Assert.That(abweisungen, Has.Count.EqualTo(1));
            var zeile = abweisungen[0];
            Assert.That(zeile.Stufe, Is.EqualTo("Information"));
            Assert.That(zeile.Zahl("status"), Is.EqualTo(401));
            Assert.That(zeile.Text("grund"), Is.EqualTo("anmeldung.erforderlich"));
            Assert.That(zeile.Text("methode"), Is.EqualTo("POST"));
            Assert.That(zeile.Text("pfad"), Is.EqualTo(ProtokollSchreiben.Boardpfad));
            Assert.That(zeile.Anfrage, Is.Not.Empty);
            Assert.That(zeile.Zeit, Does.Match(ZeitMitVersatz));
        }
    }

    [TestCase("Information")]
    [TestCase("Debug")]
    public async Task Wenn_marke_und_key_gesendet_wurden_dann_steht_keines_von_beiden_im_protokoll_auf_keiner_stufe(string logStufe)
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineEingerichteteInstanzMitLogStufeAsync(logStufe);

        await lauf.WennOhneAnmeldungMitRumpfUndKeyGesendetWirdAsync();
        await lauf.WennOhneAnmeldungMitRumpfUndKeyGesendetWirdAsync($"{ProtokollSchreiben.Boardpfad}?key={ProtokollSchreiben.Key}&q={ProtokollSchreiben.Marke}");
        await lauf.WarteBisAsync(ansicht => ansicht.AnzahlAbweisungenInKonsoleUndDatei() >= 2);
        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        Assert.That(lauf.Gesendet, Has.Some.Contains(ProtokollSchreiben.Marke), "Positivkontrolle: der Rumpf ging hinaus");
        Assert.That(lauf.Gesendet, Has.Some.Contains(ProtokollSchreiben.Key), "Positivkontrolle: der Key ging im Kopf hinaus");
        Assert.That(ansicht.Abweisungen(ansicht.KonsoleAlsZeilen), Has.Count.EqualTo(2), "Positivkontrolle: die Abweisungszeilen sind in der Konsole");
        Assert.That(ansicht.Abweisungen(ansicht.DateiAlsZeilen), Has.Count.EqualTo(2), "Positivkontrolle: die Abweisungszeilen sind in der Datei");
        var alles = string.Join('\n', ansicht.Konsole.Concat(ansicht.DateiRoh));
        foreach (var gesucht in new[] { "Marke-XY", "kbe_Schluessel-4711", "Schluessel-4711", "Marke", "Bearer" })
        {
            Assert.That(alles, Does.Not.Contain(gesucht), gesucht);
        }

        Assert.That(ansicht.Abweisungen(ansicht.KonsoleAlsZeilen).Select(zeile => zeile.Text("pfad")), Has.All.EqualTo(ProtokollSchreiben.Boardpfad), "der Pfad trägt nie die Abfragezeichenkette");
    }

    [Test]
    public async Task Wenn_der_key_im_pfad_verfremdet_steht_dann_traegt_das_protokoll_keine_acht_aufeinanderfolgenden_zeichen_davon()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineEingerichteteInstanzMitLogStufeAsync("Debug");

        await lauf.WennDerKeyInNebenformenImPfadGesendetWirdAsync();
        await lauf.WarteBisAsync(ansicht => Beantwortet(ansicht.KonsoleAlsZeilen, $"{ProtokollSchreiben.Boardpfad}/{ProtokollSchreiben.LesbarerSlug}").Count >= 1
            && Beantwortet(ansicht.DateiAlsZeilen, $"{ProtokollSchreiben.Boardpfad}/{ProtokollSchreiben.LesbarerSlug}").Count >= 1);
        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        var alles = string.Join('\n', ansicht.Konsole.Concat(ansicht.DateiRoh));
        var rumpf = ProtokollSchreiben.Pfadkey["kbe_".Length..];
        Assert.That(Beantwortet(ansicht.KonsoleAlsZeilen, $"{ProtokollSchreiben.Boardpfad}/{ProtokollSchreiben.LesbarerSlug}"), Has.Count.EqualTo(1), "Positivkontrolle und Gegenprobe: der normale Slug bleibt im Pfadfeld der Konsole lesbar");
        Assert.That(Beantwortet(ansicht.DateiAlsZeilen, $"{ProtokollSchreiben.Boardpfad}/{ProtokollSchreiben.LesbarerSlug}"), Has.Count.EqualTo(1), "Positivkontrolle und Gegenprobe: der normale Slug bleibt im Pfadfeld der Datei lesbar");
        Assert.That(ansicht.Abweisungen(ansicht.KonsoleAlsZeilen), Has.Count.EqualTo(5), "Positivkontrolle: alle fünf Aufrufe stehen als Abweisung in der Konsole");
        Assert.That(ansicht.Abweisungen(ansicht.DateiAlsZeilen), Has.Count.EqualTo(5), "Positivkontrolle: alle fünf Aufrufe stehen als Abweisung in der Datei");
        for (var anfang = 0; anfang + 8 <= rumpf.Length; anfang++)
        {
            Assert.That(alles, Does.Not.Contain(rumpf.Substring(anfang, 8)), $"Fenster ab Zeichen {anfang}");
        }
    }

    [Test]
    public async Task Wenn_die_stufe_debug_ist_dann_erzeugt_genau_der_gezielte_aufruf_eine_debugzeile_mehr_in_konsole_und_datei()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineEingerichteteInstanzMitLogStufeAsync("Debug");
        // Die Bereitschaftsprobe des Treibers hat denselben Weg ohne Sitzung gerufen; erst die Vormarke macht ihren Anteil sichtbar abgeschlossen.
        await lauf.WennMitSitzungGesendetWirdAsync("GET", "/api/wer");
        Assert.That(await lauf.WarteBisAsync(ansicht => Beantwortet(ansicht.KonsoleAlsZeilen, "/api/wer").Count >= 1 && Beantwortet(ansicht.DateiAlsZeilen, "/api/wer").Count >= 1), Is.True, "Vormarke");
        var vor = lauf.Ansicht();
        var instanzVorherKonsole = Beantwortet(vor.KonsoleAlsZeilen, "/api/instanz").Count;
        var instanzVorherDatei = Beantwortet(vor.DateiAlsZeilen, "/api/instanz").Count;

        var antwort = await lauf.WennMitSitzungGesendetWirdAsync("GET", "/api/instanz");
        await lauf.WennMitSitzungGesendetWirdAsync("GET", "/api/wer");
        var gesehen = await lauf.WarteBisAsync(ansicht => Beantwortet(ansicht.KonsoleAlsZeilen, "/api/wer").Count >= 2 && Beantwortet(ansicht.DateiAlsZeilen, "/api/wer").Count >= 2);
        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        Assert.That(antwort.Status, Is.EqualTo(200));
        Assert.That(gesehen, Is.True, "Nachmarke: die spätere Anfrage steht schon im Protokoll, die Zeile des gezielten Aufrufs stünde es auch");
        Assert.That(instanzVorherKonsole, Is.GreaterThanOrEqualTo(1), "Positivkontrolle: die Bereitschaftsprobe steht schon vor dem gezielten Aufruf in der Konsole");
        Assert.That(Beantwortet(ansicht.KonsoleAlsZeilen, "/api/instanz"), Has.Count.EqualTo(instanzVorherKonsole + 1), "Konsole: genau eine Zeile mehr");
        Assert.That(Beantwortet(ansicht.DateiAlsZeilen, "/api/instanz"), Has.Count.EqualTo(instanzVorherDatei + 1), "Datei: genau eine Zeile mehr");
        foreach (var zeilen in new[] { ansicht.KonsoleAlsZeilen, ansicht.DateiAlsZeilen })
        {
            foreach (var zeile in Beantwortet(zeilen, "/api/instanz"))
            {
                Assert.That(zeile.Stufe, Is.EqualTo("Debug"));
                Assert.That(zeile.Zahl("status"), Is.EqualTo(200));
                Assert.That(zeile.Text("methode"), Is.EqualTo("GET"));
                Assert.That(zeile.Hat("dauer_ms"), Is.True);
                Assert.That(zeile.Anfrage, Is.Not.Empty);
            }
        }
    }

    [Test]
    public async Task Wenn_die_stufe_information_ist_dann_steht_nach_derselben_anfrage_keine_debugzeile_wohl_aber_start_bereit()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineEingerichteteInstanzMitLogStufeAsync("Information");

        var instanz = await lauf.WennMitSitzungGesendetWirdAsync("GET", "/api/instanz");
        await lauf.WennOhneAnmeldungMitRumpfUndKeyGesendetWirdAsync();
        var gesehen = await lauf.WarteBisAsync(ansicht => ansicht.AnzahlAbweisungenInKonsoleUndDatei() >= 1);
        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        Assert.That(instanz.Status, Is.EqualTo(200));
        Assert.That(gesehen, Is.True, "Nachlaufmarke: die spätere Abweisung steht schon im Protokoll, die Debugzeile der früheren Anfrage wäre es auch");
        Assert.That(ansicht.KonsoleAlsZeilen.Select(zeile => zeile.Stufe), Has.None.EqualTo("Debug"));
        Assert.That(ansicht.DateiAlsZeilen.Select(zeile => zeile.Stufe), Has.None.EqualTo("Debug"));
        Assert.That(ansicht.KonsoleAlsZeilen.Select(zeile => zeile.Ereignis), Does.Contain("start.bereit").And.Not.Contain("anfrage.beantwortet"));
        Assert.That(ansicht.DateiAlsZeilen.Select(zeile => zeile.Ereignis), Does.Contain("start.bereit").And.Not.Contain("anfrage.beantwortet"));
    }

    [Test]
    public async Task Wenn_log_ordner_und_log_stufe_fehlen_dann_liegt_die_datei_unter_log_neben_der_konfiguration_ohne_debugzeilen()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineEingerichteteInstanzOhneLogEinstellungenAsync();

        await lauf.WennMitSitzungGesendetWirdAsync("GET", "/api/instanz");
        await lauf.WennOhneAnmeldungMitRumpfUndKeyGesendetWirdAsync();
        await lauf.WarteBisAsync(ansicht => ansicht.AnzahlAbweisungenInKonsoleUndDatei() >= 1);
        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        Assert.That(lauf.Logordner, Does.EndWith(Path.DirectorySeparatorChar + "log"));
        Assert.That(Directory.GetFiles(lauf.Logordner), Has.Some.Matches<string>(pfad => Regex.IsMatch(Path.GetFileName(pfad), @"^kanbanE-\d{8}\.json$")));
        Assert.That(ansicht.DateiAlsZeilen.Select(zeile => zeile.Ereignis), Does.Contain("start.bereit"));
        Assert.That(ansicht.DateiAlsZeilen.Select(zeile => zeile.Stufe), Has.None.EqualTo("Debug"));
        Assert.That(ansicht.KonsoleAlsZeilen.Select(zeile => zeile.Stufe), Has.None.EqualTo("Debug"));
    }

    [Test]
    public async Task Wenn_log_stufe_unbekannt_ist_dann_endet_der_start_mit_code_2_und_stderr_nennt_log_stufe()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        using var portreservierung = FreierPort.Ermittle();
        var port = portreservierung.Nummer;

        var ausgang = await Startfehler.WennKanbanEStartet(datenbank.Verbindungszeichenfolge, port, logStufe: "Laut");

        ausgang.DannVerweigertKanbanEDenStart(2, "Konfiguration: ", "log-stufe");
        Assert.That(FreierPort.IstErreichbar(port), Is.False);
    }

    [Test]
    public async Task Wenn_zwei_anfragen_ohne_anmeldung_kommen_dann_tragen_ihre_zeilen_je_eine_eigene_kennung()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineEingerichteteInstanzMitLogStufeAsync("Debug");

        await lauf.WennOhneAnmeldungMitRumpfUndKeyGesendetWirdAsync();
        await lauf.WennOhneAnmeldungMitRumpfUndKeyGesendetWirdAsync();
        await lauf.WarteBisAsync(ansicht => ZeilenZumBoardpfad(ansicht.KonsoleAlsZeilen).Count >= 4 && ZeilenZumBoardpfad(ansicht.DateiAlsZeilen).Count >= 4);
        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        foreach (var zeilen in new[] { ansicht.KonsoleAlsZeilen, ansicht.DateiAlsZeilen })
        {
            var beideAnfragen = ZeilenZumBoardpfad(zeilen);
            Assert.That(beideAnfragen, Has.Count.EqualTo(4), "zwei Anfragen, vier Zeilen");
            var gruppen = beideAnfragen.GroupBy(zeile => zeile.Anfrage).ToList();
            Assert.That(gruppen, Has.Count.EqualTo(2), "zwei Anfragen, zwei Kennungen");
            Assert.That(gruppen.Select(gruppe => gruppe.Key), Has.None.Empty);
            foreach (var gruppe in gruppen)
            {
                Assert.That(gruppe.Select(zeile => zeile.Ereignis).Order(StringComparer.Ordinal), Is.EqualTo(new[] { "anfrage.abgewiesen", "anfrage.beantwortet" }), gruppe.Key);
            }
        }
    }

    [Test]
    public async Task Wenn_jede_art_der_abweisung_ausgeloest_wird_dann_steht_je_genau_eine_zeile_mit_status_und_grund_der_antwort()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineEingerichteteInstanzMitLogStufeAsync("Information");
        (int Status, string Grund)[] erwartet =
        [
            (401, "anmeldung.erforderlich"), (401, "anmeldung.fehlgeschlagen"), (403, "herkunft.unzulaessig"), (409, "einrichtung.abgeschlossen"),
            (400, "anfrage.ungueltig"), (413, "anfrage.zu-gross"), (415, "anfrage.kein-json"), (404, "weg.unbekannt")
        ];

        var antworten = await lauf.WennJedeArtAbgewiesenWirdAsync();
        var erfolg = await lauf.WennMitSitzungGesendetWirdAsync("GET", "/api/instanz");
        var gesehen = await lauf.WarteBisAsync(ansicht => ansicht.Abweisungen(ansicht.KonsoleAlsZeilen).Count >= 8 && ansicht.Abweisungen(ansicht.DateiAlsZeilen).Count >= 8);
        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        Assert.That(antworten.Select(antwort => antwort.Status), Is.EqualTo(erwartet.Select(eintrag => eintrag.Status)));
        Assert.That(erfolg.Status, Is.EqualTo(200));
        Assert.That(gesehen, Is.True);
        foreach (var zeilen in new[] { ansicht.KonsoleAlsZeilen, ansicht.DateiAlsZeilen })
        {
            var gefunden = ansicht.Abweisungen(zeilen).Select(zeile => (zeile.Zahl("status") ?? 0, zeile.Text("grund") ?? ""));
            Assert.That(gefunden, Is.EqualTo(erwartet), "8 Abweisungen, 8 Zeilen, keine für die Antwort 200");
        }
    }

    [Test]
    public async Task Wenn_die_einrichtung_offen_ist_dann_erzeugt_die_409_genau_eine_abweisungszeile()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineInstanzOhneEinrichtungMitLogStufeAsync("Information");

        var antwort = await lauf.WennMitSitzungGesendetWirdAsync("GET", "/api/boards");
        await lauf.WarteBisAsync(ansicht => ansicht.Abweisungen(ansicht.KonsoleAlsZeilen).Count >= 1 && ansicht.Abweisungen(ansicht.DateiAlsZeilen).Count >= 1);
        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        Assert.That(antwort.Status, Is.EqualTo(409));
        foreach (var zeilen in new[] { ansicht.KonsoleAlsZeilen, ansicht.DateiAlsZeilen })
        {
            var abweisung = ansicht.Abweisungen(zeilen).Single();
            Assert.That(abweisung.Zahl("status"), Is.EqualTo(409));
            Assert.That(abweisung.Text("grund"), Is.EqualTo("einrichtung.offen"));
        }
    }

    [Test]
    public async Task Wenn_jeder_registrierte_weg_ohne_sitzung_gerufen_wird_dann_nennt_jede_abweisungszeile_einen_grund()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineEingerichteteInstanzMitLogStufeAsync("Information");

        var anzahl = await lauf.WennJederRegistrierteWegOhneSitzungGerufenWirdAsync();
        await lauf.WarteBisAsync(ansicht => ansicht.Abweisungen(ansicht.KonsoleAlsZeilen).Count >= anzahl && ansicht.Abweisungen(ansicht.DateiAlsZeilen).Count >= anzahl);
        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        Assert.That(anzahl, Is.GreaterThanOrEqualTo(3), "Positivkontrolle: die Abtastung lief über mehrere Wege");
        foreach (var zeilen in new[] { ansicht.KonsoleAlsZeilen, ansicht.DateiAlsZeilen })
        {
            var abweisungen = ansicht.Abweisungen(zeilen);
            Assert.That(abweisungen, Has.Count.EqualTo(anzahl), "je Weg genau eine Zeile");
            Assert.That(abweisungen.Select(zeile => zeile.Text("grund")), Has.All.EqualTo("anmeldung.erforderlich"));
            Assert.That(abweisungen.Select(zeile => zeile.Text("pfad")), Does.Contain(ProtokollSchreiben.Boardpfad), "das Anlegen von Boards ist unter den Wegen");
        }
    }

    [Test]
    public async Task Wenn_die_einrichtung_mit_unlesbarem_rumpf_abgewiesen_wird_dann_steht_je_genau_eine_zeile_mit_dem_grund_der_antwort()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineInstanzOhneEinrichtungMitLogStufeAsync("Information");
        var zuGross = "{\"passwort\":\"" + new string('x', 17 * 1024) + "\"}";
        (int Status, string Grund)[] erwartet = [(415, "anfrage.kein-json"), (413, "anfrage.zu-gross"), (400, "anfrage.ungueltig"), (400, "passwort.zu-kurz")];

        var antworten = new[]
        {
            await lauf.WennDieEinrichtungGesendetWirdAsync("{}", "text/plain"),
            await lauf.WennDieEinrichtungGesendetWirdAsync(zuGross, "application/json"),
            await lauf.WennDieEinrichtungGesendetWirdAsync("{}", "application/json"),
            await lauf.WennDieEinrichtungGesendetWirdAsync("{\"passwort\":\"kurz\"}", "application/json")
        };
        await lauf.WarteBisAsync(ansicht => ansicht.AnzahlAbweisungenInKonsoleUndDatei() >= 4);
        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        Assert.That(antworten.Select(antwort => antwort.Status), Is.EqualTo(erwartet.Select(eintrag => eintrag.Status)));
        foreach (var zeilen in new[] { ansicht.KonsoleAlsZeilen, ansicht.DateiAlsZeilen })
        {
            var gefunden = ansicht.Abweisungen(zeilen).Select(zeile => (zeile.Zahl("status") ?? 0, zeile.Text("grund") ?? ""));
            Assert.That(gefunden, Is.EqualTo(erwartet));
        }
    }

    [Test]
    public async Task Wenn_der_pfad_sehr_lang_ist_dann_steht_er_gekappt_und_einmal_samt_laenge_in_jeder_zeile_dieser_anfrage()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineEingerichteteInstanzMitLogStufeAsync("Debug");
        var lang = "/api/" + new string('a', 8000);
        var mitSurrogat = "/api/" + new string('b', 194) + "%F0%9F%98%80%F0%9F%98%80";

        await lauf.WennOhneAnmeldungMitRumpfUndKeyGesendetWirdAsync(lang);
        await lauf.WennOhneAnmeldungMitRumpfUndKeyGesendetWirdAsync(mitSurrogat);
        await lauf.WennMitFremderHerkunftGesendetWirdAsync("POST", lang);
        await lauf.WarteBisAsync(ansicht => LangeZeilen(ansicht.KonsoleAlsZeilen).Count >= 7 && LangeZeilen(ansicht.DateiAlsZeilen).Count >= 7);
        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        foreach (var zeilen in new[] { ansicht.KonsoleAlsZeilen, ansicht.DateiAlsZeilen })
        {
            var betroffene = LangeZeilen(zeilen);
            Assert.That(betroffene, Has.Count.EqualTo(7), "zwei Anfragen mit je zwei Zeilen, ein fremder Ursprung mit drei");
            foreach (var zeile in betroffene)
            {
                Assert.That(zeile.Text("pfad")!.Length, Is.LessThanOrEqualTo(200), zeile.Ereignis);
                Assert.That(zeile.Roh.Length, Is.LessThan(1024), zeile.Ereignis);
                Assert.That(zeile.Zahl("pfad_laenge"), Is.AnyOf(8005, 203), zeile.Ereignis);
            }

            var gekappt = betroffene.Select(zeile => zeile.Text("pfad")!).Distinct().ToList();
            Assert.That(gekappt, Has.Some.EqualTo(lang[..200]));
            Assert.That(gekappt, Has.Some.EqualTo("/api/" + new string('b', 194)), "die Kappung zerschneidet kein Zeichen");
        }
    }

    [Test]
    public async Task Wenn_die_methode_sehr_lang_ist_dann_steht_andere_und_nichts_vom_aufrufer_in_jeder_zeile_dieser_anfrage()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineEingerichteteInstanzMitLogStufeAsync("Debug");
        var lang = "MARKEMETHODE217" + new string('X', 5985);
        Assert.That(lang, Has.Length.EqualTo(6000), "Positivkontrolle: die gesendete Methode hat 6 000 Zeichen");

        var ohneAnmeldung = await lauf.WennGesendetWirdAsync(new Apianfrage(new HttpMethod(lang), ProtokollSchreiben.Boardpfad));
        var mitFremderHerkunft = await lauf.WennMitFremderHerkunftGesendetWirdAsync(lang, ProtokollSchreiben.Boardpfad);
        await lauf.WarteBisAsync(ansicht => MitMethode(ansicht.KonsoleAlsZeilen).Count >= 5 && MitMethode(ansicht.DateiAlsZeilen).Count >= 5);
        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        Assert.That(ohneAnmeldung.Status, Is.EqualTo(401), "wird abgewiesen");
        Assert.That(mitFremderHerkunft.Status, Is.EqualTo(403));
        foreach (var zeilen in new[] { ansicht.KonsoleAlsZeilen, ansicht.DateiAlsZeilen })
        {
            var betroffene = MitMethode(zeilen);
            Assert.That(betroffene.Select(zeile => zeile.Ereignis), Is.EquivalentTo(new[]
            {
                "anfrage.abgewiesen", "anfrage.beantwortet", "herkunft.abgewiesen", "anfrage.abgewiesen", "anfrage.beantwortet"
            }));
            foreach (var zeile in betroffene)
            {
                Assert.That(zeile.Text("methode"), Is.EqualTo("andere"), zeile.Ereignis);
                Assert.That(zeile.Roh.Length, Is.LessThan(1024), zeile.Ereignis);
            }
        }

        Assert.That(ansicht.KonsoleAlsZeilen.Concat(ansicht.DateiAlsZeilen).Select(zeile => zeile.Roh), Has.None.Contain("MARKEMETHODE217"));
    }

    [TestCase("POST")]
    [TestCase("post")]
    public async Task Wenn_eine_bekannte_methode_in_beliebiger_schreibweise_kommt_dann_steht_sie_in_grossbuchstaben(string methode)
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineEingerichteteInstanzMitLogStufeAsync("Information");

        var status = await lauf.WennMitMethodeUnveraendertGesendetWirdAsync(methode, ProtokollSchreiben.Boardpfad);
        await lauf.WarteBisAsync(ansicht => ansicht.AnzahlAbweisungenInKonsoleUndDatei() >= 1);
        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        Assert.That(status, Is.EqualTo(401));
        foreach (var zeilen in new[] { ansicht.KonsoleAlsZeilen, ansicht.DateiAlsZeilen })
        {
            Assert.That(ansicht.Abweisungen(zeilen).Select(zeile => zeile.Text("methode")), Is.EqualTo(new[] { "POST" }));
        }
    }

    [Test]
    public async Task Wenn_die_instanz_geordnet_beendet_wird_dann_steht_start_beendet_in_konsole_und_datei()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineEingerichteteInstanzMitLogStufeAsync("Information");

        var ansicht = await lauf.BeendeGeordnetUndLiesDasProtokollAsync();

        foreach (var zeilen in new[] { ansicht.KonsoleAlsZeilen, ansicht.DateiAlsZeilen })
        {
            var beendet = zeilen.Where(zeile => zeile.Ereignis == "start.beendet").ToList();
            Assert.That(beendet, Has.Count.EqualTo(1));
            Assert.That(beendet[0].Stufe, Is.EqualTo("Information"));
            Assert.That(zeilen.Select(zeile => zeile.Ereignis).ToList().IndexOf("start.beendet"), Is.GreaterThan(zeilen.Select(zeile => zeile.Ereignis).ToList().IndexOf("start.bereit")));
        }
    }

    [Test]
    public async Task Wenn_ein_vollstaendiger_lauf_gelesen_wird_dann_ist_jede_zeile_json_mit_hausfeldern_und_gueltigem_ereignisnamen()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineEingerichteteInstanzMitLogStufeAsync("Debug");

        await lauf.WennJedeArtAbgewiesenWirdAsync();
        await lauf.WennSichDerSuperadminAnUndAbmeldetAsync();
        await lauf.WarteBisAsync(ansicht => ansicht.KonsoleAlsZeilen.Any(zeile => zeile.Ereignis == "anmeldung.abgemeldet") && ansicht.DateiAlsZeilen.Any(zeile => zeile.Ereignis == "anmeldung.abgemeldet"));
        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        Assert.That(ansicht.KonsoleNichtLesbar, Is.Empty, "jede Zeile der Konsole ist JSON");
        Assert.That(ansicht.DateiRoh, Has.Count.EqualTo(ansicht.DateiAlsZeilen.Count), "jede Zeile der Datei ist JSON");
        foreach (var zeilen in new[] { ansicht.KonsoleAlsZeilen, ansicht.DateiAlsZeilen })
        {
            Assert.That(zeilen, Has.Count.GreaterThanOrEqualTo(10), "Positivkontrolle: der Lauf hat Zeilen");
            foreach (var zeile in zeilen)
            {
                Assert.That(zeile.Zeit, Does.Match(ZeitMitVersatz), zeile.Roh);
                Assert.That(zeile.Stufe, Is.AnyOf("Debug", "Information", "Warning", "Error"), zeile.Roh);
                Assert.That(zeile.Hat("nachricht"), Is.True, zeile.Roh);
                Assert.That(zeile.Ereignis, Does.Match(Ereignisname), zeile.Roh);
            }
        }

        Assert.That(ansicht.KonsoleAlsZeilen.Count, Is.EqualTo(ansicht.DateiAlsZeilen.Count), "Konsole und Datei tragen dieselben Zeilen");
    }

    [Test]
    public async Task Wenn_der_log_ordner_unter_einer_datei_liegt_dann_endet_der_start_mit_code_2_ohne_bereitschaft_und_stderr_nennt_log_ordner()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        using var portreservierung = FreierPort.Ermittle();
        var port = portreservierung.Nummer;

        var ausgang = await Startfehler.WennDerLogOrdnerUnterEinerDateiLiegtAsync(datenbank.Verbindungszeichenfolge, port);

        ausgang.DannVerweigertKanbanEDenStart(2, "Konfiguration: ", "log-ordner");
        Assert.That(FreierPort.IstErreichbar(port), Is.False, "der Port nimmt keine Verbindung an");
    }

    [Test]
    public async Task Wenn_die_tagesdatei_schon_zeilen_enthaelt_dann_bleiben_sie_und_start_bereit_steht_in_konsole_und_datei()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineInstanzMitVorhandenerTagesdateiAsync();

        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        Assert.That(ansicht.KonsoleAlsZeilen.Select(zeile => zeile.Ereignis), Does.Contain("start.bereit"));
        Assert.That(ansicht.DateiRoh.First(), Is.EqualTo(ProtokollSchreiben.VorhandeneZeile), "die vorhandene Zeile bleibt vorn");
        Assert.That(ansicht.DateiAlsZeilen.Select(zeile => zeile.Ereignis), Does.Contain("start.bereit"));
    }

    [Test]
    public async Task Wenn_die_tagesdatei_fehlt_dann_steht_start_bereit_in_konsole_und_datei()
    {
        await using var lauf = await ProtokollSchreiben.GegebenEineEingerichteteInstanzMitLogStufeAsync("Information");

        var ansicht = await lauf.BeendeUndLiesDasProtokollAsync();

        Assert.That(ansicht.KonsoleAlsZeilen.Select(zeile => zeile.Ereignis), Does.Contain("start.bereit"));
        Assert.That(ansicht.DateiAlsZeilen.Select(zeile => zeile.Ereignis), Does.Contain("start.bereit"));
    }

    [Test]
    public async Task Wenn_die_tagesdatei_ein_verzeichnis_ist_dann_endet_der_start_mit_code_2_ohne_bereitschaft_und_stderr_nennt_log_ordner()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        using var portreservierung = FreierPort.Ermittle();
        var port = portreservierung.Nummer;

        var ausgang = await Startfehler.WennDieTagesdateiBlockiertIstAsync(datenbank.Verbindungszeichenfolge, port, Tagesdatei.Verzeichnis);

        ausgang.DannVerweigertKanbanEDenStart(2, "Konfiguration: ", "log-ordner");
        Assert.That(FreierPort.IstErreichbar(port), Is.False, "der Port nimmt keine Verbindung an");
    }

    [Test]
    public async Task Wenn_die_tagesdatei_schreibgeschuetzt_ist_dann_endet_der_start_mit_code_2_ohne_bereitschaft_und_stderr_nennt_log_ordner()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        using var portreservierung = FreierPort.Ermittle();
        var port = portreservierung.Nummer;

        var ausgang = await Startfehler.WennDieTagesdateiBlockiertIstAsync(datenbank.Verbindungszeichenfolge, port, Tagesdatei.Schreibgeschuetzt);

        ausgang.DannVerweigertKanbanEDenStart(2, "Konfiguration: ", "log-ordner");
        Assert.That(FreierPort.IstErreichbar(port), Is.False, "der Port nimmt keine Verbindung an");
    }

    [Test]
    public async Task Wenn_der_port_fehlt_dann_steht_auf_der_konsole_eine_json_zeile_start_verweigert_und_stderr_bleibt_unveraendert()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();

        var ausgang = await Startfehler.WennKanbanEStartet(datenbank.Verbindungszeichenfolge, null);

        ausgang.DannVerweigertKanbanEDenStart(2, "Konfiguration: ", "port");
        ausgang.DannStehtAufDerKonsoleEineJsonZeileStartVerweigert(2);
    }

    private static List<Protokollzeile> ZeilenZumBoardpfad(IReadOnlyList<Protokollzeile> zeilen)
    {
        return zeilen.Where(zeile => zeile.Ereignis.StartsWith("anfrage.", StringComparison.Ordinal) && zeile.Text("pfad") == ProtokollSchreiben.Boardpfad).ToList();
    }

    private static List<Protokollzeile> LangeZeilen(IReadOnlyList<Protokollzeile> zeilen)
    {
        return zeilen.Where(zeile => zeile.Zahl("pfad_laenge") > 100).ToList();
    }

    private static List<Protokollzeile> MitMethode(IReadOnlyList<Protokollzeile> zeilen)
    {
        return zeilen.Where(zeile => zeile.Text("pfad") == ProtokollSchreiben.Boardpfad && zeile.Ereignis != "api.endpunkt").ToList();
    }

    private static List<Protokollzeile> Beantwortet(IReadOnlyList<Protokollzeile> zeilen, string pfad)
    {
        return zeilen.Where(zeile => zeile.Ereignis == "anfrage.beantwortet" && zeile.Text("pfad") == pfad).ToList();
    }
}
