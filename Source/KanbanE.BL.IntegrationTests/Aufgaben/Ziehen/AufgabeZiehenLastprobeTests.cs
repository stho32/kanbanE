using KanbanE.BL.Aufgaben.Ziehen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Aufgaben.Reservierung;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Ziehen;

// Lastprobe des Kriteriums von B1619 (R00156, ADR-0110 Festlegung 11): vier Sitzungen, drei Boards mit gegenläufiger Folge derselben Karten, je Sitzung 400 Züge (hin und zurück
// über die Folgespalte), Datenbank mit READ_COMMITTED_SNAPSHOT ON. Erwartet: 0 × Fehler 1205 (Verklemmung) und 0 × 2627 (doppelter Schlüssel). Aufwendig, darum ausdrücklich zu fahren.
[TestFixture]
[Explicit("Lastprobe B1619: vor dem Zusammenführen mit --filter FullyQualifiedName~Lastprobe fahren")]
public sealed class AufgabeZiehenLastprobeTests
{
    private const int Zuege = 400;
    private const int Karten = 24;

    [Test]
    public async Task Vier_Sitzungen_auf_drei_Boards_mit_gegenlaeufiger_Kartenfolge_ergeben_keine_Verklemmung_und_keinen_doppelten_Schluessel()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var rcsi = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT CAST(is_read_committed_snapshot_on AS INT) FROM sys.databases WHERE name = DB_NAME();");
        Assert.That(rcsi, Is.EqualTo(1), "die Lastprobe läuft unter READ_COMMITTED_SNAPSHOT ON");
        var boards = new List<KanbanE.BL.Boards.Board>();
        for (var i = 0; i < 3; i++)
        {
            var board = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, $"Last {i}");
            await welt.Lese.Welt.GewaehreAsync(board, welt.St, 2);
            await welt.Lese.Welt.GewaehreAsync(board, welt.Tk, 2);
            boards.Add(board);
        }

        var karten = Enumerable.Range(0, Karten).Select(_ => Guid.NewGuid()).ToList();
        for (var b = 0; b < boards.Count; b++)
        {
            for (var k = 0; k < Karten; k++)
            {
                var stelle = b switch { 0 => k, 1 => Karten - 1 - k, _ => (k * 7) % Karten };
                await welt.Lese.Welt.PlatziereAsync(boards[b], "Zu erledigen", (stelle + 1) * 1024L, karten[k]);
            }
        }

        var sitzungen = new (AngemeldeterBenutzer Benutzer, string Instanz)[]
        {
            (welt.Entw, "s1"), (welt.Rev, "s2"), (welt.Reviewer, "s3"), (welt.Rev, "s4")
        };
        var zaehler = new Zaehler();

        await Task.WhenAll(sitzungen.Select((sitzung, nummer) => FahreAsync(welt, boards, sitzung.Benutzer, sitzung.Instanz, nummer, zaehler)));

        TestContext.Out.WriteLine($"LASTPROBE Züge {zaehler.Zuege}, leer {zaehler.Leer}, 1205: {zaehler.Verklemmungen}, 2627: {zaehler.Doppelt}, andere Fehler: {zaehler.Andere}");
        Assert.That(zaehler.Verklemmungen, Is.EqualTo(0), "1205");
        Assert.That(zaehler.Doppelt, Is.EqualTo(0), "2627");
        Assert.That(zaehler.Andere, Is.EqualTo(0));
        Assert.That(zaehler.Zuege, Is.GreaterThan(0), "es wurde wirklich gezogen");
    }

    private static async Task FahreAsync(Reservierungswelt welt, List<KanbanE.BL.Boards.Board> boards, AngemeldeterBenutzer benutzer, string instanz, int nummer, Zaehler zaehler)
    {
        var ziehen = new AufgabeZiehen(welt.Verbindung, welt.Uhr, welt.Verteiler);
        for (var zug = 0; zug < Zuege; zug++)
        {
            var board = boards[(nummer + zug) % boards.Count];
            var vorwaerts = zug % 2 == 0;
            var anfrage = new Ziehanfrage(vorwaerts ? "Zu erledigen" : "In Arbeit", vorwaerts ? null : "Zu erledigen");
            try
            {
                var ergebnis = await ziehen.AusfuehrenAsync(benutzer, board.Slug, anfrage, Reservierungswelt.Kennung(instanz));
                if (ergebnis is Ziehergebnis.Gezogen)
                {
                    zaehler.ZaehleZug();
                }
                else
                {
                    zaehler.ZaehleLeer();
                }
            }
            catch (SqlException fehler) when (fehler.Number == 1205)
            {
                zaehler.ZaehleVerklemmung();
            }
            catch (SqlException fehler) when (fehler.Number == 2627)
            {
                zaehler.ZaehleDoppelt();
            }
            catch (Exception)
            {
                zaehler.ZaehleAndere();
            }
        }
    }

    private sealed class Zaehler
    {
        private int _zuege;
        private int _leer;
        private int _verklemmungen;
        private int _doppelt;
        private int _andere;

        public int Zuege => _zuege;
        public int Leer => _leer;
        public int Verklemmungen => _verklemmungen;
        public int Doppelt => _doppelt;
        public int Andere => _andere;

        public void ZaehleZug() => Interlocked.Increment(ref _zuege);
        public void ZaehleLeer() => Interlocked.Increment(ref _leer);
        public void ZaehleVerklemmung() => Interlocked.Increment(ref _verklemmungen);
        public void ZaehleDoppelt() => Interlocked.Increment(ref _doppelt);
        public void ZaehleAndere() => Interlocked.Increment(ref _andere);
    }
}
