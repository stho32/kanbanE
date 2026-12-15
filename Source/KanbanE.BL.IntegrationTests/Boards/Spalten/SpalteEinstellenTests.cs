using System.Text.Json;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.Boards.Spalteneinstellungen;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Boards.Spalten;

// R00149 F0120 B1528/B1529 (ADR-0103, A00158): die fünf Einstellungen einer Spalte setzen, gegen SQL Server, mit gestellter Uhr und aufzeichnendem Verteiler.
[TestFixture]
public sealed class SpalteEinstellenTests
{
    private const string FuenfWerte = """{"wipGrenze":3,"notiz":"nur Fertiges","farbe":"green","eigentuemer":"human","datumstrenner":true}""";

    // Erster Test aus A00158: „In Arbeit“ mit 3 Karten, die fünf Werte gesetzt.
    [Test]
    public async Task Wenn_Mi_die_fuenf_Werte_setzt_dann_nennt_die_Antwort_genau_sie_und_es_gibt_ein_Ereignis_ohne_Notiztext_und_einen_Weckruf()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var inArbeit = await welt.IdAsync("In Arbeit");
        await DreiKartenAsync(welt, inArbeit);
        welt.Verteiler.Meldungen.Clear();
        var ereignisseVorher = await welt.ZeilenAsync("dbo.BoardEreignis");

        var ergebnis = await welt.StelleEinAsync(inArbeit, FuenfWerte);

        var erwartet = new Spalteneinstellung(3, "nur Fertiges", "green", "human", true);
        var eingestellt = (Spaltenergebnis.Eingestellt)ergebnis;
        Assert.That((eingestellt.BoardId, eingestellt.SpalteId, eingestellt.Stand), Is.EqualTo((welt.Board.Id, inArbeit, erwartet)));
        Assert.That(eingestellt.Felder, Is.EqualTo(new[] { "wipGrenze", "notiz", "farbe", "eigentuemer", "datumstrenner" }));
        Assert.That(await welt.EinstellungAsync(inArbeit), Is.EqualTo("3|nur Fertiges|green|human|1"));
        foreach (var andere in new[] { "Zu erledigen", "Erledigt" })
        {
            Assert.That(await welt.EinstellungAsync(await welt.IdAsync(andere)), Is.EqualTo("-|-|-|-|0"), $"{andere}: die Vorgabe");
        }

        Assert.That(await welt.ZeilenAsync("dbo.BoardEreignis"), Is.EqualTo(ereignisseVorher + 1), "genau ein Ereignis");
        var wert = (string)(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT NeuerWert FROM dbo.BoardEreignis WHERE Art = 'spalte.eingestellt';"))!;
        Assert.That(wert, Does.Not.Contain("nur Fertiges"), "die Notiz steht nie im Wortlaut in der Historie");
        using var neu = JsonDocument.Parse(wert);
        var geaendert = neu.RootElement.GetProperty("geaendert");
        Assert.That(neu.RootElement.GetProperty("spalteId").GetInt32(), Is.EqualTo(inArbeit));
        Assert.That(geaendert.GetProperty("wipGrenze").GetRawText(), Is.EqualTo("[null,3]"));
        Assert.That(geaendert.GetProperty("farbe").GetRawText(), Is.EqualTo("""[null,"green"]"""));
        Assert.That(geaendert.GetProperty("eigentuemer").GetRawText(), Is.EqualTo("""[null,"human"]"""));
        Assert.That(geaendert.GetProperty("datumstrenner").GetRawText(), Is.EqualTo("[false,true]"));
        Assert.That(geaendert.GetProperty("notiz").GetRawText(), Is.EqualTo("true"), "die Notiz nur als Marke");
        var weckruf = welt.Verteiler.Meldungen.Single();
        Assert.That(weckruf.WarSichtbar, Is.True, "der Weckruf kommt erst nach dem Commit");
        Assert.That(weckruf.Ereignis.Art, Is.EqualTo("spalte.eingestellt"));
        var rahmen = Strommeldung.Bilde(weckruf.Ereignis, "entwicklung")!;
        Assert.That(rahmen, Does.Contain($"\"spalte\":{inArbeit}").And.Not.Contain("nur Fertiges").And.Not.Contain("green").And.Not.Contain("human"));
    }

    [Test]
    public async Task Wenn_die_Notiz_auf_null_gesetzt_wird_dann_bleiben_die_vier_anderen_Werte_und_wenn_nur_die_Farbe_kommt_bleibt_die_Notiz()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var inArbeit = await welt.IdAsync("In Arbeit");
        await welt.StelleEinAsync(inArbeit, FuenfWerte);

        var ohneNotiz = await welt.StelleEinAsync(inArbeit, """{"notiz":null}""");

        var gesetzt = (Spaltenergebnis.Eingestellt)ohneNotiz;
        Assert.That(gesetzt.Stand, Is.EqualTo(new Spalteneinstellung(3, null, "green", "human", true)));
        Assert.That(gesetzt.Felder, Is.EqualTo(new[] { "notiz" }));
        Assert.That(await welt.EinstellungAsync(inArbeit), Is.EqualTo("3|-|green|human|1"));

        await welt.StelleEinAsync(inArbeit, """{"notiz":"zurück"}""");
        await welt.StelleEinAsync(inArbeit, """{"farbe":"teal"}""");

        Assert.That(await welt.EinstellungAsync(inArbeit), Is.EqualTo("3|zurück|teal|human|1"), "ein fehlendes Feld bleibt");
    }

    [Test]
    public async Task Wenn_jedes_der_vier_nullbaren_Felder_auf_null_gesetzt_wird_dann_kehrt_es_zur_Vorgabe_zurueck_und_der_Trenner_bleibt()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var inArbeit = await welt.IdAsync("In Arbeit");
        await welt.StelleEinAsync(inArbeit, FuenfWerte);

        await welt.StelleEinAsync(inArbeit, """{"wipGrenze":null,"notiz":null,"farbe":null,"eigentuemer":null}""");

        Assert.That(await welt.EinstellungAsync(inArbeit), Is.EqualTo("-|-|-|-|1"));
        await welt.StelleEinAsync(inArbeit, """{"datumstrenner":false}""");
        Assert.That(await welt.EinstellungAsync(inArbeit), Is.EqualTo("-|-|-|-|0"));
    }

    [Test]
    public async Task Wenn_dieselbe_Handlung_noch_einmal_kommt_dann_ist_sie_unveraendert_ohne_Ereignis_ohne_Weckruf_und_mit_gleicher_Aenderungszeit()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var inArbeit = await welt.IdAsync("In Arbeit");
        await welt.StelleEinAsync(inArbeit, """{"wipGrenze":3}""");
        welt.Welt.Uhr.Jetzt = welt.Welt.Uhr.Jetzt.AddMinutes(5);
        welt.Verteiler.Meldungen.Clear();
        var tabellen = await welt.ZeilenallerTabellenAsync();
        var spalten = await welt.SpaltenzeilenAsync();

        var ergebnis = await welt.StelleEinAsync(inArbeit, """{"wipGrenze":3}""");
        var nullAufNull = await welt.StelleEinAsync(inArbeit, """{"notiz":null,"farbe":null}""");

        Assert.That(ergebnis, Is.EqualTo(new Spaltenergebnis.EinstellungUnveraendert(inArbeit, new Spalteneinstellung(3, null, null, null, false))));
        Assert.That(nullAufNull, Is.TypeOf<Spaltenergebnis.EinstellungUnveraendert>(), "null auf ein Feld ohne Wert ändert nichts");
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(tabellen), "kein Ereignis, keine Zeile");
        Assert.That(await welt.SpaltenzeilenAsync(), Is.EqualTo(spalten), "GeaendertAm und GeaendertVonBenutzerId bleiben");
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    // Code-Review S1: der Datums-Trenner hat nie null, aber „auf den heutigen Wert setzen“ ist ebenso unverändert (Vorgabe aus, gesetzt an): kein Ereignis, kein Weckruf, gleiche Zeile.
    [Test]
    public async Task Wenn_der_Datumstrenner_auf_seinen_heutigen_Wert_gesetzt_wird_dann_ist_es_unveraendert_ohne_Ereignis_ohne_Weckruf_und_mit_gleicher_Aenderungszeit()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var inArbeit = await welt.IdAsync("In Arbeit");
        welt.Welt.Uhr.Jetzt = welt.Welt.Uhr.Jetzt.AddMinutes(5);
        welt.Verteiler.Meldungen.Clear();
        var tabellen = await welt.ZeilenallerTabellenAsync();
        var spalten = await welt.SpaltenzeilenAsync();

        var ausAufAus = await welt.StelleEinAsync(inArbeit, """{"datumstrenner":false}""");

        Assert.That(ausAufAus, Is.EqualTo(new Spaltenergebnis.EinstellungUnveraendert(inArbeit, new Spalteneinstellung(null, null, null, null, false))));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(tabellen), "kein Ereignis, keine Zeile");
        Assert.That(await welt.SpaltenzeilenAsync(), Is.EqualTo(spalten), "GeaendertAm und GeaendertVonBenutzerId bleiben");
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);

        await welt.StelleEinAsync(inArbeit, """{"datumstrenner":true}""");
        welt.Welt.Uhr.Jetzt = welt.Welt.Uhr.Jetzt.AddMinutes(5);
        welt.Verteiler.Meldungen.Clear();
        tabellen = await welt.ZeilenallerTabellenAsync();
        spalten = await welt.SpaltenzeilenAsync();

        var anAufAn = await welt.StelleEinAsync(inArbeit, """{"datumstrenner":true}""");

        Assert.That(anAufAn, Is.EqualTo(new Spaltenergebnis.EinstellungUnveraendert(inArbeit, new Spalteneinstellung(null, null, null, null, true))));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(tabellen), "kein Ereignis, keine Zeile");
        Assert.That(await welt.SpaltenzeilenAsync(), Is.EqualTo(spalten), "GeaendertAm und GeaendertVonBenutzerId bleiben");
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_die_Grenze_unter_der_Kartenzahl_liegt_dann_ist_sie_erlaubt_und_kein_409()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var inArbeit = await welt.IdAsync("In Arbeit");
        await DreiKartenAsync(welt, inArbeit);

        var ergebnis = await welt.StelleEinAsync(inArbeit, """{"wipGrenze":2}""");

        Assert.That(ergebnis, Is.TypeOf<Spaltenergebnis.Eingestellt>());
        Assert.That(await welt.EinstellungAsync(inArbeit), Is.EqualTo("2|-|-|-|0"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Platz WHERE SpalteId = {inArbeit};"), Is.EqualTo(3), "die Karten bleiben");
    }

    [Test]
    public async Task Wenn_nur_die_Farbe_gesendet_wird_dann_lassen_Notiz_Grenze_Eigentuemer_und_Trenner_die_Zeile_gleich_und_Plaetze_und_Wechsel_bleiben()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var inArbeit = await welt.IdAsync("In Arbeit");
        await DreiKartenAsync(welt, inArbeit);
        await welt.StelleEinAsync(inArbeit, FuenfWerte);
        var plaetze = await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT STRING_AGG(CONCAT(AufgabeId, ',', Position), ';') WITHIN GROUP (ORDER BY AufgabeId) FROM dbo.Platz;");
        var wechsel = await welt.ZeilenAsync("dbo.Spaltenwechsel");
        var andereSpalten = await AndereSpaltenAsync(welt, inArbeit);
        welt.Welt.Uhr.Jetzt = welt.Welt.Uhr.Jetzt.AddMinutes(1);

        await welt.StelleEinAsync(inArbeit, """{"farbe":"red"}""");

        Assert.That(await welt.EinstellungAsync(inArbeit), Is.EqualTo("3|nur Fertiges|red|human|1"));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT STRING_AGG(CONCAT(AufgabeId, ',', Position), ';') WITHIN GROUP (ORDER BY AufgabeId) FROM dbo.Platz;"), Is.EqualTo(plaetze));
        Assert.That(await welt.ZeilenAsync("dbo.Spaltenwechsel"), Is.EqualTo(wechsel));
        Assert.That(await AndereSpaltenAsync(welt, inArbeit), Is.EqualTo(andereSpalten), "keine andere Spalte des Boards wird berührt");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT GeaendertAm FROM dbo.Spalte WHERE Id = {inArbeit};"), Is.EqualTo(welt.Welt.Uhr.Jetzt));
    }

    [Test]
    public async Task Wenn_zwei_Setzungen_desselben_Felds_zusammentreffen_dann_nennen_die_Ereignisse_die_Kette_null_3_und_3_5_nie_zweimal_null_als_alt()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var inArbeit = await welt.IdAsync("In Arbeit");

        await LasseZweiGleichzeitigEinstellenAsync(welt, inArbeit, """{"wipGrenze":3}""", """{"wipGrenze":5}""");

        var werte = await WipWechselAsync(welt);
        Assert.That(werte, Is.EqualTo(new[] { "[null,3]", "[3,5]" }), "zweite Setzung sieht die erste (gesperrt vor dem Lesen)");
        Assert.That(await welt.EinstellungAsync(inArbeit), Is.EqualTo("5|-|-|-|0"));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_zwei_Setzungen_verschiedener_Felder_zusammentreffen_dann_stehen_beide_Werte_in_beiden_Reihenfolgen(bool farbeZuerst)
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var inArbeit = await welt.IdAsync("In Arbeit");
        var farbe = """{"farbe":"teal"}""";
        var notiz = """{"notiz":"gleichzeitig"}""";

        await LasseZweiGleichzeitigEinstellenAsync(welt, inArbeit, farbeZuerst ? farbe : notiz, farbeZuerst ? notiz : farbe);

        Assert.That(await welt.EinstellungAsync(inArbeit), Is.EqualTo("-|gleichzeitig|teal|-|0"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'spalte.eingestellt';"), Is.EqualTo(2));
    }

    // Die Sperre der Spaltenzeile (ADR-0103 Entscheidung 6): wer die Zeile mit UPDLOCK hält — etwa die gesperrte Lesung der Zielspalte in I0044 —, hält das Einstellen vor dem Lesen auf;
    // erst danach liest es den Stand, den der andere hinterlassen hat. Mutant „Lesen ohne UPDLOCK“: das Einstellen liest den alten Stand durch und wartet erst am UPDATE.
    [Test]
    public async Task Wenn_die_Spaltenzeile_von_einem_anderen_Leser_mit_UPDLOCK_gehalten_wird_dann_wartet_das_Einstellen_vor_dem_Lesen_und_sieht_danach_dessen_Stand()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var inArbeit = await welt.IdAsync("In Arbeit");
        await using var halter = new SqlConnection(welt.Verbindung);
        await halter.OpenAsync();
        await using var transaktion = (SqlTransaction)await halter.BeginTransactionAsync();
        await Befehl(halter, transaktion, $"SELECT Id FROM dbo.Spalte WITH (UPDLOCK, ROWLOCK) WHERE Id = {inArbeit};").ExecuteScalarAsync();
        var gelesen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var einstellen = new SpalteEinstellen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler, null, (name, _) =>
        {
            gelesen.TrySetResult();
            return Task.CompletedTask;
        });
        var wer = welt.Welt.Mi;
        var lauf = Task.Run(async () => await einstellen.AusfuehrenAsync(wer, await welt.ErlaubtAsync(wer), inArbeit, Spaltenwelt.Aenderung("""{"wipGrenze":3}"""), default));

        Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, lauf), Is.True, "das Einstellen muss auf den Halter warten");
        Assert.That(gelesen.Task.IsCompleted, Is.False, "es hat die Spaltenzeile noch nicht gelesen (UPDLOCK schon beim Lesen)");
        await Befehl(halter, transaktion, $"UPDATE dbo.Spalte SET WipGrenze = 7 WHERE Id = {inArbeit};").ExecuteNonQueryAsync();
        await transaktion.CommitAsync();
        var ergebnis = await lauf.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.That(ergebnis, Is.TypeOf<Spaltenergebnis.Eingestellt>());
        var wert = (string)(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT NeuerWert FROM dbo.BoardEreignis WHERE Art = 'spalte.eingestellt';"))!;
        Assert.That(wert, Does.Contain("[7,3]"), "alt ist der Stand, den der Halter hinterließ");
    }

    [Test]
    public async Task Wenn_die_Spalte_unbekannt_fremd_oder_entfernt_ist_dann_ist_sie_unbekannt_und_keine_Zeile_aendert_sich()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var entfernte = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync("Blockiert")).SpalteId;
        await welt.EntferneAsync(entfernte);
        var fremdesBoard = await welt.Welt.MiLegtAnAsync("Bau");
        var fremdeSpalte = Boardwelt.Spalte(fremdesBoard, "In Arbeit").Id;
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.ZeilenallerTabellenAsync();
        var spalten = await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT STRING_AGG(CONCAT(Id, ',', GeaendertAm, ',', ISNULL(Farbe, '-')), ';') WITHIN GROUP (ORDER BY Id) FROM dbo.Spalte;");

        foreach (var id in new[] { entfernte, fremdeSpalte, int.MaxValue })
        {
            var ergebnis = await welt.StelleEinAsync(id, """{"farbe":"red"}""");

            Assert.That(ergebnis, Is.EqualTo(new Spaltenergebnis.SpalteUnbekannt(welt.Board.Id)), $"Spalte {id}");
        }

        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT STRING_AGG(CONCAT(Id, ',', GeaendertAm, ',', ISNULL(Farbe, '-')), ';') WITHIN GROUP (ORDER BY Id) FROM dbo.Spalte;"), Is.EqualTo(spalten));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_Bearbeiter_Eingeladener_oder_Fremder_einstellt_dann_ist_es_kein_Recht_oder_unbekannt_und_nichts_wird_geschrieben()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var inArbeit = await welt.IdAsync("In Arbeit");

        var fremdVorpruefung = await welt.Zugang.PruefeAsync(welt.Welt.Jb, "entwicklung", default);
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 2);
        var bearbeiter = await welt.Zugang.PruefeAsync(welt.Welt.Jb, "entwicklung", default);
        await welt.Welt.EntziehAsync(welt.Board, welt.Welt.Jb);
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 1);
        var eingeladen = await welt.Zugang.PruefeAsync(welt.Welt.Jb, "entwicklung", default);
        var vorher = await welt.ZeilenallerTabellenAsync();

        Assert.That(fremdVorpruefung, Is.TypeOf<Spaltenzugriff.BoardUnbekannt>(), "kein Sichtrecht heißt unbekannt");
        Assert.That(bearbeiter, Is.EqualTo(new Spaltenzugriff.KeinRecht(welt.Board.Id)));
        Assert.That(eingeladen, Is.EqualTo(new Spaltenzugriff.KeinRecht(welt.Board.Id)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
        Assert.That(await welt.EinstellungAsync(inArbeit), Is.EqualTo("-|-|-|-|0"));
    }

    [Test]
    public async Task Wenn_das_Recht_im_Fenster_entzogen_wird_dann_wird_unter_der_Sperre_abgewiesen_und_nichts_geschrieben()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var inArbeit = await welt.IdAsync("In Arbeit");
        await welt.Welt.GewaehreAsync(welt.Board, welt.Welt.Jb, 3);
        var zugriff = await welt.ErlaubtAsync(welt.Welt.Jb);
        var einstellen = new SpalteEinstellen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler, _ => welt.Welt.EntziehAsync(welt.Board, welt.Welt.Jb), null);
        welt.Verteiler.Meldungen.Clear();

        var ergebnis = await einstellen.AusfuehrenAsync(welt.Welt.Jb, zugriff, inArbeit, Spaltenwelt.Aenderung("""{"wipGrenze":3}"""), default);

        Assert.That(ergebnis, Is.EqualTo(new Spaltenergebnis.BoardUnbekannt()));
        Assert.That(await welt.EinstellungAsync(inArbeit), Is.EqualTo("-|-|-|-|0"));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_der_Superadmin_ohne_eigenes_Recht_einstellt_dann_gelingt_es()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();

        var ergebnis = await welt.StelleEinAsync(await welt.IdAsync("In Arbeit"), """{"farbe":"red"}""", welt.Welt.Superadmin);

        Assert.That(ergebnis, Is.TypeOf<Spaltenergebnis.Eingestellt>());
    }

    [Test]
    public async Task Wenn_eine_Spalte_mit_Einstellungen_und_ohne_Karten_entfernt_wird_dann_gelingt_es_und_das_Register_der_Spaltenverweise_bleibt()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var blockiert = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync("Blockiert")).SpalteId;
        await welt.StelleEinAsync(blockiert, """{"notiz":"wartet auf Freigabe","farbe":"red","wipGrenze":1,"eigentuemer":"human","datumstrenner":true}""");
        var register = Spaltenverweise.Bestand.Count;

        var ergebnis = await welt.EntferneAsync(blockiert);

        Assert.That(ergebnis, Is.EqualTo(new Spaltenergebnis.Entfernt(welt.Board.Id, blockiert)));
        Assert.That(Spaltenverweise.Bestand, Has.Count.EqualTo(register), "die Einstellungen sind keine Verweise auf die Spalte");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Spalte WHERE Id = {blockiert} AND EntferntAm IS NOT NULL;"), Is.EqualTo(1));
    }

    private static async Task LasseZweiGleichzeitigEinstellenAsync(Spaltenwelt welt, int spalte, string ersteAenderung, string zweiteAenderung)
    {
        var amHaken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var langsam = new SpalteEinstellen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler, null, async (_, ct) =>
        {
            amHaken.TrySetResult();
            await frei.Task.WaitAsync(ct);
        });
        var mi = welt.Welt.Mi;
        var erlaubt = await welt.ErlaubtAsync(mi);
        var erste = Task.Run(() => langsam.AusfuehrenAsync(mi, erlaubt, spalte, Spaltenwelt.Aenderung(ersteAenderung), default));
        await amHaken.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var zweite = Task.Run(() => welt.Einstellen.AusfuehrenAsync(mi, erlaubt, spalte, Spaltenwelt.Aenderung(zweiteAenderung), default));

        Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweite), Is.True, "die zweite Setzung wartet auf die erste");
        frei.SetResult();
        Assert.That(await erste.WaitAsync(TimeSpan.FromSeconds(10)), Is.TypeOf<Spaltenergebnis.Eingestellt>());
        Assert.That(await zweite.WaitAsync(TimeSpan.FromSeconds(10)), Is.TypeOf<Spaltenergebnis.Eingestellt>());
    }

    private static async Task<string[]> WipWechselAsync(Spaltenwelt welt)
    {
        var werte = new List<string>();
        await using var verbindung = new SqlConnection(welt.Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT NeuerWert FROM dbo.BoardEreignis WHERE Art = 'spalte.eingestellt' ORDER BY Nr;";
        await using var leser = await befehl.ExecuteReaderAsync();
        while (await leser.ReadAsync())
        {
            using var dokument = JsonDocument.Parse(leser.GetString(0));
            werte.Add(dokument.RootElement.GetProperty("geaendert").GetProperty("wipGrenze").GetRawText());
        }

        return [.. werte];
    }

    private static SqlCommand Befehl(SqlConnection verbindung, SqlTransaction transaktion, string sql)
    {
        var befehl = verbindung.CreateCommand();
        befehl.Transaction = transaktion;
        befehl.CommandText = sql;
        return befehl;
    }

    private static async Task<object?> AndereSpaltenAsync(Spaltenwelt welt, int spalte) =>
        await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT STRING_AGG(CONCAT(Id, ',', Name, ',', GeaendertAm, ',', ISNULL(CONVERT(NVARCHAR(10), WipGrenze), '-'), ',', ISNULL(Farbe, '-'), ',', Datumstrenner), ';') WITHIN GROUP (ORDER BY Id)
              FROM dbo.Spalte
             WHERE Id <> {spalte};
            """);

    private static async Task DreiKartenAsync(Spaltenwelt welt, int spalte)
    {
        for (var nummer = 1; nummer <= 3; nummer++)
        {
            await welt.PlatziereAsync(spalte, nummer * 1024L, Guid.NewGuid());
        }
    }
}
