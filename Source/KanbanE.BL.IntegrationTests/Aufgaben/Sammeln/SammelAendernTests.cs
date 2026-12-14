using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Sammeln;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Aendern;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using static KanbanE.BL.IntegrationTests.Aufgaben.Sammeln.Sammelwelt;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Sammeln;

// B1471–B1475 (R00144; Angriffsmatrix I0036 K1, K4, B, C, D, E, G, I) gegen SQL Server: der Interactor mit seinem Haken, ohne HTTP.
[TestFixture]
public sealed class SammelAendernTests
{
    [Test]
    public async Task K1_Wenn_drei_Eintraege_mit_einem_unveraenderten_kommen_dann_steigen_zwei_Staende_und_je_Board_kommt_eine_Meldung_mit_Zahl()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(2);
        var login = welt.Felder.Login;

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, Koerper((a[0], Titel("A1")), (login, "\"labels\":[\"ui\"]"), (a[1], Titel("Auf1"))));

        var zeilen = Geaendert(ergebnis).Zeilen;
        Assert.That(zeilen.Select(zeile => (zeile.Aufgabe, zeile.Version, zeile.Geaendert)), Is.EqualTo(new[] { (a[0], 2, true), (login, 2, true), (a[1], 1, false) }));
        Assert.That(await welt.TitelAsync(a[0]), Is.EqualTo("A1"));
        Assert.That(await welt.VerlaufszeilenAsync(), Is.EqualTo(2));
        var meldungen = welt.Verteiler.Meldungen.Select(meldung => (meldung.BoardId, meldung.Art, meldung.Zahl, meldung.AufgabeId)).OrderBy(m => m.BoardId).ToArray();
        Assert.That(meldungen, Is.EqualTo(new (int, string, int?, Guid?)[]
        {
            (welt.Felder.Lese.Entwicklung.Id, "aufgaben.geaendert", 2, null), (welt.Felder.Lese.Personal.Id, "aufgaben.geaendert", 1, null)
        }), "Entwicklung trägt zwei geänderte Aufgaben, Personal nur Login; eine Meldung je Board, nur Zahl");
    }

    [Test]
    public async Task G1_Wenn_der_dritte_Titel_zu_lang_ist_dann_bleibt_alles_wie_es_war_und_keine_Meldung_kommt()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(3);

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, Koerper((a[0], Titel("A1")), (a[1], Titel("B1")), (a[2], Titel(new string('x', 201)))));

        Assert.That(ergebnis, Is.EqualTo(new Sammelaenderungsergebnis.EintragUngueltig(2, "titel.ungueltig")));
        Assert.That(new[] { await welt.TitelAsync(a[0]), await welt.TitelAsync(a[1]), await welt.TitelAsync(a[2]) }, Is.EqualTo(new[] { "Auf0", "Auf1", "Auf2" }));
        Assert.That(await welt.VerlaufszeilenAsync(), Is.Zero);
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task G2_Wenn_der_dritte_Eintrag_ein_Zustandsfehler_ist_dann_gewinnt_sein_Code_mit_Index_und_nichts_wird_geschrieben()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(3);
        var nurPersonal = await welt.Felder.Lese.LegeAnAsync(welt.Felder.Lese.Personal, "Nur Personal", "Zu erledigen");
        var veraltet = a[2];
        Felderwelt.Geaendert(await welt.Felder.AendertAsync(welt.Mi, veraltet, Felderwelt.Felder(titel: "schon geaendert")));
        var vorher = await welt.VerlaufszeilenAsync();

        var faelle = new (string Name, string Dritter, Sammelaenderungsergebnis Erwartet)[]
        {
            ("nur Personal", Eintrag(nurPersonal, Titel("x")), new Sammelaenderungsergebnis.EintragNichtGefunden(2)),
            ("veraltet", Eintrag(veraltet, "\"version\":1," + Titel("y")), new Sammelaenderungsergebnis.EintragVeraltet(2)),
            ("Klasse", Eintrag(a[2], "\"klasse\":\"gibt-es-nicht\""), new Sammelaenderungsergebnis.KlasseUnbekannt(2))
        };
        foreach (var fall in faelle)
        {
            var ergebnis = await welt.FuehreAusAsync(welt.Mi, $"{{\"aenderungen\":[{Eintrag(a[0], Titel("neu0"))},{Eintrag(a[1], Titel("neu1"))},{fall.Dritter}]}}");
            Assert.That(ergebnis, Is.EqualTo(fall.Erwartet), fall.Name);
        }

        Assert.That(new[] { await welt.TitelAsync(a[0]), await welt.TitelAsync(a[1]) }, Is.EqualTo(new[] { "Auf0", "Auf1" }));
        Assert.That(await welt.VerlaufszeilenAsync(), Is.EqualTo(vorher));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task G2_Wenn_der_Eintrag_eine_Aufgabe_betrifft_die_Jb_nur_sehen_darf_dann_403_mit_Index_und_nichts_geschrieben()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(2);

        var ergebnis = await welt.FuehreAusAsync(welt.Jb, Koerper((a[0], Titel("x")), (a[1], Titel("y"))));

        Assert.That(ergebnis, Is.EqualTo(new Sammelaenderungsergebnis.EintragOhneRecht(0)));
        Assert.That(await welt.TitelAsync(a[0]), Is.EqualTo("Auf0"));
    }

    [Test]
    public async Task B1_Wenn_ein_Eintrag_allein_kommt_dann_urteilt_der_Sammelweg_wie_der_Einzelweg_ueber_die_ganze_Welt()
    {
        await using var welt = await AnlegenAsync();
        var lese = welt.Felder.Lese;
        var e = await lese.LegeAnAsync(lese.Entwicklung, "nur E", "In Arbeit");
        var p = await lese.LegeAnAsync(lese.Personal, "nur P", "Zu erledigen");
        var verwaist = await lese.LegeOhnePlatzAnAsync("verwaist");
        var aufgaben = new[] { ("aE", e), ("aP", p), ("aEP", welt.Felder.Login), ("aV", verwaist), ("aX", Guid.NewGuid()) };
        var akteure = new (string, AngemeldeterBenutzer)[] { ("mi", welt.Mi), ("jb", welt.Jb), ("sa", welt.Superadmin) };

        foreach (var (akteurName, akteur) in akteure)
        {
            foreach (var (aufgabeName, aufgabe) in aufgaben)
            {
                var einzel = Urteil(await welt.Felder.AendertAsync(akteur, aufgabe, Felderwelt.Felder(titel: $"E{Guid.NewGuid():N}")));
                var sammel = Urteil(await welt.FuehreAusAsync(akteur, Koerper((aufgabe, Titel($"S{Guid.NewGuid():N}")))));
                Assert.That(sammel, Is.EqualTo(einzel), $"{akteurName} auf {aufgabeName}");
            }
        }
    }

    [Test]
    public async Task B6_Wenn_Mi_auf_Personal_nur_eingeladen_ist_dann_genuegt_irgendein_bearbeitbarer_Platz_und_nur_Personal_allein_ist_403()
    {
        await using var welt = await AnlegenAsync();
        await welt.Welt.GewaehreAsync(welt.Felder.Lese.Personal, welt.Mi, 1);
        var p = await welt.Felder.Lese.LegeAnAsync(welt.Felder.Lese.Personal, "nur P", "Zu erledigen");

        var aufDemMischplatz = await welt.FuehreAusAsync(welt.Mi, Koerper((welt.Felder.Login, Titel("ok"))));
        var nurEingeladen = await welt.FuehreAusAsync(welt.Mi, Koerper((welt.Felder.Login, Titel("ok2")), (p, Titel("nein"))));

        Assert.That(Geaendert(aufDemMischplatz).Zeilen, Has.Count.EqualTo(1));
        Assert.That(nurEingeladen, Is.EqualTo(new Sammelaenderungsergebnis.EintragOhneRecht(1)));
        Assert.That(await welt.TitelAsync(welt.Felder.Login), Is.EqualTo("ok"), "der zweite Aufruf schreibt auch den ersten Eintrag nicht");
    }

    [Test]
    public async Task C1_Wenn_eine_Aufgabe_verborgen_ist_dann_antwortet_der_Aufruf_wie_fuer_eine_nie_angelegte_an_jeder_Stelle()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(3);
        var verborgen = await welt.Felder.Lese.LegeAnAsync(welt.Felder.Lese.Personal, "verborgen", "Zu erledigen");
        var verwaist = await welt.Felder.Lese.LegeOhnePlatzAnAsync("verwaist");

        foreach (var stelle in new[] { 0, 1, 2 })
        {
            foreach (var versteckt in new[] { verborgen, verwaist })
            {
                var mitVerborgen = await welt.FuehreAusAsync(welt.Mi, KoerperMit(a, stelle, versteckt));
                var mitNieAngelegt = await welt.FuehreAusAsync(welt.Mi, KoerperMit(a, stelle, Guid.NewGuid()));
                Assert.That(mitVerborgen, Is.EqualTo(new Sammelaenderungsergebnis.EintragNichtGefunden(stelle)), $"Stelle {stelle}");
                Assert.That(mitNieAngelegt, Is.EqualTo(mitVerborgen), $"Stelle {stelle}");
            }
        }

        Assert.That(await welt.TitelAsync(a[0]), Is.EqualTo("Auf0"));
    }

    [Test]
    public async Task C8_Wenn_verborgen_verwaist_oder_nie_angelegt_dann_sind_Zahl_und_Text_der_Anweisungen_gleich()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(2);
        var verborgen = await welt.Felder.Lese.LegeAnAsync(welt.Felder.Lese.Personal, "verborgen", "Zu erledigen");
        var verwaist = await welt.Felder.Lese.LegeOhnePlatzAnAsync("verwaist");
        var texte = new List<string>();
        using var zaehler = new Befehlszaehler(welt.Verbindung, befehl => texte.Add(befehl.CommandText));

        var jeFall = new Dictionary<string, string[]>();
        foreach (var (name, kennung) in new[] { ("verborgen", verborgen), ("verwaist", verwaist), ("nie angelegt", Guid.NewGuid()) })
        {
            texte.Clear();
            await welt.FuehreAusAsync(welt.Mi, KoerperMit(a, 1, kennung));
            jeFall[name] = [.. texte];
        }

        Assert.That(jeFall["verwaist"], Is.EqualTo(jeFall["nie angelegt"]));
        Assert.That(jeFall["verborgen"], Is.EqualTo(jeFall["nie angelegt"]));
        Assert.That(jeFall["nie angelegt"], Is.Not.Empty);
    }

    [Test]
    public async Task C4_Wenn_Form_und_Zustand_zugleich_fehlen_dann_gewinnt_die_Form_vor_der_Datenbank()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(2);
        var verborgen = await welt.Felder.Lese.LegeAnAsync(welt.Felder.Lese.Personal, "verborgen", "Zu erledigen");
        using var zaehler = new Befehlszaehler(welt.Verbindung);
        var vor = zaehler.Stand;

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, $"{{\"aenderungen\":[{Eintrag(a[0], Titel("ok"))},{Eintrag(verborgen, Titel("x"))},{Eintrag(a[1], Titel("ok"))},{Eintrag(a[1], Titel(new string('x', 201)))}]}}");

        Assert.That(ergebnis, Is.EqualTo(new Sammelaenderungsergebnis.EintragUngueltig(3, "titel.ungueltig")));
        Assert.That(zaehler.Stand - vor, Is.Zero, "die Form aller Einträge kommt vor jeder Datenbank");
    }

    [Test]
    public async Task C7_E1_Wenn_dieselbe_Aufgabe_zweimal_kommt_dann_400_doppelt_mit_dem_zweiten_Index_gleich_fuer_verborgen_sichtbar_und_nie_angelegt()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(2);
        var verborgen = await welt.Felder.Lese.LegeAnAsync(welt.Felder.Lese.Personal, "verborgen", "Zu erledigen");

        foreach (var kennung in new[] { a[0], verborgen, Guid.NewGuid() })
        {
            var ergebnis = await welt.FuehreAusAsync(welt.Mi,
                $"{{\"aenderungen\":[{Eintrag(kennung, Titel("x"))},{Eintrag(a[1], Titel("y"))},{Eintrag(kennung, "\"version\":1")}]}}");
            Assert.That(ergebnis, Is.EqualTo(new Sammelaenderungsergebnis.Doppelt(2)));
        }

        var grossKlein = await welt.FuehreAusAsync(welt.Mi,
            $"{{\"aenderungen\":[{Eintrag(a[0], Titel("x"))},{{\"aufgabe\":\"{a[0].ToString().ToUpperInvariant()}\"}}]}}");
        Assert.That(grossKlein, Is.EqualTo(new Sammelaenderungsergebnis.Doppelt(1)), "gezählt über den Wert der Kennung, nicht über ihren Text");
        Assert.That(await welt.TitelAsync(a[0]), Is.EqualTo("Auf0"));
    }

    [Test]
    public async Task E4_Wenn_Duplikat_und_Formfehler_zugleich_kommen_dann_gewinnt_der_Formfehler()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(2);

        var ergebnis = await welt.FuehreAusAsync(welt.Mi,
            $"{{\"aenderungen\":[{Eintrag(a[0], Titel("x"))},{Eintrag(a[0], Titel("y"))},{Eintrag(a[1], Titel(new string('x', 201)))}]}}");

        Assert.That(ergebnis, Is.EqualTo(new Sammelaenderungsergebnis.EintragUngueltig(2, "titel.ungueltig")));
    }

    [Test]
    public async Task D1_Wenn_5001_Eintraege_kommen_dann_kein_Datenbankzugriff_und_400_zu_gross_bei_5000_gilt_es()
    {
        await using var welt = await AnlegenAsync();
        using var zaehler = new Befehlszaehler(welt.Verbindung);
        var vor = zaehler.Stand;
        var zuViele = "{\"aenderungen\":[" + string.Join(',', Enumerable.Range(0, 5001).Select(_ => "{}")) + "]}";

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, zuViele);

        Assert.That(ergebnis, Is.TypeOf<Sammelaenderungsergebnis.ZuViele>());
        Assert.That(zaehler.Stand - vor, Is.Zero);
    }

    [TestCase("{\"aenderungen\":[]}", "Leer")]
    [TestCase("{}", "AnfrageUngueltig")]
    [TestCase("{\"aenderungen\":null}", "AnfrageUngueltig")]
    [TestCase("{\"aenderungen\":{}}", "AnfrageUngueltig")]
    [TestCase("[]", "AnfrageUngueltig")]
    [TestCase("null", "AnfrageUngueltig")]
    [TestCase("", "AnfrageUngueltig")]
    [TestCase("  ", "AnfrageUngueltig")]
    [TestCase("{\"aenderungen\":[{}],\"aenderungen\":[{}]}", "AnfrageUngueltig")]
    [TestCase("{\"aenderungen\":[{}],\"foo\":1}", "AnfrageUngueltig")]
    [TestCase("{\"aenderungen\":[{}],\"zeitpunkt\":\"2026-01-01T00:00:00Z\"}", "AnfrageUngueltig")]
    public async Task D2_Wenn_die_Wurzel_leer_oder_falsch_ist_dann_der_Code_des_ganzen_Aufrufs_ohne_Index(string koerper, string erwartet)
    {
        await using var welt = await AnlegenAsync();

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, koerper);

        Assert.That(ergebnis.GetType().Name, Is.EqualTo(erwartet));
    }

    [TestCase("1", 0)]
    [TestCase("\"x\"", 0)]
    [TestCase("null", 0)]
    [TestCase("[]", 0)]
    [TestCase("true", 0)]
    public async Task D7_Wenn_ein_Eintrag_kein_Objekt_ist_dann_400_anfrage_mit_seinem_Index(string eintrag, int index)
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(1);

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, $"{{\"aenderungen\":[{eintrag},{Eintrag(a[0], Titel("x"))}]}}");

        Assert.That(ergebnis, Is.EqualTo(new Sammelaenderungsergebnis.EintragUngueltig(index, "anfrage.ungueltig")));
    }

    [Test]
    public async Task D9_G6_Wenn_nichts_zu_aendern_ist_dann_bleibt_die_Version_ohne_Verlauf_und_Meldung_und_nur_Aenderungen_steigen_um_eins()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(3);

        var nichts = await welt.FuehreAusAsync(welt.Mi, Koerper((a[0], ""), (a[1], Titel("Auf1") + ",\"version\":1")));
        var gemischt = await welt.FuehreAusAsync(welt.Mi, Koerper((a[0], Titel("neu")), (a[1], ""), (a[2], "\"version\":1")));

        Assert.That(nichts, Is.TypeOf<Sammelaenderungsergebnis.Unveraendert>());
        Assert.That(((Sammelaenderungsergebnis.Unveraendert)nichts).Zeilen.Select(zeile => (zeile.Version, zeile.Geaendert)), Is.EqualTo(new[] { (1, false), (1, false) }));
        Assert.That(Geaendert(gemischt).Zeilen.Select(zeile => (zeile.Version, zeile.Geaendert)), Is.EqualTo(new[] { (2, true), (1, false), (1, false) }));
        Assert.That(await welt.VerlaufszeilenAsync(), Is.EqualTo(1));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1), "nur der zweite Aufruf meldet");
        Assert.That(new[] { await welt.VersionAsync(a[0]), await welt.VersionAsync(a[1]), await welt.VersionAsync(a[2]) }, Is.EqualTo(new[] { 2, 1, 1 }),
            "die gespeicherte Version, nicht nur die gemeldete: nur die Änderung steigt, und um eins (M15)");
    }

    [Test]
    public async Task G5_Wenn_eine_Version_nicht_mehr_gilt_dann_409_am_ersten_betroffenen_Eintrag_und_nichts_wird_geaendert()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(3);
        Felderwelt.Geaendert(await welt.Felder.AendertAsync(welt.Mi, a[1], Felderwelt.Felder(titel: "zwischendurch")));

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, Koerper((a[0], Titel("neu") + ",\"version\":1"), (a[1], Titel("neu") + ",\"version\":1"), (a[2], Titel("neu"))));

        Assert.That(ergebnis, Is.EqualTo(new Sammelaenderungsergebnis.EintragVeraltet(1)));
        Assert.That(await welt.TitelAsync(a[0]), Is.EqualTo("Auf0"));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public async Task G3_Wenn_der_Haken_nach_einem_Schreibblock_wirft_dann_hinterlaesst_der_Aufruf_nichts(int block)
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(2);
        var haken = new Sammelhaken(null, (nummer, _) => nummer == block ? throw new InvalidOperationException("Fehler im Block") : Task.CompletedTask, null);
        var koerper = Koerper((a[0], Titel("neu") + ",\"labels\":[\"ui\"],\"beschreibung\":\"Text\",\"faellig\":\"2026-12-24\""), (a[1], Titel("neu1")));

        Assert.ThrowsAsync<InvalidOperationException>(() => welt.FuehreAusAsync(welt.Mi, koerper, haken));

        Assert.That(new[] { await welt.TitelAsync(a[0]), await welt.TitelAsync(a[1]) }, Is.EqualTo(new[] { "Auf0", "Auf1" }));
        Assert.That(await welt.VersionAsync(a[0]), Is.EqualTo(1));
        Assert.That(await welt.VerlaufszeilenAsync(), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeLabel WHERE AufgabeId = '{a[0]}';"), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeBeschreibung WHERE AufgabeId = '{a[0]}';"), Is.Zero);
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task I3_Wenn_die_Meldung_kommt_dann_ist_der_Stand_schon_festgeschrieben_und_das_archivierte_Board_bekommt_keine()
    {
        await using var welt = await AnlegenAsync();
        var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Welt, "Archiv");
        await welt.Welt.GewaehreAsync(archiv, welt.Mi, 2);
        var a = await welt.LegeVieleAnAsync(1);
        await welt.Felder.Lese.LegeAuchAufAsync(archiv, "Zu erledigen", a[0]);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Board SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = {welt.Superadmin.Id} WHERE Id = {archiv.Id};");
        welt.Verteiler.Probe = async () => await welt.TitelAsync(a[0]) == "neu";

        Geaendert(await welt.FuehreAusAsync(welt.Mi, Koerper((a[0], Titel("neu")))));

        Assert.That(welt.Verteiler.ProbeErgebnisse, Is.EqualTo(new[] { true }), "genau eine Meldung, und beim Eintreffen ist der Stand lesbar");
        Assert.That(welt.Verteiler.Meldungen.Single().BoardId, Is.EqualTo(welt.Felder.Lese.Entwicklung.Id));
    }

    [Test]
    public async Task I5_Wenn_5000_Aufgaben_eines_Boards_sich_aendern_dann_kommt_genau_eine_Meldung_mit_der_Zahl()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(5000);

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, Koerper(a.Select((kennung, stelle) => (kennung, Titel($"Neu{stelle}"))).ToArray()));

        Assert.That(Geaendert(ergebnis).Zeilen, Has.Count.EqualTo(5000));
        var meldung = welt.Verteiler.Meldungen.Single();
        Assert.That((meldung.BoardId, meldung.Art, meldung.Zahl), Is.EqualTo((welt.Felder.Lese.Entwicklung.Id, "aufgaben.geaendert", (int?)5000)));
        Assert.That(await welt.TitelAsync(a[4999]), Is.EqualTo("Neu4999"));
    }

    [Test]
    public async Task I6_Wenn_Titel_und_Labels_mehrerer_Aufgaben_aendern_dann_hat_jede_die_Historienzeilen_des_Einzelwegs_in_derselben_Folge()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(2);
        var einzel = await welt.Felder.Lese.LegeAnAsync(welt.Felder.Lese.Entwicklung, "Einzeln", "In Arbeit");
        Felderwelt.Geaendert(await welt.Felder.AendertAsync(welt.Mi, einzel,
            Felderwelt.Felder("Neu", new Feldwert("bug"), ["ui", "Team"], new Feldwert("2026-12-24"), beschreibung: "Text")));

        Geaendert(await welt.FuehreAusAsync(welt.Mi, Koerper((a[0], Titel("Neu") + ",\"klasse\":\"bug\",\"labels\":[\"ui\",\"Team\"],\"faellig\":\"2026-12-24\",\"beschreibung\":\"Text\""),
            (a[1], Titel("Neu") + ",\"klasse\":\"bug\",\"labels\":[\"ui\",\"Team\"],\"faellig\":\"2026-12-24\",\"beschreibung\":\"Text\""))));

        var erwartet = await welt.Felder.HistorieAsync(einzel);
        Assert.That(erwartet, Has.Length.EqualTo(5));
        foreach (var kennung in a)
        {
            var historie = await welt.Felder.HistorieAsync(kennung);
            Assert.That(historie.Select(Ohne(kennung, "Auf")), Is.EqualTo(erwartet.Select(Ohne(einzel, "Einzeln"))));
        }
    }

    private static Func<string, string> Ohne(Guid _, string altTitel) => zeile => zeile.Replace(altTitel + "0", "T").Replace(altTitel + "1", "T").Replace(altTitel, "T");

    private static string Eintrag(Guid aufgabe, string felder) => EintragText(aufgabe, felder);

    private static string KoerperMit(Guid[] sichtbare, int stelle, Guid eintrag)
    {
        var kennungen = sichtbare.ToList();
        kennungen[stelle] = eintrag;
        return Koerper(kennungen.Select(kennung => (kennung, Titel("neu" + Guid.NewGuid().ToString("N")))).ToArray());
    }

    private static string Urteil(Aenderungsergebnis ergebnis) => ergebnis switch
    {
        Aenderungsergebnis.AufgabeGeaendert or Aenderungsergebnis.AufgabeUnveraendert => "200",
        Aenderungsergebnis.AenderungOhneSichtbareAufgabe => "404",
        Aenderungsergebnis.OhneBearbeitungsrecht => "403",
        Aenderungsergebnis.StandVeraltet => "409",
        _ => "400"
    };

    private static string Urteil(Sammelaenderungsergebnis ergebnis) => ergebnis switch
    {
        Sammelaenderungsergebnis.Geaendert or Sammelaenderungsergebnis.Unveraendert => "200",
        Sammelaenderungsergebnis.EintragNichtGefunden => "404",
        Sammelaenderungsergebnis.EintragOhneRecht => "403",
        Sammelaenderungsergebnis.EintragVeraltet => "409",
        _ => "400"
    };
}
