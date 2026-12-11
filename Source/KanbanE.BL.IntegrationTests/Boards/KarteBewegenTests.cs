using System.Diagnostics.Metrics;
using System.Text.Json;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Boards.Bewegen;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Boards;

[TestFixture]
public sealed class KarteBewegenTests
{
    [Test]
    public async Task Wenn_die_Bewegungsanfrage_abgewiesen_wird_dann_verschieben_nur_Berechtigte_die_Karte()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var von = Boardwelt.Spalte(board, "Zu erledigen").Id;
        var nach = Boardwelt.Spalte(board, "In Arbeit").Id;
        var karte = await LegeAnAsync(welt, von);
        var verteiler = new Bewegungsmeldungen(welt.Verbindung);
        var interactor = new KarteBewegen(welt.Verbindung, welt.Uhr, verteiler);

        var fehler = await interactor.AusfuehrenAsync(welt.Mi, "entwicklung", Rohwerte(karte, nach, -1));
        Assert.That(fehler, Is.EqualTo(new Bewegungsergebnis.UngueltigeForm("index.ungueltig", board.Id)));
        var ohneSicht = await interactor.AusfuehrenAsync(welt.Jb, "entwicklung", Rohwerte(karte, nach, -1));
        Assert.That(ohneSicht, Is.EqualTo(new Bewegungsergebnis.UngueltigeForm("index.ungueltig", null)),
            "ein Board, das der Benutzer nicht sieht, wird in der Abweisung nicht genannt");
        Assert.That(await interactor.LiesBoardIdAsync(welt.Mi, "entwicklung"), Is.EqualTo(board.Id));
        Assert.That(await interactor.LiesBoardIdAsync(welt.Jb, "entwicklung"), Is.Null);
        Assert.That(await interactor.LiesBoardIdAsync(welt.Mi, "gibtsnicht"), Is.Null);
        var unbekannt = await interactor.AusfuehrenAsync(welt.Mi, "entwicklung", Rohwerte(Guid.NewGuid(), nach, 0));
        Assert.That(unbekannt, Is.TypeOf<Bewegungsergebnis.AufgabeNichtGefunden>());
        var ohneRecht = await interactor.AusfuehrenAsync(welt.Jb, "entwicklung", Rohwerte(karte, nach, 0));
        Assert.That(ohneRecht, Is.TypeOf<Bewegungsergebnis.ZugOhneSichtbaresBoard>());
        await welt.GewaehreAsync(board, welt.Jb, 1);
        var eingeladen = await interactor.AusfuehrenAsync(welt.Jb, "entwicklung", Rohwerte(karte, nach, 0));
        Assert.That(eingeladen, Is.TypeOf<Bewegungsergebnis.ZugOhneBearbeitungsrecht>());
        Assert.That(await ReihenfolgeAsync(welt, von), Is.EqualTo(new[] { karte }));
        Assert.That(await ReihenfolgeAsync(welt, nach), Is.Empty);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Spaltenwechsel"), Is.EqualTo(1));
        Assert.That(verteiler.Meldungen, Is.Empty);

        var superadmin = await interactor.AusfuehrenAsync(welt.Superadmin, "entwicklung", Rohwerte(karte, nach, 0));
        Assert.That(((Bewegungsergebnis.Bewegt)superadmin).HatSichBewegt, Is.True);
        Assert.That(await ReihenfolgeAsync(welt, nach), Is.EqualTo(new[] { karte }));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Spaltenwechsel"), Is.EqualTo(2));
        Assert.That(verteiler.Meldungen, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Karte_wechselt_oder_umsortiert_wird_dann_stimmen_Historie_und_Meldungen_nach_dem_Commit()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var von = Boardwelt.Spalte(board, "Zu erledigen").Id;
        var nach = Boardwelt.Spalte(board, "In Arbeit").Id;
        var erledigt = Boardwelt.Spalte(board, "Erledigt").Id;
        var aufgabe = await LegeAnAsync(welt, von);
        var andere = await LegeAnAsync(welt, nach);
        var verteiler = new Bewegungsmeldungen(welt.Verbindung);
        var interactor = new KarteBewegen(welt.Verbindung, welt.Uhr, verteiler);

        Assert.That(await ZugAsync(welt, interactor, aufgabe, nach, 1), Is.True);
        Assert.That(await ReihenfolgeAsync(welt, nach), Is.EqualTo(new[] { andere, aufgabe }));
        Assert.That(await ZugAsync(welt, interactor, aufgabe, nach, 0), Is.True);
        Assert.That(await ReihenfolgeAsync(welt, nach), Is.EqualTo(new[] { aufgabe, andere }));
        Assert.That(await ZugAsync(welt, interactor, aufgabe, erledigt, 0), Is.True);
        Assert.That(await ZugAsync(welt, interactor, aufgabe, erledigt, 99), Is.False);
        Assert.That(await ReihenfolgeAsync(welt, erledigt), Is.EqualTo(new[] { aufgabe }));

        var historie = await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT STRING_AGG(CONCAT(VonSpalteId, '>', NachSpalteId, '|', BenutzerId, '|', PersonId, '|', Nachgetragen), ',')
                   WITHIN GROUP (ORDER BY Nr)
              FROM dbo.Spaltenwechsel
             WHERE AufgabeId = '{aufgabe}';
            """);
        var person = $"{welt.Mi.Id}|{welt.Mi.EigenePersonId}|0";
        Assert.That(historie, Is.EqualTo($">{von}|{person},{von}>{nach}|{person},{nach}>{erledigt}|{person}"));
        Assert.That(verteiler.Meldungen.Select(m => m.Art), Is.EqualTo(new[] { "aufgabe.bewegt", "aufgabe.umgeordnet", "aufgabe.bewegt" }));
        // Angriffsmatrix I0070 R2/R5: Aufgabe, Nach- und Von-Spalte stehen im Ereignis (beim Umsortieren gleich), genau eines je geändertem Zug.
        Assert.That(verteiler.Meldungen.Select(m => (m.AufgabeId, m.SpalteId, m.VonSpalteId)), Is.EqualTo(new (Guid?, int?, int?)[]
        {
            (aufgabe, nach, von), (aufgabe, nach, nach), (aufgabe, erledigt, nach)
        }));
        Assert.That(verteiler.Meldungen.Select(m => m.Zeitpunkt), Is.All.EqualTo(Boardwelt.Zehn));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeEreignis"), Is.EqualTo(2));
        var wechselNummer = verteiler.Meldungen[0].Nr;
        var update = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Verbindung,
            $"UPDATE dbo.Spaltenwechsel SET Nachgetragen = 1 WHERE Nr = {wechselNummer};"));
        var delete = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Verbindung,
            $"DELETE FROM dbo.Spaltenwechsel WHERE Nr = {wechselNummer};"));
        Assert.That(update!.Number, Is.EqualTo(50001));
        Assert.That(delete!.Number, Is.EqualTo(50001));
    }

    [Test]
    public async Task Wenn_eine_neue_Historienzeile_eine_Person_traegt_dann_bleibt_ein_alter_Eintrag_ohne_Person()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var spalte = Boardwelt.Spalte(board, "Zu erledigen").Id;
        var ohnePerson = new AufgabeAnlegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), Guid.NewGuid);
        var alt = (Aufgabenanlageergebnis.AufgabeAngelegt)await ohnePerson.AusfuehrenAsync(welt.Mi with { EigenePersonId = null },
            new Aufgabenanfrage("Historischer Bestand", "entwicklung", [], spalte));

        var neu = await LegeAnAsync(welt, spalte);

        var alterZugang = await Datenbank.LiesWertAsync(welt.Verbindung,
            $"SELECT PersonId FROM dbo.Spaltenwechsel WHERE AufgabeId = '{alt.Aufgabe.Id}';");
        var neuerZugang = await Datenbank.LiesWertAsync(welt.Verbindung,
            $"SELECT PersonId FROM dbo.Spaltenwechsel WHERE AufgabeId = '{neu}';");
        var neuesEreignis = await Datenbank.LiesWertAsync(welt.Verbindung,
            $"SELECT PersonId FROM dbo.AufgabeEreignis WHERE AufgabeId = '{neu}';");
        Assert.That(alterZugang, Is.EqualTo(DBNull.Value));
        Assert.That(neuerZugang, Is.EqualTo(welt.Mi.EigenePersonId));
        Assert.That(neuesEreignis, Is.EqualTo(welt.Mi.EigenePersonId));
    }

    [Test]
    public async Task Wenn_ein_Zug_den_Ort_gelesen_hat_dann_sind_Board_und_Zielspalte_bis_zum_Commit_geschuetzt()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var von = Boardwelt.Spalte(board, "Zu erledigen").Id;
        var nach = Boardwelt.Spalte(board, "In Arbeit").Id;
        var aufgabe = await LegeAnAsync(welt, von);
        var interactor = new KarteBewegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var schritte = new Bewegungsschritte(async _ =>
        {
            var versucheZweitenZug = new SqlZugriff().MitVerbindungAsync(welt.Verbindung, sql => sql.InTransaktionAsync(async tx =>
            {
                await tx.FuehreAusAsync("SET LOCK_TIMEOUT 0;", [], default);
                return await new PlatzRepository().SperreBoardAsync(tx, board.Id, default);
            }, default), default);
            var boardsperre = Assert.ThrowsAsync<SqlException>(() => versucheZweitenZug);
            Assert.That(boardsperre!.Number, Is.EqualTo(1222), "eine zweite Bewegung darf noch nicht lesen");

            var entfernen = $"UPDATE dbo.Spalte SET EntferntAm = SYSDATETIMEOFFSET() WHERE Id = {nach};";
            var spaltensperre = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Verbindung, "SET LOCK_TIMEOUT 0; " + entfernen));
            Assert.That(spaltensperre!.Number, Is.EqualTo(1222), "das Entfernen darf noch nicht schreiben");
        }, _ => Task.CompletedTask);

        Assert.That(await ZugAsync(welt, interactor, aufgabe, nach, 0, schritte), Is.True);
        var zurueck = await interactor.AusfuehrenAsync(welt.Mi, "entwicklung", Rohwerte(aufgabe, von, 0));
        Assert.That(((Bewegungsergebnis.Bewegt)zurueck).Von.Id, Is.EqualTo(nach));
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Spalte SET EntferntAm = SYSDATETIMEOFFSET() WHERE Id = {nach};");
        var abgewiesen = await interactor.AusfuehrenAsync(welt.Mi, "entwicklung", Rohwerte(aufgabe, nach, 0));
        Assert.That(abgewiesen, Is.TypeOf<Bewegungsergebnis.ZugInUnzulaessigeSpalte>());
        Assert.That(await ReihenfolgeAsync(welt, von), Is.EqualTo(new[] { aufgabe }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_20_Beweger_und_4_Anleger_gleichzeitig_arbeiten_dann_bleibt_jede_Karte_einmal_mit_korrekter_Historie(bool mitRollback)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var spalten = new[] { "Zu erledigen", "In Arbeit", "Erledigt" }.Select(name => Boardwelt.Spalte(board, name).Id).ToArray();
        var karten = new List<Guid>();
        for (var i = 0; i < 300; i++)
        {
            karten.Add(await LegeAnAsync(welt, spalten[i % 3]));
        }

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var interactor = new KarteBewegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var zuege = Enumerable.Range(0, 20).Select(BewegeNachStartAsync).ToArray();
        var anlagen = Enumerable.Range(0, 4).Select(LegeNachStartAnAsync).ToArray();
        start.SetResult();
        await Task.WhenAll(zuege.Concat(anlagen));

        var bestand = await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT CONCAT(COUNT(*), '|', COUNT(DISTINCT AufgabeId)) FROM dbo.Platz;");
        Assert.That(bestand, Is.EqualTo("304|304"));
        var erwarteteWechsel = 10;
        if (mitRollback)
        {
            erwarteteWechsel = 8;
        }

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Spaltenwechsel WHERE VonSpalteId IS NOT NULL"),
            Is.EqualTo(erwarteteWechsel));

        async Task LegeNachStartAnAsync(int index)
        {
            await start.Task;
            await LegeAnAsync(welt, spalten[index % 3]);
        }

        async Task BewegeNachStartAsync(int index)
        {
            await start.Task;
            var von = spalten[index % 3];
            var nach = spalten[(index + 1) % 3];
            var scheitert = mitRollback && index % 10 == 0;
            if (scheitert)
            {
                var positionVorher = await LiesPositionAsync(karten[index]);
                var schritte = new Bewegungsschritte(_ => Task.CompletedTask, _ => throw new AbgebrochenerZug());
                Assert.ThrowsAsync<AbgebrochenerZug>(() => ZugAsync(welt, interactor, karten[index], nach, 1, schritte));
                Assert.That(await LiesPositionAsync(karten[index]), Is.EqualTo(positionVorher));
                var wechsel = await Datenbank.ZaehleAsync(welt.Verbindung,
                    $"SELECT COUNT(*) FROM dbo.Spaltenwechsel WHERE VonSpalteId IS NOT NULL AND AufgabeId = '{karten[index]}';");
                Assert.That(wechsel, Is.Zero);
                return;
            }

            var ziel = von;
            if (index % 2 == 0)
            {
                ziel = nach;
            }
            Assert.That(await ZugAsync(welt, interactor, karten[index], ziel, 1), Is.True);
        }

        Task<object?> LiesPositionAsync(Guid karte) => Datenbank.LiesWertAsync(welt.Verbindung,
            $"SELECT CONCAT(SpalteId, '|', Position) FROM dbo.Platz WHERE AufgabeId = '{karte}';");
    }

    [Test]
    [NonParallelizable]
    public async Task Wenn_3000_Zuege_ueber_drei_Spalten_laufen_dann_stimmt_die_Reihenfolge_nach_jedem_Zug_mit_dem_Listenmodell_ueberein()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var spalten = new[] { "Zu erledigen", "In Arbeit", "Erledigt" }.Select(name => Boardwelt.Spalte(board, name).Id).ToArray();
        var listen = spalten.Select(_ => new List<Guid>()).ToArray();
        var karten = new List<Guid>();
        for (var i = 0; i < 40; i++)
        {
            var spalte = i % 3;
            var karte = await LegeAnAsync(welt, spalten[spalte]);
            karten.Add(karte);
            listen[spalte].Insert(0, karte);
        }

        var zufall = new Random(62);
        var interactor = new KarteBewegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        for (var i = 0; i < 3000; i++)
        {
            var karte = karten[zufall.Next(karten.Count)];
            var von = Array.FindIndex(listen, liste => liste.Contains(karte));
            var nach = zufall.Next(spalten.Length);
            listen[von].Remove(karte);
            var anzahl = listen[nach].Count;
            var index = zufall.Next(5) switch { 0 => 0, 1 => 1, 2 => anzahl / 2, 3 => anzahl, _ => anzahl + 3 };
            listen[nach].Insert(Math.Min(index, anzahl), karte);
            await ZugAsync(welt, interactor, karte, spalten[nach], index);
            for (var spalte = 0; spalte < spalten.Length; spalte++)
            {
                Assert.That(await ReihenfolgeAsync(welt, spalten[spalte]), Is.EqualTo(listen[spalte]), $"nach Zug {i}, Spalte {spalte}");
            }
        }

        var neu = await LegeAnAsync(welt, spalten[1]);
        Assert.That(await ReihenfolgeAsync(welt, spalten[1]), Is.EqualTo(listen[1].Prepend(neu)));
    }

    [TestCase(false, 1000, 5)]
    [TestCase(true, 100, 6)]
    [NonParallelizable]
    public async Task Wenn_Karten_wiederholt_umsortiert_werden_dann_bleibt_die_Zahl_der_Neuordnungen_begrenzt(bool immerPlatzZwei, int zuege, int hoechstens)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var spalte = Boardwelt.Spalte(board, "In Arbeit").Id;
        for (var i = 0; i < 50; i++)
        {
            await LegeAnAsync(welt, spalte);
        }

        long gezaehlt = 0;
        using var hoerer = new MeterListener();
        hoerer.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Name == "kanbanE.platz.neuordnungen" && instrument.Meter.Name == "KanbanE.Platzierung")
            {
                listener.EnableMeasurementEvents(instrument);
            }
        };
        hoerer.SetMeasurementEventCallback<long>((_, anzahl, _, _) => Interlocked.Add(ref gezaehlt, anzahl));
        hoerer.Start();
        var zufall = new Random(62);
        var interactor = new KarteBewegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var reihenfolge = (await ReihenfolgeAsync(welt, spalte)).ToList();
        for (var i = 0; i < zuege; i++)
        {
            var bisherigeStelle = reihenfolge.Count - 1;
            var index = 1;
            if (!immerPlatzZwei)
            {
                bisherigeStelle = zufall.Next(reihenfolge.Count);
                index = zufall.Next(reihenfolge.Count);
            }
            var karte = reihenfolge[bisherigeStelle];
            Assert.That(await ZugAsync(welt, interactor, karte, spalte, index), Is.EqualTo(bisherigeStelle != index));
            reihenfolge.RemoveAt(bisherigeStelle);
            reihenfolge.Insert(index, karte);
        }

        Assert.That(await ReihenfolgeAsync(welt, spalte), Is.EqualTo(reihenfolge));
        Assert.That(gezaehlt, Is.LessThanOrEqualTo(hoechstens));
        if (immerPlatzZwei)
        {
            Assert.That(gezaehlt, Is.Positive, "Positivkontrolle des Zählers");
        }
    }

    // I0184 / R00023 US-3: Ein offenes Anlegen hält den Platz −2048 zwischen zwei bestätigten Karten. Der Zug auf Platz 2 liest die Nachbarn
    // unter Sperre (READCOMMITTEDLOCK, ADR-0031), wartet auf das Anlegen und sieht danach drei Nachbarn; ohne den Hinweis las er unter
    // Zeilenversionen nur −3072 und −1024, bildete die Mitte −2048 und verletzte PK_Platz (2627).
    [Test]
    public async Task Wenn_ein_Anlegen_die_Luecke_zwischen_zwei_Karten_haelt_dann_wartet_der_Zug_auf_Platz_2_und_endet_ohne_2627()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var von = Boardwelt.Spalte(board, "Zu erledigen").Id;
        var nach = Boardwelt.Spalte(board, "In Arbeit").Id;
        var bewegte = await LegeAnAsync(welt, von);
        var erste = Guid.NewGuid();
        var zweite = Guid.NewGuid();
        var dritte = Guid.NewGuid();
        await welt.PlatziereAsync(board, "In Arbeit", -3072, erste);
        await welt.PlatziereAsync(board, "In Arbeit", -1024, zweite);
        await welt.PlatziereAsync(board, "In Arbeit", 1024, dritte);
        await Datenbank.FuehreAusAsync(welt.Verbindung, "ALTER SEQUENCE dbo.PlatzOben RESTART WITH -2048;");
        var anleger = Guid.NewGuid();
        await OffenesAnlegen.InstalliereAsync(welt.Verbindung);
        await OffenesAnlegen.MerkeVorAsync(welt.Verbindung, anleger);
        var offen = new AufgabeAnlegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), () => anleger)
            .AusfuehrenAsync(welt.Mi, new Aufgabenanfrage("Offen", "entwicklung", [], nach));
        Task<bool>? zug = null;
        try
        {
            await OffenesAnlegen.WarteBisAmHakenAsync(welt.Verbindung, anleger, offen);
            Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT Position FROM dbo.Platz WITH (NOLOCK) WHERE AufgabeId = '{anleger}'"),
                Is.EqualTo(-2048L), "das offene Anlegen hält die Lücke");

            zug = ZugAsync(welt, new KarteBewegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler()), bewegte, nach, 1);
            var wartetAufDasAnlegen = await Task.WhenAny(zug, Task.Delay(TimeSpan.FromSeconds(1))) != zug;
            Assert.That(wartetAufDasAnlegen, Is.True, "der Zug wartet auf das offene Anlegen (Lesen unter Sperre) und rät die Lücke nicht");
        }
        finally
        {
            await OffenesAnlegen.GibFreiAsync(welt.Verbindung);
        }

        Assert.That(await offen, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>());
        Assert.That(await zug!, Is.True, "der Zug endet nach dem Abschluss des Anlegens ohne Fehler");
        Assert.That(await ReihenfolgeAsync(welt, nach), Is.EqualTo(new[] { erste, bewegte, anleger, zweite, dritte }));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(DISTINCT Position) FROM dbo.Platz WHERE SpalteId = {nach}"), Is.EqualTo(5),
            "fünf Karten auf fünf verschiedenen Plätzen");
    }

    private static async Task<Guid> LegeAnAsync(Boardwelt welt, int spalte)
    {
        var anlegen = new AufgabeAnlegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), Guid.NewGuid);
        var ergebnis = await anlegen.AusfuehrenAsync(welt.Mi, new Aufgabenanfrage("Testkarte", "entwicklung", [], spalte));
        return ((Aufgabenanlageergebnis.AufgabeAngelegt)ergebnis).Aufgabe.Id;
    }

    private static async Task<bool> ZugAsync(Boardwelt welt, KarteBewegen interactor, Guid karte, int spalte, int index, Bewegungsschritte? schritte = null)
    {
        var ergebnis = await interactor.AusfuehrenAsync(welt.Mi, "entwicklung", Rohwerte(karte, spalte, index), schritte);
        return ((Bewegungsergebnis.Bewegt)ergebnis).HatSichBewegt;
    }

    private static JsonElement Rohwerte(Guid aufgabe, int spalte, int index) => JsonSerializer.SerializeToElement(new { aufgabe, spalte, index });

    private static async Task<Guid[]> ReihenfolgeAsync(Boardwelt welt, int spalte)
    {
        var wert = await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT STRING_AGG(CONVERT(VARCHAR(MAX), AufgabeId), ',') WITHIN GROUP (ORDER BY Position)
              FROM dbo.Platz
             WHERE SpalteId = {spalte};
            """);
        if (wert is string reihenfolge)
        {
            return reihenfolge.Split(',').Select(Guid.Parse).ToArray();
        }

        return [];
    }

    private sealed class AbgebrochenerZug : Exception;

    private sealed class Bewegungsmeldungen(string verbindung) : IEreignisverteiler
    {
        public List<GeschriebenesEreignis> Meldungen { get; } = [];

        public async Task MeldenAsync(GeschriebenesEreignis ereignis)
        {
            if (ereignis.Art == "aufgabe.bewegt")
            {
                var zeitpunkt = await Datenbank.LiesWertAsync(verbindung,
                    $"SET LOCK_TIMEOUT 0; SELECT Zeitpunkt FROM dbo.Spaltenwechsel WHERE Nr = {ereignis.Nr};");
                Assert.That(zeitpunkt, Is.EqualTo(ereignis.Zeitpunkt), "die Zeile ist bereits committet");
            }

            Meldungen.Add(ereignis);
        }
    }
}
