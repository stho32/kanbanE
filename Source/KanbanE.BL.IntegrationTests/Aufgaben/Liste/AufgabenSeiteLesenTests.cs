using KanbanE.BL.Aufgaben.Liste;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Liste;

// B1460 bis B1469 (R00143, ADR-0097; Angriffsmatrix I0035 B, D, F, I): die Liste gegen die Rechte-Matrix, die Orakel der Filter, den Cursor und die Zahl der Abfragen.
[TestFixture]
public sealed class AufgabenSeiteLesenTests
{
    private Aufgabenlistenwelt _welt = null!;

    [SetUp]
    public async Task SetUp() => _welt = await Aufgabenlistenwelt.AnlegenAsync();

    [TearDown]
    public async Task TearDown() => await _welt.DisposeAsync();

    // B1: eine Regel. Die Menge der Liste ist je Benutzerart und limit genau die Menge, für die SiehtDieAufgabe gilt (der Allquantor über Benutzer × Aufgaben × limit).
    [TestCase(1)]
    [TestCase(50)]
    [TestCase(200)]
    public async Task B1_Wenn_die_Liste_ueber_alle_Seiten_gelesen_wird_dann_ist_sie_je_Benutzerart_genau_die_Menge_nach_SiehtDieAufgabe(int limit)
    {
        foreach (var (name, benutzer) in _welt.Benutzerarten)
        {
            var erwartet = new List<Guid>();
            foreach (var aufgabe in _welt.AlleAufgaben)
            {
                var plaetze = await new SqlZugriff().MitVerbindungAsync(_welt.Verbindung, sql => new PlatzRepository().LiesSichtbareDerAufgabeAsync(sql, benutzer, aufgabe, default));
                if (plaetze.SiehtDieAufgabe)
                {
                    erwartet.Add(aufgabe);
                }
            }

            var geliefert = (await _welt.AlleAsync(benutzer, limit)).Select(element => element.Karte.Aufgabe).ToList();

            Assert.That(geliefert, Is.EquivalentTo(erwartet), $"{name}, limit {limit}");
        }
    }

    // Die Rechte-Matrix der Angriffsmatrix (B), je Zelle ausgeschrieben, damit die Äquivalenz nicht aus Versehen auf beiden Seiten dasselbe falsch sagt.
    [Test]
    public async Task B1_Die_Liste_zeigt_je_Benutzerart_genau_die_Aufgaben_der_Rechte_Matrix_neueste_zuerst()
    {
        Assert.That(await Titel(_welt.Sa), Is.EqualTo(new[] { "aV", "aEAR", "aGL", "aG", "aEP", "aP", "aE" }),
            "SA: aE aP aEP aG aEAR (nur E) und die ohne Board aV, aGL (nur auf gelöschtem Board, ADR-0123 Nachtrag); nicht aAR (nur archiviert)");
        Assert.That(await Titel(_welt.Ad), Is.EqualTo(new[] { "aEAR", "aEP", "aE" }));
        Assert.That(await Titel(_welt.Ei), Is.EqualTo(new[] { "aEAR", "aEP", "aE" }));
        Assert.That(await Titel(_welt.Ke), Is.Empty);
        Assert.That(await Titel(_welt.Fr), Is.EqualTo(new[] { "aG", "aEP", "aP" }), "FR: P und G; aEP nur über P");
    }

    [Test]
    public async Task B3_Wenn_eine_Aufgabe_auf_zwei_Boards_liegt_dann_nennt_die_Antwort_nur_die_sichtbaren_Boards()
    {
        var ei = (await _welt.AlleAsync(_welt.Ei, 50)).Single(element => element.Karte.Titel == "aEP");
        var fr = (await _welt.AlleAsync(_welt.Fr, 50)).Single(element => element.Karte.Titel == "aEP");
        var sa = (await _welt.AlleAsync(_welt.Sa, 50)).Single(element => element.Karte.Titel == "aEP");

        Assert.That(ei.Boards.Select(board => board.Slug), Is.EqualTo(new[] { _welt.E.Slug }));
        Assert.That(fr.Boards.Select(board => board.Slug), Is.EqualTo(new[] { _welt.P.Slug }));
        Assert.That(sa.Boards.Select(board => board.Slug), Is.EquivalentTo(new[] { _welt.E.Slug, _welt.P.Slug }));
        Assert.That(ei.Boards.Single().Titel, Is.EqualTo("Entwicklung"));
        Assert.That(ei.Boards.Single().Spaltenname, Is.EqualTo("In Arbeit"));
    }

    [Test]
    public async Task B4_B5_Wenn_der_Superadmin_liest_dann_fehlt_die_nur_archivierte_Aufgabe_und_die_ohne_Board_hat_keine_Boards()
    {
        var sa = await _welt.AlleAsync(_welt.Sa, 50);

        Assert.That(sa.Select(element => element.Karte.Titel), Does.Not.Contain("aAR"), "nur auf einem archivierten Board: für alle unsichtbar");
        Assert.That(sa.Single(element => element.Karte.Titel == "aV").Boards, Is.Empty);
        Assert.That(sa.Single(element => element.Karte.Titel == "aGL").Boards, Is.Empty, "nur auf einem gelöschten Board: ohne Board, die Antwort nennt das gelöschte Board nicht");
        Assert.That(sa.Single(element => element.Karte.Titel == "aEAR").Boards.Select(board => board.Slug), Is.EqualTo(new[] { _welt.E.Slug }));
    }

    // B2/F3: eine verborgene Aufgabe verändert die Antwort nicht — nicht vor, nicht in und nicht nach der Seite, auch nicht das weiter.
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public async Task B2_Wenn_verborgene_Aufgaben_vor_in_oder_nach_der_Seite_liegen_dann_sind_die_Seiten_gleich(int limit)
    {
        await Datenbank.FuehreAusAsync(_welt.Verbindung, "UPDATE dbo.Aufgabe SET Eingang = Eingang * 10;");
        var versteckte = new[] { _welt.AP, _welt.AG, _welt.AAR, _welt.AGL, _welt.AV };
        var sichtbareEingaenge = new[] { 10L, 30L, 70L };
        var anordnungen = new (string Name, long[] Eingaenge)[]
        {
            ("unterhalb aller", [1, 2, 3, 4, 5]),
            ("zwischen den Sichtbaren", [15, 25, 35, 55, 75]),
            ("oberhalb aller", [1001, 1002, 1003, 1004, 1005])
        };
        var signaturen = new List<string>();
        foreach (var (name, eingaenge) in anordnungen)
        {
            for (var index = 0; index < versteckte.Length; index++)
            {
                await Datenbank.FuehreAusAsync(_welt.Verbindung, $"UPDATE dbo.Aufgabe SET Eingang = {eingaenge[index]} WHERE Id = '{versteckte[index]}';");
            }

            var alle = new List<string>();
            string? nach = null;
            do
            {
                var paare = nach is null ? new[] { ("limit", limit.ToString()) } : [("limit", limit.ToString()), ("nach", nach)];
                var seite = await _welt.SeiteAsync(_welt.Ei, paare);
                alle.Add(Aufgabenlistenwelt.Signatur(seite));
                nach = seite.Weiter?.AlsText();
            }
            while (nach is not null);

            signaturen.Add(string.Join("\n", alle));
            Assert.That(sichtbareEingaenge, Is.Not.Empty, name);
        }

        Assert.That(signaturen.Distinct().Count(), Is.EqualTo(1), "Anordnung der Verborgenen ändert Seiten oder weiter:\n" + string.Join("\n---\n", signaturen));
    }

    [Test]
    public async Task F3_Wenn_nur_Verborgene_folgen_dann_ist_weiter_leer_und_bei_einem_sichtbaren_Rest_der_Eingang_der_letzten_gelieferten_Zeile()
    {
        var aufEi = await _welt.SeiteAsync(_welt.Ei, ("limit", "2"));
        var danach = await _welt.SeiteAsync(_welt.Ei, ("limit", "2"), ("nach", aufEi.Weiter!.AlsText()));
        var einzel = await _welt.SeiteAsync(_welt.Ei, ("limit", "1"));

        Assert.That(aufEi.Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aEAR", "aEP" }));
        Assert.That(danach.Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aE" }));
        Assert.That(danach.Weiter, Is.Null, "unterhalb von aE gibt es nichts mehr");
        Assert.That(einzel.Weiter!.Eingang, Is.EqualTo(await EingangAsync(_welt.AEAR)), "der Eingang der letzten gelieferten Zeile, nicht der (limit+1)-ten");
        var ke = await _welt.SeiteAsync(_welt.Ke, ("limit", "1"));
        Assert.That(ke.Aufgaben, Is.Empty);
        Assert.That(ke.Weiter, Is.Null, "kein Cursor, weil es Zeilen gäbe, die der Aufrufer nicht sieht");
    }

    [Test]
    public async Task F3_Wenn_nach_genau_limit_sichtbaren_Treffern_nur_Verborgene_folgen_dann_ist_weiter_leer()
    {
        var seite = await _welt.SeiteAsync(_welt.Fr, ("limit", "3"));

        Assert.That(seite.Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aG", "aEP", "aP" }));
        Assert.That(seite.Weiter, Is.Null, "darunter liegen nur aE und Verborgene");
    }

    [TestCase(0L)]
    [TestCase(-7L)]
    [TestCase(long.MaxValue)]
    [TestCase(long.MinValue)]
    public async Task F4_Wenn_der_Cursor_eine_beliebige_Zahl_traegt_dann_ist_die_Antwort_eine_Seite_und_nie_ein_Fehler(long eingang)
    {
        var ergebnis = await _welt.LiesAsync(_welt.Sa, ("nach", new Aufgabencursor(eingang).AlsText()));

        Assert.That(ergebnis, Is.TypeOf<Aufgabenseitenergebnis.Gelesen>());
        var titel = ((Aufgabenseitenergebnis.Gelesen)ergebnis).Seite.Aufgaben.Count;
        Assert.That(titel, Is.EqualTo(eingang == long.MaxValue ? 7 : 0), "SA sieht sieben: aE aP aEP aG aEAR auf Boards, aV ohne Board und aGL nur auf gelöschtem Board (ADR-0123 Nachtrag); aAR nur archiviert nicht");
    }

    [Test]
    public async Task F1_Wenn_der_Cursor_den_Eingang_einer_verborgenen_Aufgabe_traegt_dann_kommt_nur_Sichtbares_darunter()
    {
        var cursor = new Aufgabencursor(await EingangAsync(_welt.AP)).AlsText();

        var ei = await _welt.SeiteAsync(_welt.Ei, ("nach", cursor));
        var ke = await _welt.SeiteAsync(_welt.Ke, ("nach", cursor));

        Assert.That(ei.Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aE" }));
        Assert.That(ke.Aufgaben, Is.Empty);
    }

    // D1: Board — verborgen, nicht vorhanden, archiviert und gelöscht antworten gleich (auch für den Superadmin).
    [TestCase("personal")]
    [TestCase("gibt-es-nicht")]
    [TestCase("archiv")]
    [TestCase("geloescht")]
    public async Task D1_Wenn_das_Board_dem_Aufrufer_nicht_sichtbar_ist_dann_ist_die_Antwort_BoardUnbekannt(string board)
    {
        foreach (var benutzer in new[] { _welt.Ei, _welt.Ke })
        {
            Assert.That(await _welt.LiesAsync(benutzer, ("board", board)), Is.EqualTo(new Aufgabenseitenergebnis.BoardUnbekannt()));
        }

        var archiviertOderGeloescht = board is "archiv" or "geloescht";
        Assert.That(await _welt.LiesAsync(_welt.Sa, ("board", board)), archiviertOderGeloescht || board == "gibt-es-nicht" ? Is.EqualTo(new Aufgabenseitenergebnis.BoardUnbekannt()) : Is.TypeOf<Aufgabenseitenergebnis.Gelesen>());
        Assert.That(await _welt.LiesAsync(_welt.Ad, ("board", board), ("limit", "0")), Is.EqualTo(new Aufgabenseitenergebnis.FormFalsch(Aufgabenformgrund.Limit)), "A6: die Form vor der Existenz");
    }

    [Test]
    public async Task D1_Wenn_das_Board_sichtbar_ist_dann_zeigt_die_Liste_nur_seine_Aufgaben()
    {
        var ei = await _welt.SeiteAsync(_welt.Ei, ("board", "entwicklung"));
        var sa = await _welt.SeiteAsync(_welt.Sa, ("board", "personal"));

        Assert.That(ei.Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aEAR", "aEP", "aE" }));
        Assert.That(sa.Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aEP", "aP" }), "mit Board-Filter fehlt die verwaiste Aufgabe");
    }

    [Test]
    public async Task D2_Wenn_die_Spalte_nicht_zum_Board_gehoert_dann_ist_die_Antwort_SpalteUnbekannt_gleich_fuer_verborgen_und_nicht_vorhanden()
    {
        var spalteE = Boards.Boardwelt.Spalte(_welt.E, "In Arbeit").Id;
        var spalteP = Boards.Boardwelt.Spalte(_welt.P, "In Arbeit").Id;

        Assert.That(await _welt.LiesAsync(_welt.Ei, ("board", "entwicklung"), ("spalte", spalteP.ToString())), Is.EqualTo(new Aufgabenseitenergebnis.SpalteUnbekannt()));
        Assert.That(await _welt.LiesAsync(_welt.Ei, ("board", "entwicklung"), ("spalte", "999999")), Is.EqualTo(new Aufgabenseitenergebnis.SpalteUnbekannt()));
        Assert.That(await _welt.LiesAsync(_welt.Ei, ("board", "personal"), ("spalte", spalteP.ToString())), Is.EqualTo(new Aufgabenseitenergebnis.BoardUnbekannt()));
        var kontrolle = await _welt.SeiteAsync(_welt.Ei, ("board", "entwicklung"), ("spalte", spalteE.ToString()));
        Assert.That(kontrolle.Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aEAR", "aEP", "aE" }));
    }

    [Test]
    public async Task D3_Wenn_ein_Label_nur_auf_einer_verborgenen_Aufgabe_steht_dann_ist_die_Antwort_gleich_der_fuer_ein_Label_das_es_nirgends_gibt()
    {
        await SetzeLabelAsync(_welt.AP, "Nur-P");
        await SetzeLabelAsync(_welt.AE, "Nur-E");
        await SetzeLabelAsync(_welt.AE, "Gemeinsam", 2);
        await SetzeLabelAsync(_welt.AP, "Gemeinsam", 2);

        var verborgen = await _welt.SeiteAsync(_welt.Ei, ("label", "nur-p"));
        var gross = await _welt.SeiteAsync(_welt.Ei, ("label", "NUR-P"));
        var nirgends = await _welt.SeiteAsync(_welt.Ei, ("label", "gibt-es-nirgends"));
        var kontrolle = await _welt.SeiteAsync(_welt.Ei, ("label", "nur-e"));
        var schnitt = await _welt.SeiteAsync(_welt.Ei, ("label", "gemeinsam"));

        Assert.That(new[] { Aufgabenlistenwelt.Signatur(verborgen), Aufgabenlistenwelt.Signatur(gross) }, Is.All.EqualTo(Aufgabenlistenwelt.Signatur(nirgends)));
        Assert.That(verborgen.Aufgaben, Is.Empty);
        Assert.That(verborgen.Weiter, Is.Null);
        Assert.That(kontrolle.Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aE" }));
        Assert.That(schnitt.Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aE" }), "D8: nur der sichtbare Treffer");
    }

    [Test]
    public async Task D4_Wenn_zustaendige_gelesen_wird_dann_gilt_ein_Kuerzel_im_Verzeichnis_ohne_Treffer_als_leere_Seite_und_ein_unbekanntes_als_Filterwert_unbekannt()
    {
        await Datenbank.FuehreAusAsync(_welt.Verbindung, $"""
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm) VALUES (N'zp', N'Zp', 1, SYSDATETIMEOFFSET());
            INSERT INTO dbo.AufgabeZustaendige (AufgabeId, PersonId)
                 SELECT '{_welt.AP}', Id FROM dbo.Person WHERE Kuerzel = N'zp';
            INSERT INTO dbo.AufgabeZustaendige (AufgabeId, PersonId)
                 SELECT '{_welt.AE}', Id FROM dbo.Person WHERE Kuerzel = N'ei';
            """);

        var verzeichnis = await _welt.SeiteAsync(_welt.Ei, ("zustaendige", "zp"));
        var eigene = await _welt.SeiteAsync(_welt.Ei, ("zustaendige", "ei"));

        Assert.That(verzeichnis.Aufgaben, Is.Empty, "zp steht im Verzeichnis, die Aufgabe ist verborgen");
        Assert.That(eigene.Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aE" }));
        Assert.That(await _welt.LiesAsync(_welt.Ei, ("zustaendige", "nie")), Is.EqualTo(new Aufgabenseitenergebnis.FilterwertUnbekannt()), "nie vergeben und abgelöst sind nicht zu unterscheiden");
        Assert.That(await _welt.LiesAsync(_welt.Ei, ("zustaendige", "ZP")), Is.EqualTo(new Aufgabenseitenergebnis.FormFalsch(Aufgabenformgrund.Filter)));
    }

    [Test]
    public async Task D5_Wenn_signal_gelesen_wird_dann_zaehlt_any_nur_sichtbare_Aufgaben_und_ein_unbekannter_Schluessel_ist_400()
    {
        await Datenbank.FuehreAusAsync(_welt.Verbindung, $"""
            INSERT INTO dbo.Signal (Schluessel) VALUES ('sigp'), ('sige');
            INSERT INTO dbo.AufgabeSignal (AufgabeId, SignalId) SELECT '{_welt.AP}', Id FROM dbo.Signal WHERE Schluessel = 'sigp';
            INSERT INTO dbo.AufgabeSignal (AufgabeId, SignalId) SELECT '{_welt.AE}', Id FROM dbo.Signal WHERE Schluessel = 'sige';
            """);

        var verborgen = await _welt.SeiteAsync(_welt.Ei, ("signal", "sigp"));
        var irgendeines = await _welt.SeiteAsync(_welt.Ei, ("signal", "any"));
        var eigenes = await _welt.SeiteAsync(_welt.Ei, ("signal", "sige"));

        Assert.That(verborgen.Aufgaben, Is.Empty);
        Assert.That(irgendeines.Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aE" }));
        Assert.That(eigenes.Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aE" }));
        Assert.That(await _welt.LiesAsync(_welt.Ei, ("signal", "gibt-es-nicht")), Is.EqualTo(new Aufgabenseitenergebnis.FilterwertUnbekannt()));
        Assert.That(await _welt.LiesAsync(_welt.Ei, ("signal", "due")), Is.EqualTo(new Aufgabenseitenergebnis.FilterwertUnbekannt()));
    }

    // D6: die Klasse ist nur bekannt, wenn die Vorgabe oder ein sichtbares Board sie führt: eine nur von P eingeführte Klasse antwortet für EI wie eine, die es nirgends gibt.
    [Test]
    public async Task D6_Wenn_eine_Klasse_nur_ein_verborgenes_Board_fuehrt_dann_antwortet_die_Liste_wie_fuer_eine_Klasse_die_es_nirgends_gibt()
    {
        await Datenbank.FuehreAusAsync(_welt.Verbindung, $"""
            INSERT INTO dbo.Klasse (Schluessel) VALUES ('klp');
            INSERT INTO dbo.BoardKlassenwahl (BoardId, Quelle, GesetztAm, GesetztVonBenutzerId) VALUES ({_welt.P.Id}, 'eigene', SYSDATETIMEOFFSET(), {_welt.Sa.Id});
            INSERT INTO dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT {_welt.P.Id}, Id, N'Klasse P', 'rot', 1, SYSDATETIMEOFFSET(), {_welt.Sa.Id}, SYSDATETIMEOFFSET(), {_welt.Sa.Id}
                   FROM dbo.Klasse WHERE Schluessel = 'klp';
            UPDATE dbo.Aufgabe SET KlasseId = (SELECT Id FROM dbo.Klasse WHERE Schluessel = 'klp') WHERE Id = '{_welt.AP}';
            """);

        await Datenbank.FuehreAusAsync(_welt.Verbindung, $"""
            INSERT INTO dbo.Klasse (Schluessel) VALUES ('bug');
            INSERT INTO dbo.Klassenvorgabe (KlasseId, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT Id, N'Fehler', 'rot', SYSDATETIMEOFFSET(), {_welt.Sa.Id} FROM dbo.Klasse WHERE Schluessel = 'bug';
            """);
        foreach (var benutzer in new[] { _welt.Ei, _welt.Ke })
        {
            Assert.That(await _welt.LiesAsync(benutzer, ("klasse", "klp")), Is.EqualTo(await _welt.LiesAsync(benutzer, ("klasse", "gibt-es-nicht"))), "byte-gleich");
        }

        Assert.That((await _welt.SeiteAsync(_welt.Fr, ("klasse", "klp"))).Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aP" }), "FR sieht P");
        Assert.That((await _welt.SeiteAsync(_welt.Sa, ("klasse", "klp"))).Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aP" }));
        Assert.That((await _welt.SeiteAsync(_welt.Ei, ("klasse", "none"))).Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aEAR", "aEP", "aE" }));
        Assert.That((await _welt.SeiteAsync(_welt.Ei, ("klasse", "bug"))).Aufgaben, Is.Empty, "Kontrolle: Vorgabeschlüssel bekannt, kein Treffer");
        var klassenvorgabe = await Datenbank.LiesWertAsync(_welt.Verbindung, "SELECT TOP (1) k.Schluessel FROM dbo.Klassenvorgabe kv JOIN dbo.Klasse k ON k.Id = kv.KlasseId ORDER BY kv.Position;");
        Assert.That(await _welt.LiesAsync(_welt.Ke, ("klasse", (string)klassenvorgabe!)), Is.TypeOf<Aufgabenseitenergebnis.Gelesen>());
    }

    [TestCase("' OR 1=1 --")]
    [TestCase("'; WAITFOR DELAY '0:0:5'--")]
    [TestCase("%' OR '%'='")]
    [TestCase("[")]
    [TestCase("^")]
    [TestCase("\\")]
    [TestCase("_")]
    [TestCase("%")]
    public async Task D10_Wenn_ein_Filterwert_SQL_enthaelt_dann_ist_er_nur_Text_und_die_Menge_wird_nie_groesser(string wert)
    {
        var ohne = await _welt.AlleAsync(_welt.Ei, 50);
        var uhr = System.Diagnostics.Stopwatch.StartNew();

        foreach (var name in new[] { "board", "label", "klasse", "signal", "zustaendige", "nach", "spalte" })
        {
            var ergebnis = await _welt.LiesAsync(_welt.Ei, (name, wert));
            if (ergebnis is Aufgabenseitenergebnis.Gelesen gelesen)
            {
                Assert.That(gelesen.Seite.Aufgaben.Count, Is.LessThanOrEqualTo(ohne.Count), name);
            }
        }

        Assert.That(uhr.Elapsed, Is.LessThan(TimeSpan.FromSeconds(4)), "keine Verzögerung durch eingeschleustes WAITFOR");
    }

    [Test]
    public async Task D9_Wenn_ein_Label_mit_Umlaut_gefaltet_gesucht_wird_dann_trifft_es_wie_beim_Schreiben()
    {
        await SetzeLabelAsync(_welt.AE, "Über");

        Assert.That((await _welt.SeiteAsync(_welt.Ei, ("label", "über"))).Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aE" }));
        Assert.That((await _welt.SeiteAsync(_welt.Ei, ("label", "ÜBER"))).Aufgaben, Has.Count.EqualTo(1));
        Assert.That((await _welt.SeiteAsync(_welt.Ei, ("label", "ueber"))).Aufgaben, Is.Empty);
    }

    // I1: die Zahl der Abfragen hängt weder von limit noch von der Zahl der Verborgenen ab.
    [TestCase(1)]
    [TestCase(50)]
    [TestCase(200)]
    public async Task I1_Wenn_limit_waechst_dann_bleibt_die_Zahl_der_Abfragen_gleich_und_hoechstens_vier(int limit)
    {
        await _welt.LegeAnAsync(_welt.E, "weitere 1");
        await _welt.LegeAnAsync(_welt.P, "weitere 2");

        var einfach = await MassAsync(_welt.Sa, ("limit", limit.ToString()));
        var gefiltert = await MassAsync(_welt.Ei, ("limit", limit.ToString()), ("board", "entwicklung"), ("klasse", "none"), ("signal", "any"), ("zustaendige", "ei"), ("label", "x"));

        Assert.That(einfach.Abfragen, Is.EqualTo(2), "die Seite und die Boards");
        Assert.That(gefiltert.Abfragen, Is.LessThanOrEqualTo(4));
        Assert.That(gefiltert.Abfragen, Is.EqualTo(2), "bei leerer Seite entfällt die Abfrage der Boards, die Auflösung kommt dazu; hier sind es Auflösung und Seite");
    }

    [Test]
    public async Task I1_Die_Zahl_der_Abfragen_ist_bei_jedem_limit_dieselbe()
    {
        for (var index = 0; index < 5; index++)
        {
            await _welt.LegeAnAsync(_welt.E, "Fuellung " + index);
        }

        var eins = await MassAsync(_welt.Ei, ("limit", "1"));
        var fuenfzig = await MassAsync(_welt.Ei, ("limit", "50"));
        var zweihundert = await MassAsync(_welt.Ei, ("limit", "200"));

        Assert.That(new[] { fuenfzig.Abfragen, zweihundert.Abfragen }, Is.All.EqualTo(eins.Abfragen));
        Assert.That(eins.Abfragen, Is.LessThanOrEqualTo(4));
    }

    // F7: Lauf unter Veränderung. Die Störer greifen an festen Stellen ein (nach jeder gelieferten Seite), in einer Reihenfolge, die ein Startwert bestimmt; nichts hängt an Wartezeit.
    [TestCase(11)]
    [TestCase(23)]
    [TestCase(5003)]
    public async Task F7_Wenn_waehrend_des_Laufs_angelegt_bewegt_und_archiviert_wird_dann_kommt_jede_durchgehend_passende_Aufgabe_genau_einmal(int startwert)
    {
        var bestand = (await _welt.PlatziereVieleAufEAsync(30)).ToHashSet();
        var zufall = new Random(startwert);
        var staerungen = new Func<int, Task>[]
        {
            async nummer => await _welt.LegeAnAsync(_welt.E, "neu " + nummer),
            async nummer => await _welt.LegeAnAsync(_welt.P, "verborgen " + nummer),
            async nummer => await Datenbank.FuehreAusAsync(_welt.Verbindung, $"UPDATE dbo.Aufgabe SET Titel = N'umbenannt {nummer}' WHERE Id = '{bestand.ElementAt(nummer % bestand.Count)}';"),
            async nummer => await Datenbank.FuehreAusAsync(_welt.Verbindung, $"UPDATE dbo.Platz SET SpalteId = {Boards.Boardwelt.Spalte(_welt.E, nummer % 2 == 0 ? "In Arbeit" : "Zu erledigen").Id} WHERE AufgabeId = '{bestand.ElementAt(nummer % bestand.Count)}' AND BoardId = {_welt.E.Id};")
        };
        var geliefert = new List<Guid>();
        string? nach = null;
        var schritt = 0;
        do
        {
            var paare = nach is null ? new[] { ("limit", "4") } : [("limit", "4"), ("nach", nach)];
            var seite = await _welt.SeiteAsync(_welt.Ei, paare);
            geliefert.AddRange(seite.Aufgaben.Select(element => element.Karte.Aufgabe));
            nach = seite.Weiter?.AlsText();
            await staerungen[zufall.Next(staerungen.Length)](schritt++);
        }
        while (nach is not null);

        Assert.That(geliefert, Is.Unique, $"keine doppelte Aufgabe (Startwert {startwert})");
        Assert.That(bestand.Except(geliefert), Is.Empty, $"keine fehlt (Startwert {startwert})");
    }

    // B6: der Cursor schaltet nichts frei und hält nichts fest — mit dem Recht fällt auch die nächste Seite; ein neues Recht wirkt sofort.
    [Test]
    public async Task B6_Wenn_das_Recht_zwischen_den_Seiten_entzogen_wird_dann_ist_die_naechste_Seite_leer_und_ein_neues_Recht_wirkt_sofort()
    {
        var erste = await _welt.SeiteAsync(_welt.Ei, ("limit", "1"));
        await Datenbank.FuehreAusAsync(_welt.Verbindung, $"DELETE FROM dbo.BoardRecht WHERE BoardId = {_welt.E.Id} AND BenutzerId = {_welt.Ei.Id};");

        var zweite = await _welt.SeiteAsync(_welt.Ei, ("limit", "1"), ("nach", erste.Weiter!.AlsText()));
        await Datenbank.FuehreAusAsync(_welt.Verbindung, $"INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit) VALUES ({_welt.P.Id}, {_welt.Ei.Id}, 1, SYSDATETIMEOFFSET());");
        var neu = await _welt.AlleAsync(_welt.Ei, 50);

        Assert.That(erste.Aufgaben.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aEAR" }));
        Assert.That(zweite.Aufgaben, Is.Empty);
        Assert.That(zweite.Weiter, Is.Null);
        Assert.That(neu.Select(element => element.Karte.Titel), Is.EqualTo(new[] { "aEP", "aP" }), "Gegenprobe: das Recht auf Personal wirkt sofort, Entwicklung bleibt entzogen");
    }

    private async Task<Lesemass> MassAsync(AngemeldeterBenutzer benutzer, params (string Name, string Wert)[] paare)
    {
        var ergebnis = await _welt.LiesAsync(benutzer, paare);
        Assert.That(ergebnis, Is.TypeOf<Aufgabenseitenergebnis.Gelesen>());
        return ((Aufgabenseitenergebnis.Gelesen)ergebnis).Mass;
    }

    private async Task<string[]> Titel(AngemeldeterBenutzer benutzer) => (await _welt.AlleAsync(benutzer, 2)).Select(element => element.Karte.Titel).ToArray();

    private async Task<long> EingangAsync(Guid aufgabe) => (long)(await Datenbank.LiesWertAsync(_welt.Verbindung, $"SELECT Eingang FROM dbo.Aufgabe WHERE Id = '{aufgabe}';"))!;

    private Task SetzeLabelAsync(Guid aufgabe, string label, int position = 1) => Datenbank.FuehreAusAsync(_welt.Verbindung,
        $"INSERT INTO dbo.AufgabeLabel (AufgabeId, Position, Label, Faltschluessel) VALUES ('{aufgabe}', {position}, N'{label}', N'{label.ToUpperInvariant()}');");
}
