using System.Text.Json;
using System.Diagnostics;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardInfostromTests
{
    [Test]
    public async Task Wenn_Info_und_Kartenzug_dasselbe_Board_aendern_dann_kommen_beide_Weckrufe_am_selben_Strom_an()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        var mi = await board.MiAsync();
        var jb = await board.JbAsync();
        var karte = await board.GegebenKarteInSpalteAsync("Infopunkt erläutern", "Zu erledigen");
        var ziel = await board.SpalteAsync(AufgabeAnlegen.Board, "In Arbeit");
        await board.WennInfoereignisseGelesenWerdenAsync(jb, async lies =>
        {
            var gesetzt = await board.WennInfoGesetztWirdAsync(mi, """{"text":"Abschnitt für das Team"}""");
            Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
            AssertWeckruf(await lies(), "info.geaendert", ["id", "art", "board", "zeit"]);
            var bewegt = await board.WennEinClientBewegtAsync(mi, AufgabeAnlegen.Board, karte, ziel);
            Assert.That(bewegt.Status, Is.EqualTo(200), bewegt.Inhalt);
            AssertWeckruf(await lies(), "aufgabe.bewegt", ["id", "art", "board", "zeit", "aufgabe", "spalte", "vonSpalte"]);
        });
    }

    [Test]
    public async Task Wenn_Herkunft_oder_Recht_nicht_stimmen_dann_beginnt_kein_Strom()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var jb = await board.JbAsync();
        var gesperrt = await board.WennStromVerweigertWirdAsync(jb);
        var unbekannt = await board.WennStromVerweigertWirdAsync(jb, "gibtsnicht");
        Assert.That(gesperrt.Status, Is.EqualTo(404));
        Assert.That(gesperrt.Inhalt, Is.EqualTo("""{"fehler":"board.nicht-gefunden"}"""));
        Assert.That(unbekannt.Inhalt, Is.EqualTo(gesperrt.Inhalt));
        var lesen = await board.WennInfoGelesenWirdAsync(jb);
        Assert.That(OhneDatum(gesperrt.Kopfzeilen), Is.EqualTo(OhneDatum(lesen.Kopfzeilen)));
        Assert.That(OhneDatum(gesperrt.Kopfzeilen), Is.EqualTo(OhneDatum(unbekannt.Kopfzeilen)));
        Assert.That(gesperrt.Inhalt, Is.EqualTo(lesen.Inhalt));
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennStromVerweigertWirdAsync(null), 401, "anmeldung.erforderlich");
        await board.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        foreach (var abrufstelle in new[] { "same-site", "cross-site" })
        {
            var fremd = await board.WennStromVerweigertWirdAsync(jb, abrufstelle: abrufstelle);
            AufgabeAnlegen.DannWurdeAbgewiesen(fremd, 403, "herkunft.unzulaessig");
            Assert.That(fremd.Kopfzeilen.Any(kopf => kopf.StartsWith("access-control-allow-origin:", StringComparison.OrdinalIgnoreCase)), Is.False);
        }

        // Ohne Sec-Fetch-Site entscheidet allein der Origin-Kopf; der Strom gilt dabei wie ein Schreibzug.
        foreach (var herkunft in new[] { "https://fremd.example", "null", "http://127.0.0.1", "https://127.0.0.1:12345" })
        {
            var fremd = await board.WennStromVerweigertWirdAsync(jb, herkunft: herkunft);
            AufgabeAnlegen.DannWurdeAbgewiesen(fremd, 403, "herkunft.unzulaessig");
        }
    }

    [Test]
    public async Task Wenn_die_Boardabfrage_nicht_eindeutig_ist_dann_beginnt_kein_Strom()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        foreach (var abfrage in new[] { "", "?board=", "?board=entwicklung&board=personal", "?board[]=entwicklung" })
        {
            var abgewiesen = await board.WennStromMitAbfrageAngefordertWirdAsync(abfrage, mi);
            AufgabeAnlegen.DannWurdeAbgewiesen(abgewiesen, 400, "board.ungueltig");
        }

        await board.WennInfoereignisseGelesenWerdenAsync(board.Superadmin, _ => Task.CompletedTask);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_Recht_oder_Sitzung_entfaellt_dann_endet_der_laufende_Strom_am_Herzschlag(bool nurRecht)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        var jb = await board.JbAsync();
        await board.WennInfoereignisseGelesenWerdenAsync(jb, async lies =>
        {
            if (nurRecht)
            {
                await board.WennJbDasRechtVerliertAsync();
                var lesung = await board.WennInfoGelesenWirdAsync(jb);
                AufgabeAnlegen.DannWurdeAbgewiesen(lesung, 404, "board.nicht-gefunden");
            }
            else
            {
                var abmeldung = await board.WennDieSitzungAbgemeldetWirdAsync(jb);
                Assert.That(abmeldung.Status, Is.EqualTo(204));
            }

            if (nurRecht)
            {
                Assert.That(await lies(), Is.EqualTo("""{"grund":"recht"}"""), "Schlussrahmen zugriff.beendet (R00040)");
            }

            var ende = Assert.ThrowsAsync<EndOfStreamException>(async () => await lies());
            Assert.That(ende, Is.Not.Null);
        }, fristInSekunden: 24);
        var grund = nurRecht ? "recht" : "sitzung";
        Assert.That(await board.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "strom.beendet" && zeile.Text("grund") == grund), Is.True);
    }

    private static string[] OhneDatum(string[] kopfzeilen) =>
        kopfzeilen.Where(kopf => !kopf.StartsWith("date:", StringComparison.OrdinalIgnoreCase)).ToArray();

    [Test]
    public async Task Wenn_drei_Betrachter_verbunden_sind_dann_endet_der_Server_trotzdem_beim_Stopp()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        await board.WennInfoereignisseGelesenWerdenAsync(mi, _ =>
            board.WennInfoereignisseGelesenWerdenAsync(mi, _ =>
                board.WennInfoereignisseGelesenWerdenAsync(mi, async _ =>
                {
                    var uhr = Stopwatch.StartNew();
                    await board.WennDerServerGeordnetBeendetWirdAsync();
                    Assert.That(uhr.Elapsed, Is.LessThan(TimeSpan.FromSeconds(2)));
                })));
        Assert.That(board.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "strom.beendet" && zeile.Text("grund") == "stopp"),
            Is.EqualTo(3));
    }

    [Test]
    public async Task Wenn_zehn_Stroeme_belegt_sind_dann_wird_nur_der_weitere_Strom_desselben_Benutzers_abgewiesen()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        var mi = await board.MiAsync();
        var jb = await board.JbAsync();
        await HalteStroemeAsync(board, mi, 9, async () =>
        {
            await board.WennInfoereignisseGelesenWerdenAsync(mi, async _ =>
            {
                var elfter = await board.WennStromVerweigertWirdAsync(mi);
                AufgabeAnlegen.DannWurdeAbgewiesen(elfter, 503, "strom.zu-viele");
                Assert.That(elfter.Kopfzeilen, Does.Contain("retry-after: 2"));
                await board.WennInfoereignisseGelesenWerdenAsync(jb, _ => Task.CompletedTask);
            });
        });
        Assert.That(await board.HatDerServerStroemeBeendetAsync(11), Is.True, "zehn Ströme von mi und einer von jb");
        await board.WennInfoereignisseGelesenWerdenAsync(mi, _ => Task.CompletedTask);
        Assert.That(await board.HatDerServerStroemeBeendetAsync(12), Is.True, "das Protokoll ist bis zum Ende des wiedergeöffneten Stroms gelesen");
        var boardId = await board.BoardIdAsync(AufgabeAnlegen.Board);
        var wiedergeoeffnet = board.Konsolenprotokoll().Last(zeile => zeile.Ereignis == "strom.geoeffnet");
        Assert.That(wiedergeoeffnet.Zahl("offen"), Is.EqualTo(1), "alle zehn Plätze von mi sind wieder frei");
        var abweisung = board.Konsolenprotokoll().Single(zeile => zeile.Ereignis == "strom.abgewiesen");
        Assert.That(abweisung.Text("grund"), Is.EqualTo("strom.zu-viele"));
        Assert.That(abweisung.Zahl("boardid"), Is.EqualTo(boardId));
        Assert.That(abweisung.Zahl("offen"), Is.EqualTo(10));
        Assert.That(abweisung.Anfrage, Is.Not.Empty);
        Assert.That(abweisung.Roh, Does.Not.Contain(AufgabeAnlegen.Board).IgnoreCase);
    }

    private static Task HalteStroemeAsync(AufgabeAnlegen board, string cookie, int anzahl, Func<Task> pruefe)
    {
        if (anzahl == 0)
        {
            return pruefe();
        }

        return board.WennInfoereignisseGelesenWerdenAsync(cookie, _ => HalteStroemeAsync(board, cookie, anzahl - 1, pruefe));
    }

    private static void AssertWeckruf(string daten, string art, string[] schluessel)
    {
        using var meldung = JsonDocument.Parse(daten);
        var weckruf = meldung.RootElement;
        Assert.That(weckruf.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(schluessel));
        Assert.That(weckruf.GetProperty("art").GetString(), Is.EqualTo(art));
        Assert.That(weckruf.GetProperty("board").GetString(), Is.EqualTo(AufgabeAnlegen.Board));
        Assert.That(weckruf.GetProperty("id").GetInt64(), Is.Positive);
    }
}
