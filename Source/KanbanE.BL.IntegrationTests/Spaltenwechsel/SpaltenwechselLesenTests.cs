using System.Globalization;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Spaltenwechsel;
using KanbanE.BL.IntegrationTests.Aufgaben.Liste;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Spaltenwechsel;

// B1630 bis B1634 (R00157, ADR-0111, A00167; Angriffsmatrix I0043 B, C, D, E, F, H): der Interactor gegen eine echte Datenbank — Folge, Seiten, Filter, Sichtbarkeit, Namen, Zahl der Abfragen.
[TestFixture]
public sealed class SpaltenwechselLesenTests
{
    private Wechselwelt _w = null!;
    private int _zuErledigen;
    private int _inArbeit;
    private int _erledigt;

    [SetUp]
    public async Task SetUp()
    {
        _w = await Wechselwelt.AnlegenAsync();
        _zuErledigen = _w.Spalte(_w.Welt.E, "Zu erledigen");
        _inArbeit = _w.Spalte(_w.Welt.E, "In Arbeit");
        _erledigt = _w.Spalte(_w.Welt.E, "Erledigt");
    }

    [TearDown]
    public async Task TearDown() => await _w.DisposeAsync();

    private static string Beschreibe(Spaltenwechselzeile zeile) =>
        $"{zeile.Aufgabe.Titel ?? "(Kennung)"}: {zeile.Von?.Name ?? "-"} -> {zeile.Nach.Name}";

    private async Task<IReadOnlyList<string>> BeschreibungenAsync(AngemeldeterBenutzer benutzer, string slug, params (string Name, string Wert)[] filter) =>
        (await _w.AlleAsync(benutzer, slug, 200, 1000, filter)).Zeilen.Select(Beschreibe).ToList();

    private async Task<List<long>> NummernInFolgeAsync(string whereZusatz = "1 = 1")
    {
        var nummern = new List<long>();
        await using var verbindung = new Microsoft.Data.SqlClient.SqlConnection(_w.Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = $"SELECT Nr FROM dbo.Spaltenwechsel WHERE BoardId = {_w.Welt.E.Id} AND {whereZusatz} ORDER BY Zeitpunkt, Nr";
        await using var leser = await befehl.ExecuteReaderAsync();
        while (await leser.ReadAsync())
        {
            nummern.Add(leser.GetInt64(0));
        }

        return nummern;
    }

    // Erster Test aus A00167: Zugänge aus dem Anlegen, ein Wechsel des Agenten über den Key von ei, ein Nachtrag vor allem anderen; mehrere Seiten, Personen, Namen.
    [Test]
    public async Task B1634_Wenn_ein_Agent_ueber_den_Key_bewegt_und_ein_Nachtrag_vorliegt_dann_stehen_alle_in_der_zeitlichen_Folge_mit_Person_und_ueber()
    {
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AE, _inArbeit, _erledigt, "2026-11-28T12:00:00+01:00", _w.Welt.Ei, _w.AgentPersonId);
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AEP, null, _inArbeit, "2026-11-20T09:00:00+01:00", _w.Welt.Ad, _w.Welt.Ad.EigenePersonId, nachgetragen: true);

        var erste = (await _w.GelesenAsync(_w.Welt.Ei, "entwicklung", ("limit", "2"))).Seite;
        var zweite = (await _w.GelesenAsync(_w.Welt.Ei, "entwicklung", ("limit", "2"), ("nach", erste.Weiter!.AlsText()))).Seite;
        var dritte = (await _w.GelesenAsync(_w.Welt.Ei, "entwicklung", ("limit", "2"), ("nach", zweite.Weiter!.AlsText()))).Seite;

        Assert.That(erste.Wechsel.Select(Beschreibe), Is.EqualTo(new[] { "aEP: - -> In Arbeit", "aE: - -> In Arbeit" }), "der Nachtrag steht vor allen Zugängen");
        Assert.That(zweite.Wechsel.Select(Beschreibe), Is.EqualTo(new[] { "aEP: - -> In Arbeit", "aEAR: - -> In Arbeit" }));
        Assert.That(dritte.Wechsel.Select(Beschreibe), Is.EqualTo(new[] { "aE: In Arbeit -> Erledigt" }));
        Assert.That(dritte.Weiter, Is.Null, "nichts folgt mehr");
        var nachtrag = erste.Wechsel[0];
        Assert.That(nachtrag.Nachgetragen, Is.True);
        Assert.That(nachtrag.GeschriebenAm, Is.GreaterThan(nachtrag.Zeitpunkt));
        Assert.That(nachtrag.Zeitpunkt, Is.EqualTo(DateTimeOffset.Parse("2026-11-20T09:00:00+01:00", CultureInfo.InvariantCulture)), "der fachliche Zeitpunkt, nicht die Schreibzeit");
        Assert.That(nachtrag.Zeitpunkt.Offset, Is.EqualTo(TimeSpan.FromHours(1)), "der Versatz bleibt, wie geschrieben");
        var zugang = erste.Wechsel[1];
        Assert.That(zugang.Von, Is.Null, "der Zugang hat kein von");
        Assert.That(zugang.Nach, Is.EqualTo(new Wechselspalte(_inArbeit, "In Arbeit", false)));
        Assert.That(zugang.Aufgabe.Titel, Is.EqualTo("aE"));
        Assert.That(zugang.Aufgabe.Nummer, Is.Not.Null);
        Assert.That((zugang.Person.Kuerzel, zugang.Person.Name), Is.EqualTo(("mi", "Mira Imhof")));
        Assert.That(zugang.Ueber, Is.Null, "Mensch direkt: kein über");
        var agent = dritte.Wechsel[0];
        Assert.That(agent.Von, Is.EqualTo(new Wechselspalte(_inArbeit, "In Arbeit", false)));
        Assert.That((agent.Person.Kuerzel, agent.Person.Name), Is.EqualTo(("entw", "Entwickler-Agent")));
        Assert.That(agent.Ueber, Is.Not.Null);
        Assert.That(agent.Ueber!.Kuerzel, Is.EqualTo("ei"), "über den Key von ei");
    }

    // B1630: gemischte Versätze zählen als Augenblick; gleiche Augenblicke in anderem Versatz ordnet die Nummer.
    [Test]
    public async Task B1630_Wenn_die_Zeitpunkte_verschiedene_Versaetze_tragen_dann_ordnet_der_Augenblick_und_bei_Gleichheit_die_Nummer()
    {
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AE, _zuErledigen, _inArbeit, "2026-11-29T08:30:00+00:00", _w.Welt.Ad, _w.Welt.Ad.EigenePersonId);
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AE, _inArbeit, _erledigt, "2026-11-29T09:00:00+01:00", _w.Welt.Ad, _w.Welt.Ad.EigenePersonId);
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AEP, _inArbeit, _erledigt, "2026-11-29T10:15:00+02:00", _w.Welt.Ad, _w.Welt.Ad.EigenePersonId);
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AEAR, _inArbeit, _zuErledigen, "2026-11-29T10:00:00+02:00", _w.Welt.Ad, _w.Welt.Ad.EigenePersonId);
        var erwartet = await NummernInFolgeAsync();

        foreach (var limit in new[] { 1, 2, 200 })
        {
            var (zeilen, _) = await _w.AlleAsync(_w.Welt.Ei, "entwicklung", limit);

            Assert.That(zeilen.Select(zeile => zeile.Nr), Is.EqualTo(erwartet), $"limit {limit}");
        }

        var (alle, _) = await _w.AlleAsync(_w.Welt.Ei, "entwicklung", 200);
        Assert.That(alle.Skip(3).Select(Beschreibe), Is.EqualTo(new[]
        {
            "aE: In Arbeit -> Erledigt", "aEAR: In Arbeit -> Zu erledigen", "aEP: In Arbeit -> Erledigt", "aE: Zu erledigen -> In Arbeit"
        }), "08:00Z (Nummer 2), 08:00Z (Nummer 4), 08:15Z, 08:30Z — nicht in der Reihenfolge der Schreibung und nicht in der des Textes");
    }

    private async Task LegeFilterbestandAnAsync()
    {
        var ad = _w.Welt.Ad;
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AE, _zuErledigen, _inArbeit, "2026-12-01T10:00:00+01:00", ad, ad.EigenePersonId);
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AEP, _inArbeit, _erledigt, "2026-12-02T10:00:00+01:00", ad, ad.EigenePersonId);
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AEAR, _zuErledigen, _erledigt, "2026-12-02T20:00:00+01:00", ad, ad.EigenePersonId);
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AE, _inArbeit, _erledigt, "2026-12-03T10:00:00+01:00", ad, ad.EigenePersonId);
    }

    [Test]
    public async Task B1630_Wenn_ein_Filter_gesetzt_ist_dann_kommt_genau_die_erwartete_Menge()
    {
        await LegeFilterbestandAnAsync();
        var ei = _w.Welt.Ei;

        Assert.That(await BeschreibungenAsync(ei, "entwicklung", ("ab", "2026-12-02T00:00:00+01:00"), ("bis", "2026-12-03T00:00:00+01:00")),
            Is.EqualTo(new[] { "aEP: In Arbeit -> Erledigt", "aEAR: Zu erledigen -> Erledigt" }), "Zeitraum");
        Assert.That(await BeschreibungenAsync(ei, "entwicklung", ("ab", "2026-12-02T10:00:00+01:00"), ("bis", "2026-12-02T20:00:00+01:00")),
            Is.EqualTo(new[] { "aEP: In Arbeit -> Erledigt" }), "ab gilt einschließlich, bis ausschließlich — und der Versatz zählt nicht, nur der Augenblick: 09:00Z bis 19:00Z");
        Assert.That(await BeschreibungenAsync(ei, "entwicklung", ("ab", "2026-12-02T09:00:00Z"), ("bis", "2026-12-02T19:00:00Z")),
            Is.EqualTo(new[] { "aEP: In Arbeit -> Erledigt" }), "derselbe Augenblick in einem anderen Versatz");
        Assert.That(await BeschreibungenAsync(ei, "entwicklung", ("nachSpalte", _erledigt.ToString(CultureInfo.InvariantCulture))),
            Is.EqualTo(new[] { "aEP: In Arbeit -> Erledigt", "aEAR: Zu erledigen -> Erledigt", "aE: In Arbeit -> Erledigt" }), "Zielspalte");
        Assert.That(await BeschreibungenAsync(ei, "entwicklung", ("aufgabe", _w.Welt.AE.ToString())),
            Is.EqualTo(new[] { "aE: - -> In Arbeit", "aE: Zu erledigen -> In Arbeit", "aE: In Arbeit -> Erledigt" }), "Aufgabe");
        Assert.That(await BeschreibungenAsync(ei, "entwicklung", ("aufgabe", _w.Welt.AE.ToString()), ("nachSpalte", _erledigt.ToString(CultureInfo.InvariantCulture))),
            Is.EqualTo(new[] { "aE: In Arbeit -> Erledigt" }), "Und-Verknüpfung");
        Assert.That(await BeschreibungenAsync(ei, "entwicklung", ("aufgabe", _w.Welt.AE.ToString()), ("nachSpalte", _erledigt.ToString(CultureInfo.InvariantCulture)),
            ("ab", "2026-12-03T00:00:00+01:00"), ("bis", "2026-12-04T00:00:00+01:00")), Is.EqualTo(new[] { "aE: In Arbeit -> Erledigt" }), "alle vier");
        Assert.That(await BeschreibungenAsync(ei, "entwicklung", ("aufgabe", _w.Welt.AE.ToString()), ("nachSpalte", _zuErledigen.ToString(CultureInfo.InvariantCulture))),
            Is.Empty, "kein Treffer ist eine leere Seite");
    }

    // D1, D2, D5: Filterwerte, die es nur auf einem unsichtbaren Bestand gibt, ergeben dieselbe leere Seite wie Werte, die es nirgends gibt — nie ein 404, nie ein Unterschied.
    [Test]
    public async Task D1_D2_Wenn_ein_Filterwert_nur_auf_unsichtbarem_Bestand_liegt_dann_ist_die_Seite_leer_wie_fuer_einen_Wert_den_es_nirgends_gibt()
    {
        await LegeFilterbestandAnAsync();
        var pSpalte = _w.Spalte(_w.Welt.P, "In Arbeit");
        var arSpalte = _w.Spalte(_w.Welt.Ar, "In Arbeit");
        var verborgeneAufgaben = new[] { _w.Welt.AP, _w.Welt.AAR, _w.Welt.AGL, _w.Welt.AV, _w.Welt.AG, Guid.NewGuid() };
        var verborgeneSpalten = new[] { pSpalte, arSpalte, 999_999 };

        foreach (var (name, benutzer) in new[] { ("EI", _w.Welt.Ei), ("AD", _w.Welt.Ad) })
        {
            foreach (var aufgabe in verborgeneAufgaben)
            {
                var ergebnis = await _w.GelesenAsync(benutzer, "entwicklung", ("aufgabe", aufgabe.ToString()));

                Assert.That((ergebnis.Seite.Wechsel, ergebnis.Seite.Weiter), Is.EqualTo((Array.Empty<Spaltenwechselzeile>(), (Wechselcursor?)null)), $"{name} aufgabe {aufgabe}");
            }

            foreach (var spalte in verborgeneSpalten)
            {
                var ergebnis = await _w.GelesenAsync(benutzer, "entwicklung", ("nachSpalte", spalte.ToString(CultureInfo.InvariantCulture)));

                Assert.That(ergebnis.Seite.Wechsel, Is.Empty, $"{name} nachSpalte {spalte}");
                Assert.That(ergebnis.Seite.Weiter, Is.Null);
            }

            var kombiniert = await _w.GelesenAsync(benutzer, "entwicklung", ("aufgabe", _w.Welt.AE.ToString()), ("nachSpalte", pSpalte.ToString(CultureInfo.InvariantCulture)));
            Assert.That(kombiniert.Seite.Wechsel, Is.Empty, "verborgener Wert + gültiger Wert = leere Seite");
        }

        // Positivkontrolle: derselbe Aufruf mit einem Wert, den es auf E gibt, liefert.
        Assert.That((await _w.GelesenAsync(_w.Welt.Ei, "entwicklung", ("aufgabe", _w.Welt.AE.ToString()))).Seite.Wechsel, Is.Not.Empty);
    }

    // D6: ein Filter, dessen Treffer nur zum Teil auf dem Board liegen, liefert nur die des Boards; weiter nur, wenn weitere Treffer des Boards folgen.
    [Test]
    public async Task D6_Wenn_die_Treffer_eines_Filters_auch_auf_einem_anderen_Board_liegen_dann_kommen_nur_die_des_Boards_und_weiter_zaehlt_nur_diese()
    {
        var ad = _w.Welt.Ad;
        await _w.FuegeWechselEinAsync(_w.Welt.P, _w.Welt.AEP, null, _w.Spalte(_w.Welt.P, "In Arbeit"), "2026-12-01T10:00:00+01:00", ad, ad.EigenePersonId);
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AEP, _inArbeit, _erledigt, "2026-12-02T10:00:00+01:00", ad, ad.EigenePersonId);
        await _w.FuegeWechselEinAsync(_w.Welt.P, _w.Welt.AEP, _w.Spalte(_w.Welt.P, "In Arbeit"), _w.Spalte(_w.Welt.P, "Erledigt"), "2026-12-03T10:00:00+01:00", ad, ad.EigenePersonId);

        var erste = (await _w.GelesenAsync(_w.Welt.Ei, "entwicklung", ("aufgabe", _w.Welt.AEP.ToString()), ("limit", "1"))).Seite;
        var zweite = (await _w.GelesenAsync(_w.Welt.Ei, "entwicklung", ("aufgabe", _w.Welt.AEP.ToString()), ("limit", "1"), ("nach", erste.Weiter!.AlsText()))).Seite;

        Assert.That(erste.Wechsel.Select(Beschreibe), Is.EqualTo(new[] { "aEP: - -> In Arbeit" }));
        Assert.That(zweite.Wechsel.Select(Beschreibe), Is.EqualTo(new[] { "aEP: In Arbeit -> Erledigt" }));
        Assert.That(zweite.Weiter, Is.Null, "dahinter folgt nur noch ein Wechsel auf Personal, den dieser Leser nie sieht");
    }

    // B1: vier Fälle, eine Antwort; B3: die Rechte-Matrix.
    [Test]
    public async Task B1_B3_Wenn_das_Board_unbekannt_unsichtbar_archiviert_oder_geloescht_ist_dann_ist_das_Ergebnis_dasselbe_und_die_Matrix_stimmt()
    {
        var unbekannt = await _w.LiesAsync(_w.Welt.Ei, "gibt-es-nicht");
        Assert.That(unbekannt, Is.TypeOf<Wechselergebnis.BoardUnbekannt>());

        foreach (var (name, benutzer) in new[] { ("EI", _w.Welt.Ei), ("AD", _w.Welt.Ad), ("KE", _w.Welt.Ke), ("FR", _w.Welt.Fr), ("SA", _w.Welt.Sa) })
        {
            foreach (var slug in new[] { _w.Welt.Ar.Slug, _w.Welt.Gl.Slug, "gibt-es-nicht", "PERSONAL", "personal ", "%70ersonal", new string('x', 41) })
            {
                Assert.That(await _w.LiesAsync(benutzer, slug), Is.EqualTo(unbekannt), $"{name} {slug}");
            }
        }

        var erwartet = new (string Name, AngemeldeterBenutzer Benutzer, bool E, bool P)[]
        {
            ("SA", _w.Welt.Sa, true, true), ("AD", _w.Welt.Ad, true, false), ("EI", _w.Welt.Ei, true, false), ("KE", _w.Welt.Ke, false, false), ("FR", _w.Welt.Fr, false, true)
        };
        foreach (var (name, benutzer, sehtE, sehtP) in erwartet)
        {
            Assert.That(await _w.LiesAsync(benutzer, _w.Welt.E.Slug), sehtE ? Is.TypeOf<Wechselergebnis.Gelesen>() : Is.EqualTo(unbekannt), $"{name} auf E");
            Assert.That(await _w.LiesAsync(benutzer, _w.Welt.P.Slug), sehtP ? Is.TypeOf<Wechselergebnis.Gelesen>() : Is.EqualTo(unbekannt), $"{name} auf P");
        }
    }

    // D9: Form vor Board — 400 und 404 verraten das Board nicht.
    [Test]
    public async Task D9_Wenn_Form_und_Board_beide_falsch_sind_dann_gilt_die_Form_gleich_fuer_unsichtbar_unbekannt_und_sichtbar()
    {
        foreach (var slug in new[] { _w.Welt.P.Slug, "gibt-es-nicht", _w.Welt.E.Slug })
        {
            Assert.That(await _w.LiesAsync(_w.Welt.Ei, slug, ("limit", "0")), Is.EqualTo(new Wechselergebnis.FormFalsch(Wechselformgrund.Limit)), slug);
            Assert.That(await _w.LiesAsync(_w.Welt.Ei, slug, ("lmit", "1")), Is.EqualTo(new Wechselergebnis.FormFalsch(Wechselformgrund.Filter)), slug);
            Assert.That(await _w.LiesAsync(_w.Welt.Ei, slug, ("nach", "!!!"), ("limit", "0")), Is.EqualTo(new Wechselergebnis.FormFalsch(Wechselformgrund.Cursor)), slug);
            Assert.That(await _w.LiesAsync(_w.Welt.Ei, slug, ("ab", "x"), ("nach", "!!!")), Is.EqualTo(new Wechselergebnis.FormFalsch(Wechselformgrund.Filter)), slug);
        }
    }

    // B5/E3: das Recht wird je Seite neu gelesen; ein Cursor ist kein Recht.
    [Test]
    public async Task B5_Wenn_das_Recht_zwischen_zwei_Seiten_entzogen_wird_dann_ist_die_zweite_Seite_ein_unbekanntes_Board_und_nach_dem_Zurueckgeben_wieder_lesbar()
    {
        var erste = (await _w.GelesenAsync(_w.Welt.Ei, "entwicklung", ("limit", "1"))).Seite;
        var cursor = erste.Weiter!.AlsText();

        await _w.EntzieheEiAsync();
        Assert.That(await _w.LiesAsync(_w.Welt.Ei, "entwicklung", ("limit", "1"), ("nach", cursor)), Is.TypeOf<Wechselergebnis.BoardUnbekannt>());

        await _w.GibEiZurueckAsync();
        Assert.That(await _w.LiesAsync(_w.Welt.Ei, "entwicklung", ("limit", "1"), ("nach", cursor)), Is.TypeOf<Wechselergebnis.Gelesen>());
    }

    // B1634 / Angriffsmatrix H1: die Zahl der Abfragen hängt nicht von limit ab, nicht von der Zahl der Aufgaben, Spalten und Personen der Seite.
    [Test]
    public async Task H1_Wenn_die_Seite_1_50_oder_200_Wechsel_traegt_dann_ist_die_Zahl_der_Abfragen_gleich_und_klein()
    {
        var ad = _w.Welt.Ad;
        var aufgaben = new[] { _w.Welt.AE, _w.Welt.AEP, _w.Welt.AEAR };
        var spalten = new[] { _zuErledigen, _inArbeit, _erledigt };
        var benutzer = new[] { (_w.Welt.Ad, (int?)_w.Welt.Ad.EigenePersonId), (_w.Welt.Ei, _w.AgentPersonId), (_w.Welt.Ei, null) };
        for (var stelle = 0; stelle < 230; stelle++)
        {
            var (wer, person) = benutzer[stelle % 3];
            await _w.FuegeWechselEinAsync(_w.Welt.E, aufgaben[stelle % 3], spalten[(stelle + 1) % 3], spalten[(stelle + 2) % 3], $"2026-12-01T10:{stelle % 60:00}:{stelle / 60:00}+01:00", wer, person);
        }

        var mass = new List<long>();
        foreach (var limit in new[] { 1, 50, 200 })
        {
            var gelesen = await _w.GelesenAsync(_w.Welt.Ei, "entwicklung", ("limit", limit.ToString(CultureInfo.InvariantCulture)));

            Assert.That(gelesen.Seite.Wechsel, Has.Count.EqualTo(limit), "volle Seite");
            mass.Add(gelesen.Mass.Abfragen);
        }

        Assert.That(mass.Distinct().ToList(), Has.Count.EqualTo(1), $"Abfragen je Seite bei limit 1, 50, 200: {string.Join(", ", mass)}");
        Assert.That(mass[0], Is.EqualTo(4), "die Seite und je Besitzer eine Mengenabfrage: Spaltennamen, Aufgabenangaben, Personen");
        Assert.That(ad, Is.Not.Null);
    }

    // B1634: Läufe über alle Seiten ohne Doppel und Lücke.
    [Test]
    public async Task B1634_Wenn_120_Wechsel_mit_limit_1_50_und_200_gelesen_werden_dann_kommt_jeder_genau_einmal_in_der_Folge()
    {
        var ad = _w.Welt.Ad;
        for (var stelle = 0; stelle < 117; stelle++)
        {
            await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AE, _zuErledigen, _inArbeit, $"2026-12-01T10:{stelle % 7:00}:00+0{1 + stelle % 2}:00", ad, ad.EigenePersonId);
        }

        var erwartet = await NummernInFolgeAsync();
        Assert.That(erwartet, Has.Count.EqualTo(120), "3 Zugänge und 117 von Hand");
        foreach (var limit in new[] { 1, 50, 200 })
        {
            var (zeilen, groessen) = await _w.AlleAsync(_w.Welt.Ei, "entwicklung", limit);

            Assert.That(zeilen.Select(zeile => zeile.Nr), Is.EqualTo(erwartet), $"limit {limit}");
            if (limit == 50)
            {
                Assert.That(groessen, Is.EqualTo(new[] { 50, 50, 20 }), "50 + 50 + 20, weiter auf der dritten leer");
            }
        }
    }

    [Test]
    public async Task B1634_Wenn_20000_Wechsel_denselben_Zeitpunkt_tragen_dann_kommt_jeder_genau_einmal_und_die_Nummer_ordnet_die_Gruppe()
    {
        await _w.FuegeVieleEinAsync(_w.Welt.E, _w.Welt.AE, _inArbeit, "2026-12-01T10:00:00+01:00", _w.Welt.Ad, 20_000);
        var erwartet = await NummernInFolgeAsync();
        Assert.That(erwartet, Has.Count.EqualTo(20_003));

        var (zeilen, groessen) = await _w.AlleAsync(_w.Welt.Ei, "entwicklung", 200, 200);

        Assert.That(zeilen.Select(zeile => zeile.Nr), Is.EqualTo(erwartet));
        Assert.That(groessen.Count, Is.EqualTo(101), "100 volle Seiten und eine mit drei");
        var (einzeln, _) = await _w.AlleAsync(_w.Welt.Ei, "entwicklung", 1, 300);
        Assert.That(einzeln.Select(zeile => zeile.Nr), Is.EqualTo(erwartet.Take(300)), "mitten in der Gruppe nie ein Sprung und kein Doppel");
    }

    // C1, C2: die Aufgabe nur mit Kennung, wenn der Leser sie heute nicht sieht.
    [Test]
    public async Task C1_C2_Wenn_eine_Aufgabe_das_Board_verlassen_hat_oder_nicht_sichtbar_ist_dann_nennt_die_Zeile_nur_die_Kennung_und_der_Superadmin_sieht_die_Verwaisten()
    {
        var ad = _w.Welt.Ad;
        foreach (var aufgabe in new[] { _w.Welt.AP, _w.Welt.AAR, _w.Welt.AGL, _w.Welt.AV })
        {
            await _w.FuegeWechselEinAsync(_w.Welt.E, aufgabe, _zuErledigen, _inArbeit, "2026-12-01T10:00:00+01:00", ad, ad.EigenePersonId);
        }

        var ei = (await _w.AlleAsync(_w.Welt.Ei, "entwicklung", 200)).Zeilen.Where(zeile => zeile.Nr > 0).ToList();
        var sa = (await _w.AlleAsync(_w.Welt.Sa, "entwicklung", 200)).Zeilen;

        string Titel(IEnumerable<Spaltenwechselzeile> zeilen, Guid aufgabe) => string.Join('|', zeilen.Where(zeile => zeile.Aufgabe.Id == aufgabe).Select(zeile => zeile.Aufgabe.Titel ?? "(Kennung)").Distinct());
        Assert.That(Titel(ei, _w.Welt.AE), Is.EqualTo("aE"), "Kontrolle: eine sichtbare Aufgabe");
        Assert.That(Titel(ei, _w.Welt.AEP), Is.EqualTo("aEP"), "auf E und P: sichtbar über E");
        foreach (var (name, aufgabe) in new[] { ("aP (nur Personal)", _w.Welt.AP), ("aAR (nur archiviert)", _w.Welt.AAR), ("aGL (nur gelöscht)", _w.Welt.AGL), ("aV (verwaist)", _w.Welt.AV) })
        {
            var zeile = ei.Single(zeile => zeile.Aufgabe.Id == aufgabe);
            Assert.That(zeile.Aufgabe.IstSichtbar, Is.False, name);
            Assert.That(zeile.Aufgabe.Nummer, Is.Null, $"{name}: nur die Kennung");
            Assert.That(zeile.Aufgabe.Titel, Is.Null, $"{name}: nur die Kennung");
        }

        Assert.That(Titel(sa, _w.Welt.AP), Is.EqualTo("aP"), "der Superadmin sieht aP");
        Assert.That(Titel(sa, _w.Welt.AV), Is.EqualTo("aV"), "der Superadmin sieht Verwaiste");
        Assert.That(Titel(sa, _w.Welt.AAR), Is.EqualTo("(Kennung)"), "auch der Superadmin sieht archivierte nicht (A00098)");
        Assert.That(Titel(sa, _w.Welt.AGL), Is.EqualTo("aGL"), "nur auf gelöschtem Board: für den Superadmin ohne Board (R00172)");
        Assert.That(sa.Single(zeile => zeile.Aufgabe.Id == _w.Welt.AGL).Aufgabe.IstSichtbar, Is.True);
    }

    // C5: der Name einer Spalte eines anderen Boards steht nie in der Antwort; entfernte Spalten behalten ihren Namen.
    [Test]
    public async Task C5_Wenn_ein_Wechsel_eine_Spalte_eines_anderen_Boards_nennt_dann_fehlt_ihr_Name_und_eine_entfernte_Spalte_nennt_ihren()
    {
        var ad = _w.Welt.Ad;
        var pSpalte = _w.Spalte(_w.Welt.P, "In Arbeit");
        await Datenbank.FuehreAusAsync(_w.Verbindung, $"UPDATE dbo.Spalte SET Name = N'PSPALTE-MARKE' WHERE Id = {pSpalte};");
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AE, _inArbeit, pSpalte, "2026-12-01T10:00:00+01:00", ad, ad.EigenePersonId);
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AE, _inArbeit, _erledigt, "2026-12-02T10:00:00+01:00", ad, ad.EigenePersonId);
        await Datenbank.FuehreAusAsync(_w.Verbindung, $"UPDATE dbo.Spalte SET EntferntAm = SYSDATETIMEOFFSET() WHERE Id = {_erledigt};");

        var zeilen = (await _w.AlleAsync(_w.Welt.Ei, "entwicklung", 200)).Zeilen;

        var fremde = zeilen.Single(zeile => zeile.Nach.Id == pSpalte);
        Assert.That(fremde.Nach.Name, Is.Null, "kein Name aus dem anderen Board");
        Assert.That(zeilen.SelectMany(zeile => new[] { zeile.Von?.Name, zeile.Nach.Name }), Does.Not.Contain("PSPALTE-MARKE"));
        var entfernt = zeilen.Single(zeile => zeile.Nach.Id == _erledigt);
        Assert.That(entfernt.Nach, Is.EqualTo(new Wechselspalte(_erledigt, "Erledigt", true)), "entfernt, der Name bleibt");
    }

    // F2, F4: Person und über — Mensch direkt, Agent über Key, Zeile ohne PersonId, stillgelegte Person, geänderte Kürzel.
    [Test]
    public async Task F2_F4_Wenn_Personen_unterschiedlich_gehandelt_haben_dann_nennen_person_und_ueber_heutiges_Kuerzel_und_Namen_nie_mehr()
    {
        var ad = _w.Welt.Ad;
        var ei = _w.Welt.Ei;
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AE, _zuErledigen, _inArbeit, "2026-12-01T10:00:00+01:00", ei, _w.AgentPersonId);
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AE, _inArbeit, _erledigt, "2026-12-02T10:00:00+01:00", ad, null);
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AE, _erledigt, _inArbeit, "2026-12-03T10:00:00+01:00", ei, ei.EigenePersonId);
        await Datenbank.FuehreAusAsync(_w.Verbindung, "UPDATE dbo.Person SET StillgelegtAm = SYSDATETIMEOFFSET() WHERE Kuerzel = N'entw';");

        var zeilen = (await _w.AlleAsync(ei, "entwicklung", 200)).Zeilen.Skip(3).ToList();

        Assert.That(zeilen.Select(zeile => (zeile.Person.Kuerzel, zeile.Person.Name, Ueber: zeile.Ueber?.Kuerzel)), Is.EqualTo(new (string, string, string?)[]
        {
            ("entw", "Entwickler-Agent", "ei"), ("mi", "Mira Imhof", null), ("ei", "Ei", null)
        }), "Agent über Key, Zeile ohne PersonId nennt die Person des Benutzers (nie den Anmeldenamen), Mensch mit eigener Person kein über; die stillgelegte Person steht mit Namen");

        await Datenbank.FuehreAusAsync(_w.Verbindung, "UPDATE dbo.Person SET Kuerzel = N'neu', Name = N'Neuer Name' WHERE Kuerzel = N'entw';");
        var danach = (await _w.AlleAsync(ei, "entwicklung", 200)).Zeilen.Skip(3).First();
        Assert.That((danach.Person.Kuerzel, danach.Person.Name), Is.EqualTo(("neu", "Neuer Name")), "aufgelöst beim Lesen (ADR-0049), nie das alte Kürzel");
    }

    // E1: ein Cursor, der auf der Stelle einer verborgenen Zeile steht, schaltet nichts frei: nur Wechsel von E ab dieser Stelle.
    [Test]
    public async Task E1_Wenn_der_Cursor_auf_die_Stelle_einer_Zeile_von_Personal_zeigt_dann_kommen_nur_Wechsel_von_Entwicklung_ab_dieser_Stelle()
    {
        var ad = _w.Welt.Ad;
        await _w.FuegeWechselEinAsync(_w.Welt.P, _w.Welt.AP, _zuErledigen, _inArbeit, "2026-12-01T10:00:00+01:00", ad, ad.EigenePersonId);
        await _w.FuegeWechselEinAsync(_w.Welt.E, _w.Welt.AE, _zuErledigen, _inArbeit, "2026-12-02T10:00:00+01:00", ad, ad.EigenePersonId);
        var nr = Convert.ToInt64(await Datenbank.LiesWertAsync(_w.Verbindung, $"SELECT MAX(Nr) FROM dbo.Spaltenwechsel WHERE BoardId = {_w.Welt.P.Id} AND AufgabeId = '{_w.Welt.AP}'"), CultureInfo.InvariantCulture);
        var cursor = Wechselcursor.Aus(DateTimeOffset.Parse("2026-12-01T10:00:00+01:00", CultureInfo.InvariantCulture), nr).AlsText();

        var seite = (await _w.GelesenAsync(_w.Welt.Ei, "entwicklung", ("nach", cursor))).Seite;

        Assert.That(seite.Wechsel.Select(Beschreibe), Is.EqualTo(new[] { "aE: Zu erledigen -> In Arbeit" }));
        Assert.That(await NummernInFolgeAsync("Zeitpunkt >= '2026-12-01T09:00:00+00:00'"), Is.EqualTo(seite.Wechsel.Select(zeile => zeile.Nr)));
    }
}
