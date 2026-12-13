using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Anwendungen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Boards.Anwendungen;

// B1290 (ADR-0083 Entscheidung 3; Angriffsmatrix I0078 F, G): die Wettläufe mit Haken statt Wartezeit. Der erste Aufruf hält am Haken, nachdem er die Anwendungszeile gesperrt hat und bevor er
// schreibt; der zweite muss warten (sonst sähe er den alten Stand) und liest danach den Stand des ersten.
[TestFixture]
public sealed class AnwendungenWettlaufTests
{
    private static readonly TimeSpan Frist = TimeSpan.FromSeconds(20);

    [Test]
    public async Task Wenn_zwei_Sitzungen_dieselbe_Anwendung_gleichzeitig_binden_dann_gewinnt_die_erste_die_zweite_aendert_nichts_und_es_gibt_eine_Zeile_ein_Ereignis_und_einen_Weckruf()
    {
        await using var welt = await Bindungswelt.WeltAsync();

        var (erster, zweiter, wartete) = await ErsterAmHakenAsync(welt,
            haken => new AnwendungBinden(welt.Zugang, welt.Welt.Uhr, welt.Verteiler) { Haken = haken }.AusfuehrenAsync(welt.Mi, welt.ErlaubtAsync("entwicklung").Result, "kd", default),
            () => welt.BindeAsync("entwicklung", "kd"));

        Assert.That(wartete, Is.True, "die zweite Sitzung wartet auf die Sperre der Anwendungszeile");
        Assert.That(erster, Is.TypeOf<Anwendungsbindungsergebnis.Gebunden>());
        Assert.That(zweiter, Is.TypeOf<Anwendungsbindungsergebnis.Unveraendert>());
        Assert.That(await welt.GebundenAsync(), Is.EqualTo(welt.Kd.ToString()));
        Assert.That((await welt.EreignisseAsync("board.anwendung-gebunden")).Count, Is.EqualTo(1));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_Binden_und_Loesen_derselben_Anwendung_zusammentreffen_dann_gilt_je_Reihenfolge_ein_ganzer_Stand()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        await welt.BindeVonHandAsync(welt.Kd);

        var (geloest, gebunden, wartete) = await ErsterAmHakenAsync(welt,
            haken => new AnwendungLoesen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler) { Haken = haken }.AusfuehrenAsync(welt.Mi, welt.ErlaubtAsync("entwicklung").Result, "kd", default),
            () => welt.BindeAsync("entwicklung", "kd"));

        Assert.That(wartete, Is.True);
        Assert.That(geloest, Is.TypeOf<Anwendungsbindungsergebnis.Geloest>());
        Assert.That(gebunden, Is.TypeOf<Anwendungsbindungsergebnis.Gebunden>(), "Lösen zuerst: das Binden danach schreibt wieder");
        Assert.That(await welt.GebundenAsync(), Is.EqualTo(welt.Kd.ToString()));
    }

    [Test]
    public async Task Wenn_Binden_und_Entfernen_der_Anwendung_zusammentreffen_dann_bleibt_die_Anwendung_und_das_Entfernen_meldet_gebunden_und_nie_zeigt_eine_Bindung_ins_Leere()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        var pflege = new AnwendungsregisterPflegen(new AnwendungRepository(welt.Verbindung), welt.Welt.Uhr, Logger.None);

        var (gebunden, entfernen, wartete) = await ErsterAmHakenAsync(welt,
            haken => new AnwendungBinden(welt.Zugang, welt.Welt.Uhr, welt.Verteiler) { Haken = haken }.AusfuehrenAsync(welt.Mi, welt.ErlaubtAsync("entwicklung").Result, "kd", default),
            () => pflege.EntfernenAsync(welt.Superadmin, "kd"));

        Assert.That(wartete, Is.True, "das Entfernen wartet auf die Sperre der Anwendungszeile");
        Assert.That(gebunden, Is.TypeOf<Anwendungsbindungsergebnis.Gebunden>());
        Assert.That(entfernen.Fehlercode, Is.EqualTo("anwendung.gebunden"));
        Assert.That(await welt.GebundenAsync(), Is.EqualTo(welt.Kd.ToString()));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Anwendung WHERE Id = {welt.Kd};"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_Entfernen_der_Anwendung_zuerst_laeuft_dann_ist_das_Binden_danach_unbekannt_und_es_entsteht_keine_Bindung()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        var pflege = new AnwendungsregisterPflegen(new AnwendungRepository(welt.Verbindung), welt.Welt.Uhr, Logger.None);

        Assert.That((await pflege.EntfernenAsync(welt.Superadmin, "kd")).Fehlercode, Is.Null);
        var danach = await welt.BindeAsync("entwicklung", "kd");

        Assert.That(danach, Is.TypeOf<Anwendungsbindungsergebnis.AnwendungUnbekannt>());
        Assert.That(await welt.GebundenAsync(), Is.EqualTo("keine"));
    }

    [TestCase(8)]
    public async Task Wenn_k_Sitzungen_gleichzeitig_binden_und_loesen_dann_endet_jeder_Lauf_ohne_Verklemmung_in_einem_ganzen_Stand_und_Ereignisse_und_Zeilen_stimmen(int k)
    {
        await using var welt = await Bindungswelt.WeltAsync();

        for (var runde = 0; runde < 5; runde++)
        {
            await Task.WhenAll(Enumerable.Range(0, k).Select(nr => Task.Run(async () =>
            {
                _ = nr % 2 == 0 ? await welt.BindeAsync("entwicklung", "kd") : await welt.LoeseAsync("entwicklung", "kd");
            }))).WaitAsync(Frist);

            var zeilen = await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardAnwendung WHERE BoardId = {welt.Board.Id};");
            var gebunden = (await welt.EreignisseAsync("board.anwendung-gebunden")).Count;
            var geloest = (await welt.EreignisseAsync("board.anwendung-geloest")).Count;
            Assert.That(gebunden - geloest, Is.EqualTo(zeilen), $"Runde {runde}: jede Zeile hat genau ein Ereignis mehr als Lösungen");
        }
    }

    // Der erste Aufruf läuft bis zum Haken und wartet dort; währenddessen startet der zweite. Erst wenn der zweite eine Weile nicht fertig wurde, wird der erste freigegeben.
    private static async Task<(TErster Erster, TZweiter Zweiter, bool Wartete)> ErsterAmHakenAsync<TErster, TZweiter>(
        Bindungswelt welt, Func<Func<string, CancellationToken, Task>, Task<TErster>> erster, Func<Task<TZweiter>> zweiter)
    {
        var amHaken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var ersterLauf = Task.Run(() => erster(async (_, _) =>
        {
            amHaken.TrySetResult();
            await frei.Task;
        }));
        await amHaken.Task.WaitAsync(Frist);
        var zweiterLauf = Task.Run(zweiter);
        var fertigVorFreigabe = await Task.WhenAny(zweiterLauf, Task.Delay(TimeSpan.FromSeconds(1))) == zweiterLauf;
        frei.TrySetResult();
        return (await ersterLauf.WaitAsync(Frist), await zweiterLauf.WaitAsync(Frist), !fertigVorFreigabe);
    }
}
