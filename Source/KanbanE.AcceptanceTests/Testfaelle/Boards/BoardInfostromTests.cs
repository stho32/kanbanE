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
            AssertWeckruf(await lies(), "info.geaendert");
            var bewegt = await board.WennEinClientBewegtAsync(mi, AufgabeAnlegen.Board, karte, ziel);
            Assert.That(bewegt.Status, Is.EqualTo(200), bewegt.Inhalt);
            AssertWeckruf(await lies(), "aufgabe.bewegt");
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
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennStromVerweigertWirdAsync(null), 401, "anmeldung.erforderlich");
        await board.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        foreach (var abrufstelle in new[] { "same-site", "cross-site" })
        {
            var fremd = await board.WennStromVerweigertWirdAsync(jb, abrufstelle: abrufstelle);
            AufgabeAnlegen.DannWurdeAbgewiesen(fremd, 403, "herkunft.unzulaessig");
        }
    }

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
        await board.WennInfoereignisseGelesenWerdenAsync(mi, _ => Task.CompletedTask);
    }

    private static Task HalteStroemeAsync(AufgabeAnlegen board, string cookie, int anzahl, Func<Task> pruefe)
    {
        if (anzahl == 0)
        {
            return pruefe();
        }

        return board.WennInfoereignisseGelesenWerdenAsync(cookie, _ => HalteStroemeAsync(board, cookie, anzahl - 1, pruefe));
    }

    private static void AssertWeckruf(string daten, string art)
    {
        using var meldung = JsonDocument.Parse(daten);
        var weckruf = meldung.RootElement;
        Assert.That(weckruf.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "id", "art", "board", "zeit" }));
        Assert.That(weckruf.GetProperty("art").GetString(), Is.EqualTo(art));
        Assert.That(weckruf.GetProperty("board").GetString(), Is.EqualTo(AufgabeAnlegen.Board));
        Assert.That(weckruf.GetProperty("id").GetInt64(), Is.Positive);
    }
}
