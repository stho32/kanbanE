using KanbanE.BL.Aufgaben.Fortschritt;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Liste;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Liste;

// B1848, B1851 (Angriffsmatrix I0128 D1, E3, M5, M6, G5): die zwei Zweige der Seitenabfrage mischen nach Anlage, jeder Filter der Positivliste wirkt an beiden, und eine fremde Aufgabe ohne
// Board ändert für niemanden eine Seite, ein `weiter` oder die Zahl. Je Test eine eigene kleine Welt.
[TestFixture]
public sealed class AufgabeOhneBoardZweigeTests
{
    private Ohneboardwelt _welt = null!;

    [SetUp]
    public async Task Gegeben_die_Welt() => _welt = await Ohneboardwelt.AnlegenAsync();

    [TearDown]
    public async Task Welt_wieder_abbauen() => await _welt.DisposeAsync();

    // E3: die Zweige mischen nach Anlage (nicht „erst Zweig 1, dann Zweig 2“); jede Seitengröße liefert jede Aufgabe einmal in dieser Folge.
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    [TestCase(6)]
    public async Task E3_Wenn_Aufgaben_auf_Boards_und_ohne_Board_abwechseln_dann_kommt_die_Anlagefolge_bei_jedem_limit(int limit)
    {
        var anlage = new List<Guid>();
        anlage.Add(await _welt.LegeAufgabeAnAsync(_welt.Mi, _welt.E, "B1"));
        anlage.Add(await _welt.LegeAufgabeOhneBoardAnAsync(_welt.Mi, "O1"));
        anlage.Add(await _welt.LegeAufgabeAnAsync(_welt.Mi, _welt.E, "B2"));
        anlage.Add(await _welt.LegeAufgabeOhneBoardAnAsync(_welt.Mi, "O2"));
        anlage.Add(await _welt.LegeAufgabeOhneBoardAnAsync(_welt.Mi, "O3"));
        anlage.Add(await _welt.LegeAufgabeAnAsync(_welt.Mi, _welt.E, "B3"));
        anlage.Reverse();

        var alle = await _welt.AlleAsync(_welt.Mi, limit);

        Assert.That(alle.Select(element => element.Karte.Aufgabe), Is.EqualTo(anlage));
        Assert.That(await _welt.GesamtAsync(_welt.Mi), Is.EqualTo(6));
    }

    // E3: die Seite endet genau auf der letzten Zeile — weiter ist dann leer, auch wenn nur noch Aufgaben anderer folgen.
    [Test]
    public async Task E3_Wenn_nach_der_letzten_Zeile_nur_Fremdes_folgt_dann_ist_weiter_leer()
    {
        await _welt.LegeAufgabeAnAsync(_welt.Mi, _welt.E, "B1");
        await _welt.LegeAufgabeOhneBoardAnAsync(_welt.Mi, "O1");
        await _welt.LegeAufgabeOhneBoardAnAsync(_welt.Jb, "fremd");

        var seite = await _welt.SeiteAsync(_welt.Mi, ("limit", "2"));

        Assert.That(seite.Aufgaben, Has.Count.EqualTo(2));
        Assert.That(seite.Weiter, Is.Null, "darunter liegt nur noch Fremdes: es gibt keine nächste sichtbare Zeile");
    }

    // M6: jeder Filter der Positivliste wirkt an beiden Zweigen. Je Filter eine Aufgabe auf einem Board und eine ohne Board mit dem Wert und je eine ohne.
    [TestCase("klasse", "bug")]
    [TestCase("signal", "sigp")]
    [TestCase("signal", "any")]
    [TestCase("zustaendige", "jb")]
    [TestCase("label", "ui")]
    [TestCase("label", "UI")]
    public async Task M6_Jeder_Filter_wirkt_an_beiden_Zweigen(string filter, string wert)
    {
        await Datenbank.FuehreAusAsync(_welt.Verbindung, $"""
            INSERT INTO dbo.Klasse (Schluessel) VALUES ('bug');
            INSERT INTO dbo.Klassenvorgabe (KlasseId, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT Id, N'Fehler', 'rot', SYSDATETIMEOFFSET(), {_welt.Sa.Id} FROM dbo.Klasse WHERE Schluessel = 'bug';
            INSERT INTO dbo.Signal (Schluessel) VALUES ('sigp');
            """);
        var mitWert = new[]
        {
            await _welt.LegeAufgabeAnAsync(_welt.Mi, _welt.E, "Bf", "jb"),
            await _welt.LegeAufgabeOhneBoardAnAsync(_welt.Mi, "Of", "jb")
        };
        var ohneWert = new[]
        {
            await _welt.LegeAufgabeAnAsync(_welt.Mi, _welt.E, "Bn"),
            await _welt.LegeAufgabeOhneBoardAnAsync(_welt.Mi, "On")
        };
        foreach (var aufgabe in mitWert)
        {
            await Datenbank.FuehreAusAsync(_welt.Verbindung, $"""
                UPDATE dbo.Aufgabe SET KlasseId = (SELECT Id FROM dbo.Klasse WHERE Schluessel = 'bug') WHERE Id = '{aufgabe}';
                INSERT INTO dbo.AufgabeSignal (AufgabeId, SignalId) SELECT '{aufgabe}', Id FROM dbo.Signal WHERE Schluessel = 'sigp';
                INSERT INTO dbo.AufgabeLabel (AufgabeId, Position, Label, Faltschluessel) VALUES ('{aufgabe}', 1, N'ui', N'UI');
                """);
        }

        var seiten = await _welt.AlleAsync(_welt.Mi, 2, (filter, wert));

        Assert.That(seiten.Select(element => element.Karte.Aufgabe), Is.EquivalentTo(mitWert), $"{filter}={wert} trifft beide Zweige");
        Assert.That(await _welt.GesamtAsync(_welt.Mi, (filter, wert)), Is.EqualTo(2), "die Zahl trägt denselben Filter");
        var nurOhneBoard = await _welt.AlleAsync(_welt.Mi, 2, (filter, wert), ("ohneboard", "ja"));
        Assert.That(nurOhneBoard.Select(element => element.Karte.Aufgabe), Is.EqualTo(new[] { mitWert[1] }), "mit ohneboard nur Zweig 2");
        Assert.That(await _welt.GesamtAsync(_welt.Mi, (filter, wert), ("ohneboard", "ja")), Is.EqualTo(1));
        Assert.That(ohneWert, Is.Not.Empty, "die Kontrollaufgaben tragen den Wert nicht");
    }

    // D4: mit `board` oder `spalte` kommt nie Zweig 2; mit `zustaendige=jb` findet der Anleger seine Aufgabe, die Zuständige ohne Sicht nicht (H2).
    [Test]
    public async Task H2_Der_Zustaendigen_Filter_trifft_die_Aufgabe_ohne_Board_nur_beim_Anleger()
    {
        var o1 = await _welt.LegeAufgabeOhneBoardAnAsync(_welt.Mi, "O1", "jb");

        var mi = await _welt.AlleAsync(_welt.Mi, 50, ("zustaendige", "jb"));
        var jb = await _welt.AlleAsync(_welt.Jb, 50, ("zustaendige", "jb"));
        var jbMitOhneBoard = await _welt.AlleAsync(_welt.Jb, 50, ("zustaendige", "jb"), ("ohneboard", "ja"));

        Assert.That(mi.Select(element => element.Karte.Aufgabe), Is.EqualTo(new[] { o1 }));
        Assert.That(jb, Is.Empty);
        Assert.That(jbMitOhneBoard, Is.Empty, "gleich einer Welt ohne O1");
    }

    // D1/G5: der Differenztest — die fremde Aufgabe ohne Board (zuletzt angelegt, W2) ändert Seite, weiter und Zahl für keinen anderen; der Superadmin zählt sie, einmal.
    [Test]
    public async Task D1_Eine_fremde_Aufgabe_ohne_Board_aendert_fuer_Dritte_nichts()
    {
        await _welt.LegeAufgabeAnAsync(_welt.Mi, _welt.E, "B1");
        await _welt.LegeAufgabeOhneBoardAnAsync(_welt.Mi, "O1");
        await _welt.LegeAufgabeAnAsync(_welt.Mi, _welt.E, "B2");
        var dritte = new[] { ("mi", _welt.Mi), ("ke", _welt.Ke), ("dr", _welt.Dr), ("mq", _welt.Mq) };
        var vorher = await SignaturenAsync(dritte);
        var saVorher = await _welt.GesamtAsync(_welt.Sa);

        await _welt.LegeAufgabeOhneBoardAnAsync(_welt.Jb, "fremd");
        var nachher = await SignaturenAsync(dritte);

        Assert.That(nachher, Is.EqualTo(vorher), "Seiten, weiter und Zahl byte-gleich für mi, ke und dr");
        Assert.That(await _welt.GesamtAsync(_welt.Sa), Is.EqualTo(saVorher + 1), "der Superadmin zählt die Aufgabe einmal");
        var sa = await _welt.AlleAsync(_welt.Sa, 50);
        Assert.That(sa, Has.Count.EqualTo(saVorher + 1));
    }

    // B1845, K2, C1 (Muss): der Anleger ändert die eigene Aufgabe ohne Board — auch die, die nur noch auf einem gelöschten Board liegt, solange sein Recht dort bleibt; wer sie nicht sieht,
    // bekommt 404 (nicht 403) und ändert nichts; der Superadmin ändert sie.
    [Test]
    public async Task K2_Der_Anleger_aendert_den_Fortschritt_der_Aufgabe_ohne_Board_und_ein_Dritter_bekommt_NichtGefunden()
    {
        var eigene = await _welt.LegeAufgabeOhneBoardAnAsync(_welt.Mi, "O1", "jb");
        var altakte = await _welt.LegeBoardAnAsync("Altakte");
        await _welt.GewaehreAsync(altakte, _welt.Mi, Boardstufe.Bearbeiten);
        var geloeschte = await _welt.LegeAufgabeAnAsync(_welt.Mi, altakte, "G1");
        await _welt.LoescheBoardAsync(altakte);
        var verteiler = new Zaehlverteiler();
        var fortschritt = new AufgabeFortschrittAendern(_welt.Verbindung, _welt.Welt.Uhr, verteiler);

        foreach (var aufgabe in new[] { eigene, geloeschte })
        {
            var kennung = new Aufgabenkennung(aufgabe);
            Assert.That(await fortschritt.SetzeAsync(_welt.Jb, kennung, new Fortschrittsanfrage(10, null), default), Is.TypeOf<Fortschrittsergebnis.NichtGefunden>(), "jb (Zuständige oder Mitglied)");
            Assert.That(await fortschritt.SetzeAsync(_welt.Ke, kennung, new Fortschrittsanfrage(10, null), default), Is.TypeOf<Fortschrittsergebnis.NichtGefunden>(), "ke");
            Assert.That(await Datenbank.ZaehleAsync(_welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeFortschritt WHERE AufgabeId = '{aufgabe}';"), Is.Zero, "nichts geschrieben");

            var alsMi = await fortschritt.SetzeAsync(_welt.Mi, kennung, new Fortschrittsanfrage(40, null), default);
            var alsSa = await fortschritt.SetzeAsync(_welt.Sa, kennung, new Fortschrittsanfrage(50, null), default);

            Assert.That(alsMi, Is.TypeOf<Fortschrittsergebnis.Gesetzt>(), "der Anleger");
            Assert.That(alsSa, Is.TypeOf<Fortschrittsergebnis.Gesetzt>(), "der Superadmin");
            Assert.That(await Datenbank.LiesWertAsync(_welt.Verbindung, $"SELECT Prozent FROM dbo.AufgabeFortschritt WHERE AufgabeId = '{aufgabe}';"), Is.EqualTo(50));
        }

        Assert.That(verteiler.Anzahl, Is.Zero, "eine Aufgabe ohne Board hat keinen Strom: keine Meldung");
    }

    private async Task<List<string>> SignaturenAsync(IEnumerable<(string Name, KanbanE.BL.Benutzer.AngemeldeterBenutzer Benutzer)> benutzer)
    {
        var signaturen = new List<string>();
        foreach (var (name, user) in benutzer)
        {
            foreach (var limit in new[] { 1, 2, 3, 50, 200 })
            {
                string? nach = null;
                do
                {
                    List<(string, string)> paare = [("limit", limit.ToString()), ("gesamt", nach is null ? "ja" : "")];
                    paare.RemoveAll(paar => paar.Item2 == "");
                    if (nach is not null)
                    {
                        paare.Add(("nach", nach));
                    }

                    var seite = await _welt.SeiteAsync(user, [.. paare]);
                    signaturen.Add($"{name}/{limit}: {Aufgabenlistenwelt.Signatur(seite)}#{seite.Gesamt}");
                    nach = seite.Weiter?.AlsText();
                }
                while (nach is not null);
            }
        }

        return signaturen;
    }

    private sealed class Zaehlverteiler : IEreignisverteiler
    {
        public int Anzahl { get; private set; }

        public Task MeldenAsync(GeschriebenesEreignis ereignis)
        {
            Anzahl++;
            return Task.CompletedTask;
        }
    }
}
