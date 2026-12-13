using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Archivierung;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Transkripterfassung;

namespace KanbanE.BL.IntegrationTests.Transkripterfassung;

// B1347–B1350 (R00135, Angriffsmatrix I0082 D1–D6, G1–G10, J1–J6): die Wahl und das Zurücksetzen gegen den SQL Server — Zeile, Ereignis, Weckruf, Sperre, Stand.
[TestFixture]
public sealed class BoardTranskriptSetzenTests
{
    private const int Laeufe = 50;

    [Test]
    public async Task Wenn_ein_Board_ohne_eigenen_Wert_auf_aus_gestellt_wird_dann_entsteht_die_Zeile_mit_Stand_aus_Board_Vorgabe_an_ein_Ereignis_vorgabe_nach_aus_und_ein_Weckruf_ohne_Inhalt()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();

        var ergebnis = await welt.WaehleAsync(false);

        Assert.That(ergebnis, Is.EqualTo(new Transkriptergebnis.Gesetzt(welt.Board.Id, new WirksamerTranskriptwert(false, Transkriptquelle.Board, true), "vorgabe", "aus")));
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
        Assert.That(await welt.VerlaufswerteAsync(), Is.EqualTo("\"vorgabe\">\"aus\""));
        Assert.That(welt.Verteiler.Meldungen.Select(meldung => (meldung.Ereignis.Art, meldung.WarSichtbar)), Is.EqualTo(new[] { ("board.transkripte-geaendert", true) }),
            "genau ein Weckruf, erst nach dem Commit sichtbar");
        Assert.That(await welt.GiltAsync(), Is.EqualTo(new WirksamerTranskriptwert(false, Transkriptquelle.Board, true)), "das Lesen zeigt dasselbe wie die Antwort");
    }

    [Test]
    public async Task Wenn_alle_vier_Uebergaenge_laufen_dann_stehen_Zeile_Ereignisse_und_Antworten_wie_erwartet()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();

        var aus = await welt.WaehleAsync(false);
        var an = await welt.WaehleAsync(true);
        var zurueck = await welt.SetzeZurueckAsync();
        var wiederAus = await welt.WaehleAsync(false);
        var wiederZurueck = await welt.SetzeZurueckAsync();

        Assert.That(new[] { aus, an, zurueck, wiederAus, wiederZurueck }.Select(Stand), Is.EqualTo(new[]
        {
            "aus/board/an", "an/board/an", "an/vorgabe/an", "aus/board/an", "an/vorgabe/an"
        }));
        Assert.That(await welt.VerlaufswerteAsync(), Is.EqualTo("\"vorgabe\">\"aus\";\"aus\">\"an\";\"an\">\"vorgabe\";\"vorgabe\">\"aus\";\"aus\">\"vorgabe\""));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(5), "je Wahl ein Weckruf");
        Assert.That(await welt.ZeilenAsync(), Is.Zero, "zurück heißt: die Zeile ist weg");
    }

    [Test]
    public async Task Wenn_dasselbe_noch_einmal_gewaehlt_wird_dann_aendert_sich_nichts_Zeile_Setzer_und_Zeit_bleiben_kein_Ereignis_kein_Weckruf()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();
        await welt.WaehleAsync(false);
        var zeile = await welt.ZeileAsync();
        welt.Verteiler.Meldungen.Clear();
        welt.Welt.Uhr.Jetzt = welt.Welt.Uhr.Jetzt.AddHours(3);

        var nochmal = await welt.WaehleAsync(false);

        Assert.That(nochmal, Is.TypeOf<Transkriptergebnis.Unveraendert>());
        Assert.That(Stand(nochmal), Is.EqualTo("aus/board/an"));
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(zeile), "Zeit und Setzer bleiben");
        Assert.That(await welt.VerlaufAsync(), Is.EqualTo(1));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_ohne_eigenen_Wert_zurueckgesetzt_wird_dann_ist_es_unveraendert_und_es_entsteht_keine_Zeile()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();

        var ergebnis = await welt.SetzeZurueckAsync();

        Assert.That(ergebnis, Is.EqualTo(new Transkriptergebnis.Unveraendert(welt.Board.Id, new WirksamerTranskriptwert(true, Transkriptquelle.Vorgabe, true))));
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
        Assert.That(await welt.VerlaufAsync(), Is.Zero);
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_der_Wert_der_Vorgabe_gleicht_aber_nicht_gesetzt_war_dann_ist_das_eine_wirksame_Wahl_und_Zuruecksetzen_eines_gleichen_Werts_loescht_die_Zeile()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();

        var gesetzt = await welt.WaehleAsync(true);

        Assert.That(Stand(gesetzt), Is.EqualTo("an/board/an"), "gesetzt auf den Wert der Vorgabe: Quelle ist das Board");
        Assert.That(gesetzt, Is.TypeOf<Transkriptergebnis.Gesetzt>());
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
        await welt.Vorgabe.SetzeAsync(welt.Welt.Superadmin, false, default);
        Assert.That(Stand(await welt.WaehleAsync(true)), Is.EqualTo("an/board/aus"), "der eigene Wert hält bei jedem Wechsel der Vorgabe");

        var zurueck = await welt.SetzeZurueckAsync();

        Assert.That(zurueck, Is.TypeOf<Transkriptergebnis.Gesetzt>());
        Assert.That(Stand(zurueck), Is.EqualTo("aus/vorgabe/aus"), "nach dem Zurücksetzen folgt das Board der Vorgabe");
        Assert.That(await welt.VerlaufswerteAsync(), Is.EqualTo("\"vorgabe\">\"an\";\"an\">\"vorgabe\""));
    }

    [Test]
    public async Task Wenn_die_Vorgabe_nach_dem_Zuruecksetzen_wechselt_dann_liest_das_Board_sie_ohne_Schreibvorgang_am_Board_und_ohne_Weckruf()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();
        await welt.WaehleAsync(false);
        await welt.SetzeZurueckAsync();
        var boardzeile = await welt.BoardzeilePruefsummeAsync();
        welt.Verteiler.Meldungen.Clear();
        var verlauf = await welt.VerlaufAsync();

        await welt.Vorgabe.SetzeAsync(welt.Welt.Superadmin, false, default);

        Assert.That(await welt.GiltAsync(), Is.EqualTo(new WirksamerTranskriptwert(false, Transkriptquelle.Vorgabe, false)));
        Assert.That(await welt.ZeilenAsync(), Is.Zero, "nichts am Board geschrieben");
        Assert.That(await welt.VerlaufAsync(), Is.EqualTo(verlauf));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty, "der Wechsel der Vorgabe weckt kein Board");
        Assert.That(await welt.BoardzeilePruefsummeAsync(), Is.EqualTo(boardzeile));
    }

    [Test]
    public async Task Wenn_die_Handlungen_laufen_dann_schreiben_sie_die_Boardzeile_nie()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();
        var vorher = await welt.BoardzeilePruefsummeAsync();

        await welt.WaehleAsync(false);
        await welt.WaehleAsync(true);
        await welt.SetzeZurueckAsync();

        Assert.That(await welt.BoardzeilePruefsummeAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_der_Superadmin_ohne_Boardrecht_wahlt_dann_gilt_es_mit_ihm_als_Setzer()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();

        var ergebnis = await welt.WaehleAsync(false, welt.Welt.Superadmin);

        Assert.That(ergebnis, Is.TypeOf<Transkriptergebnis.Gesetzt>());
        Assert.That(await welt.ZeileAsync(), Does.StartWith($"0|{welt.Welt.Superadmin.Id}|"));
    }

    [Test]
    public async Task Wenn_das_Board_unsichtbar_ist_oder_der_Aufrufer_nur_eingeladen_dann_weist_schon_der_Zugang_ab()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 1);

        Assert.That(await welt.Zugang.PruefeAsync(welt.Welt.Jb, welt.Board.Slug, default), Is.TypeOf<Einstellungszugriff.KeinRecht>(), "eingeladen darf lesen, nicht wählen");
        Assert.That(await welt.Zugang.PruefeAsync(welt.Mi, "gibt-es-nicht", default), Is.TypeOf<Einstellungszugriff.BoardUnbekannt>());
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
    }

    [Test]
    public async Task Wenn_das_Board_waehrend_der_Handlung_archiviert_oder_geloescht_wird_dann_ist_es_unter_der_Sperre_unbekannt_und_nichts_wird_geschrieben_oder_geloescht()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();
        await welt.WaehleAsync(false);
        var zeile = await welt.ZeileAsync();
        var erlaubt = await welt.ErlaubtAsync(welt.Mi);
        var archivierung = new Boardarchivierung(welt.Verbindung, welt.Welt.Uhr, welt.Verteiler);
        var setzenNachArchiv = new BoardTranskriptSetzen(welt.Verbindung, welt.Zugang, welt.Welt.Uhr, welt.Verteiler,
            _ => archivierung.ArchiviereAsync(welt.Mi, welt.Board.Slug, default), null);
        welt.Verteiler.Meldungen.Clear();

        var archiviert = await setzenNachArchiv.AusfuehrenAsync(welt.Mi, erlaubt, new Transkriptwahl.An(true), default);

        Assert.That(archiviert, Is.TypeOf<Transkriptergebnis.BoardUnbekannt>(), "Zustand unter der Sperre erneut gelesen");
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(zeile));
        Assert.That(welt.Verteiler.Meldungen.Select(meldung => meldung.Ereignis.Art), Is.EqualTo(new[] { "board.archiviert" }), "nur die Archivierung weckt");

        await archivierung.HoleZurueckAsync(welt.Mi, welt.Board.Slug, default);
        var loeschenVorZuruecksetzen = new BoardTranskriptZuruecksetzen(welt.Verbindung, welt.Zugang, welt.Welt.Uhr, welt.Verteiler, _ => welt.Welt.LoescheBoardAsync(welt.Board), null);

        var geloescht = await loeschenVorZuruecksetzen.AusfuehrenAsync(welt.Mi, erlaubt, default);

        Assert.That(geloescht, Is.TypeOf<Transkriptergebnis.BoardUnbekannt>());
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(zeile), "die Zeile des Boards bleibt, auch beim Zurücksetzen");
    }

    [Test]
    public async Task Wenn_das_Recht_zwischen_Vorpruefung_und_Sperre_wegfaellt_dann_ist_es_kein_Recht_und_nichts_wird_geaendert()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();
        await welt.WaehleAsync(false);
        var zeile = await welt.ZeileAsync();
        var erlaubt = await welt.ErlaubtAsync(welt.Mi);
        welt.Verteiler.Meldungen.Clear();
        var herabgestuft = new BoardTranskriptSetzen(welt.Verbindung, welt.Zugang, welt.Welt.Uhr, welt.Verteiler, async _ =>
        {
            await welt.Welt.EntziehAsync(welt.Board, welt.Mi);
            await welt.Welt.GewaehreAsync(welt.Board, welt.Mi, 1);
        }, null);

        var gewaehlt = await herabgestuft.AusfuehrenAsync(welt.Mi, erlaubt, new Transkriptwahl.An(true), default);

        Assert.That(gewaehlt, Is.EqualTo(new Transkriptergebnis.KeinRecht(welt.Board.Id)));
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(zeile));
        var zuruecksetzenOhneRecht = new BoardTranskriptZuruecksetzen(welt.Verbindung, welt.Zugang, welt.Welt.Uhr, welt.Verteiler, null, null);
        Assert.That(await zuruecksetzenOhneRecht.AusfuehrenAsync(welt.Mi, erlaubt, default), Is.EqualTo(new Transkriptergebnis.KeinRecht(welt.Board.Id)), "auch das Zurücksetzen prüft das Recht unter der Sperre");
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(zeile));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_ein_Key_oder_eine_Abweisung_die_Handlung_trifft_dann_schreibt_sie_nichts_und_weckt_niemanden()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();
        await welt.WaehleAsync(false);
        var zeile = await welt.ZeileAsync();
        var erlaubt = await welt.ErlaubtAsync(welt.Mi);
        welt.Verteiler.Meldungen.Clear();
        var key = welt.Mi with { Zugang = Zugangsart.Key };

        var gewaehlt = await welt.Setzen.AusfuehrenAsync(key, erlaubt, new Transkriptwahl.An(true), default);
        var zurueck = await welt.Zuruecksetzen.AusfuehrenAsync(key, erlaubt, default);

        Assert.That((gewaehlt, zurueck), Is.EqualTo(((Transkriptergebnis)new Transkriptergebnis.SitzungErforderlich(), new Transkriptergebnis.SitzungErforderlich())));
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(zeile));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_zwei_Handlungen_an_und_aus_auf_einem_Board_ohne_Zeile_waehlen_dann_gilt_die_spaeter_bestaetigte_mit_lueckenloser_Kette_in_beiden_Reihenfolgen_je_50_Laeufe()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();
        for (var lauf = 0; lauf < Laeufe; lauf++)
        {
            await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.BoardTranskriptwert WHERE BoardId = {welt.Board.Id};");
            var ab = await welt.LetzteNummerAsync();
            var (haltend, amHaken, frei) = Haltend(welt);
            var ersteWahl = lauf % 2 == 0;
            var erster = Task.Run(() => welt.WaehleAsync(ersteWahl, null, haltend));
            await amHaken.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var zweiter = Task.Run(() => welt.WaehleAsync(!ersteWahl));
            Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweiter), Is.True, $"Lauf {lauf}: der zweite wartet auf die Boardsperre");
            frei.SetResult();

            var ersteAntwort = await erster.WaitAsync(TimeSpan.FromSeconds(10));
            var zweiteAntwort = await zweiter.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1), $"Lauf {lauf}: eine Zeile, kein 2627");
            Assert.That(Stand(zweiteAntwort), Does.StartWith(ersteWahl ? "aus/board" : "an/board"), $"Lauf {lauf}: die später bestätigte Wahl gilt, die Antwort zeigt genau diesen Stand");
            Assert.That(await welt.GiltAsync(), Is.EqualTo(((Transkriptergebnis.Gesetzt)zweiteAntwort).Stand), $"Lauf {lauf}");
            Assert.That(await welt.VerlaufswerteAsync(ab), Is.EqualTo(ersteWahl ? "\"vorgabe\">\"an\";\"an\">\"aus\"" : "\"vorgabe\">\"aus\";\"aus\">\"an\""), $"Lauf {lauf}: Alt der zweiten ist Neu der ersten");
            Assert.That(ersteAntwort, Is.TypeOf<Transkriptergebnis.Gesetzt>());
        }
    }

    [Test]
    public async Task Wenn_Waehlen_und_Zuruecksetzen_gleichzeitig_laufen_dann_gilt_die_spaeter_bestaetigte_und_je_Handlung_steht_ein_Ereignis_mit_Alt_und_Neu_dieser_Handlung()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();
        for (var lauf = 0; lauf < Laeufe; lauf++)
        {
            await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.BoardTranskriptwert WHERE BoardId = {welt.Board.Id};");
            await welt.WaehleAsync(true);
            var ab = await welt.LetzteNummerAsync();
            var waehleZuerst = lauf % 2 == 0;
            var (haltendSetzen, amHakenSetzen, freiSetzen) = Haltend(welt);
            var (haltendZurueck, amHakenZurueck, freiZurueck) = HaltendZurueck(welt);
            Task<Transkriptergebnis> erster;
            Task<Transkriptergebnis> zweiter;
            TaskCompletionSource amHaken;
            TaskCompletionSource frei;
            if (waehleZuerst)
            {
                erster = Task.Run(() => welt.WaehleAsync(false, null, haltendSetzen));
                amHaken = amHakenSetzen;
                frei = freiSetzen;
                await amHaken.Task.WaitAsync(TimeSpan.FromSeconds(10));
                zweiter = Task.Run(() => welt.SetzeZurueckAsync());
            }
            else
            {
                erster = Task.Run(() => welt.SetzeZurueckAsync(null, haltendZurueck));
                amHaken = amHakenZurueck;
                frei = freiZurueck;
                await amHaken.Task.WaitAsync(TimeSpan.FromSeconds(10));
                zweiter = Task.Run(() => welt.WaehleAsync(false));
            }

            Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweiter), Is.True, $"Lauf {lauf}");
            frei.SetResult();
            await erster.WaitAsync(TimeSpan.FromSeconds(10));
            var zweiteAntwort = await zweiter.WaitAsync(TimeSpan.FromSeconds(10));

            Assert.That(Stand(zweiteAntwort), Is.EqualTo(waehleZuerst ? "an/vorgabe/an" : "aus/board/an"), $"Lauf {lauf}: der Stand der später bestätigten Handlung");
            Assert.That(await welt.ZeilenAsync(), Is.EqualTo(waehleZuerst ? 0 : 1), $"Lauf {lauf}");
            Assert.That(await welt.VerlaufswerteAsync(ab), Is.EqualTo(waehleZuerst ? "\"an\">\"aus\";\"aus\">\"vorgabe\"" : "\"an\">\"vorgabe\";\"vorgabe\">\"aus\""), $"Lauf {lauf}: Alt und Neu je Handlung, lückenlos");
        }
    }

    [Test]
    public async Task Wenn_zwei_Handlungen_gleichzeitig_zuruecksetzen_oder_dasselbe_waehlen_dann_ist_nur_die_erste_wirksam_ein_Ereignis_ein_Weckruf()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();
        await welt.WaehleAsync(false);
        welt.Verteiler.Meldungen.Clear();
        var (haltendZurueck, amHakenZurueck, freiZurueck) = HaltendZurueck(welt);
        var erster = Task.Run(() => welt.SetzeZurueckAsync(null, haltendZurueck));
        await amHakenZurueck.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var zweiter = Task.Run(() => welt.SetzeZurueckAsync());
        Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweiter), Is.True);
        freiZurueck.SetResult();

        Assert.That(await erster.WaitAsync(TimeSpan.FromSeconds(10)), Is.TypeOf<Transkriptergebnis.Gesetzt>());
        Assert.That(await zweiter.WaitAsync(TimeSpan.FromSeconds(10)), Is.TypeOf<Transkriptergebnis.Unveraendert>(), "der zweite sieht keine Zeile mehr");
        Assert.That(await welt.VerlaufAsync(), Is.EqualTo(2));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1));

        welt.Verteiler.Meldungen.Clear();
        var (haltend, amHaken, frei) = Haltend(welt);
        var ersteWahl = Task.Run(() => welt.WaehleAsync(false, null, haltend));
        await amHaken.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var zweiteWahl = Task.Run(() => welt.WaehleAsync(false));
        Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweiteWahl), Is.True);
        frei.SetResult();
        Assert.That(await ersteWahl.WaitAsync(TimeSpan.FromSeconds(10)), Is.TypeOf<Transkriptergebnis.Gesetzt>());
        Assert.That(await zweiteWahl.WaitAsync(TimeSpan.FromSeconds(10)), Is.TypeOf<Transkriptergebnis.Unveraendert>());
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1));
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Vorgabe_waehrend_der_Handlung_wechselt_dann_wartet_keine_Seite_auf_die_andere_und_der_Stand_nennt_eine_Vorgabe()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();
        var (haltend, amHaken, frei) = Haltend(welt);
        var waehlen = Task.Run(() => welt.WaehleAsync(false, null, haltend));
        await amHaken.Task.WaitAsync(TimeSpan.FromSeconds(10));

        var vorgabe = await welt.Vorgabe.SetzeAsync(welt.Welt.Superadmin, false, default).WaitAsync(TimeSpan.FromSeconds(10));
        frei.SetResult();
        var ergebnis = await waehlen.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.That(vorgabe, Is.EqualTo(Transkriptvorgabeausgang.Gesetzt), "die Vorgabezeile liegt nicht unter der Sperre der Boardzeile");
        Assert.That(ergebnis, Is.TypeOf<Transkriptergebnis.Gesetzt>());
        Assert.That(await welt.VerlaufswerteAsync(), Is.EqualTo("\"vorgabe\">\"aus\""), "Alt und Neu hängen nicht vom Wert der Vorgabe ab");
        Assert.That(welt.Verteiler.Meldungen.Select(meldung => meldung.Ereignis.Art), Is.EqualTo(new[] { "board.transkripte-geaendert" }), "der Wechsel der Vorgabe weckt nichts");
    }

    [Test]
    public async Task Wenn_die_Handlung_den_Wert_schreibt_und_ein_Ereignis_fehlschluege_dann_waere_alles_zurueckgerollt_ohne_Weckruf()
    {
        await using var welt = await Transkriptwelt.MitBoardAsync();
        var scheiternd = new BoardTranskriptSetzen(welt.Verbindung, welt.Zugang, welt.Welt.Uhr, welt.Verteiler, null, (schritt, _) => throw new InvalidOperationException("Fehlerprobe"));

        Assert.ThrowsAsync<InvalidOperationException>(async () => await welt.WaehleAsync(false, null, scheiternd));

        Assert.That(await welt.ZeilenAsync(), Is.Zero);
        Assert.That(await welt.VerlaufAsync(), Is.Zero);
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    private static (BoardTranskriptSetzen Handlung, TaskCompletionSource AmHaken, TaskCompletionSource Frei) Haltend(Transkriptwelt welt)
    {
        var amHaken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handlung = new BoardTranskriptSetzen(welt.Verbindung, welt.Zugang, welt.Welt.Uhr, welt.Verteiler, null, async (schritt, ct) =>
        {
            amHaken.TrySetResult();
            await frei.Task.WaitAsync(ct);
        });
        return (handlung, amHaken, frei);
    }

    private static (BoardTranskriptZuruecksetzen Handlung, TaskCompletionSource AmHaken, TaskCompletionSource Frei) HaltendZurueck(Transkriptwelt welt)
    {
        var amHaken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handlung = new BoardTranskriptZuruecksetzen(welt.Verbindung, welt.Zugang, welt.Welt.Uhr, welt.Verteiler, null, async (schritt, ct) =>
        {
            amHaken.TrySetResult();
            await frei.Task.WaitAsync(ct);
        });
        return (handlung, amHaken, frei);
    }

    // Der Stand der Antwort als „erfassen/quelle/vorgabe“ mit den Wörtern an und aus.
    private static string Stand(Transkriptergebnis ergebnis)
    {
        var stand = ergebnis switch
        {
            Transkriptergebnis.Gesetzt gesetzt => gesetzt.Stand,
            Transkriptergebnis.Unveraendert unveraendert => unveraendert.Stand,
            _ => throw new InvalidOperationException($"kein Stand: {ergebnis}")
        };
        return $"{Wort(stand.Erfasst)}/{(stand.Quelle == Transkriptquelle.Board ? "board" : "vorgabe")}/{Wort(stand.Vorgabe)}";
    }

    private static string Wort(bool erfassen) => erfassen ? "an" : "aus";
}
