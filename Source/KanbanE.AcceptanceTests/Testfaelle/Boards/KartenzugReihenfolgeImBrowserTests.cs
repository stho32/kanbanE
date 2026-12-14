using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// Code-Review #301, B3-R (Nacharbeit 2): Die Ketten der Schreibaufträge (Kartenzüge je Board, Merk-Anfragen) fallen nur mit dem Sitzungsende, nie beim gewöhnlichen
// Seitenwechsel. Der Server datiert die Verarbeitung, nicht die Bedienung: überholt ein späterer Auftrag einen früheren, gewinnt der falsche Stand.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class KartenzugReihenfolgeImBrowserTests
{
    private const string Titel = "Login reparieren";
    private const string Abgelaufen = """{"fehler":"anmeldung.erforderlich"}""";

    private static async Task<AufgabeAnlegen> GegebenEinBoardMitZweiSpaltenKartenAsync()
    {
        var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenKarteInSpalteAsync("Zweite", "In Arbeit");
        await board.GegebenKarteInSpalteAsync("Erste", "In Arbeit");
        await board.GegebenKarteInSpalteAsync(Titel, "Zu erledigen");
        return board;
    }

    private static async Task WarteBisAsync(Func<bool> bedingung, string beschreibung)
    {
        for (var versuch = 0; versuch < 100 && !bedingung(); versuch++)
        {
            await Task.Delay(100);
        }

        Assert.That(bedingung(), Is.True, beschreibung);
    }

    // Abnahme-Probe 1: Zug nach Spalte 2 zurückhalten, über die Übersicht zurück ins Board, dieselbe Karte nach Spalte 3 ziehen: der zweite Auftrag wartet auf den ersten.
    [Test]
    public async Task Wenn_der_erste_Zug_beim_Seitenwechsel_noch_aussteht_dann_geht_der_zweite_erst_nach_ihm_hinaus_und_die_Karte_liegt_in_Spalte_3()
    {
        await using var board = await GegebenEinBoardMitZweiSpaltenKartenAsync();
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync();
        var erstesIstDa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var zuege = 0;
        await seite.Seite.RouteAsync("**/bewegen", async route =>
        {
            if (Interlocked.Increment(ref zuege) == 1)
            {
                erstesIstDa.SetResult();
                await frei.Task;
            }

            await route.ContinueAsync();
        });

        try
        {
            await seite.Boardsicht.ZieheAnPlatzZweiAsync(Titel, 0, 1);
            await erstesIstDa.Task.WaitAsync(TimeSpan.FromSeconds(8));
            await seite.Boardsicht.WechsleZurAdresseAsync("#/boards");
            await Expect(seite.Seite.Locator("#boards-seite")).ToBeVisibleAsync();
            await seite.Boardsicht.WechsleZurAdresseAsync("#/board/entwicklung");
            await seite.Boardsicht.ZeigtTitelAsync("Entwicklung");
            await seite.Boardsicht.ZieheDieKarteInDieDritteSpalteAsync(Titel);

            await Task.Delay(1500);
            Assert.That(Volatile.Read(ref zuege), Is.EqualTo(1), "der zweite Zug wartet auf den ersten, auch über den Seitenwechsel");
            frei.TrySetResult();
            await WarteBisAsync(() => Volatile.Read(ref zuege) == 2, "der zweite Zug geht nach dem ersten hinaus");
            await board.WartetBisKartenInSpalteStehenAsync("Erledigt", Titel);
        }
        finally
        {
            frei.TrySetResult();
        }
    }

    // Abnahme-Probe 2: dieselbe Trennung für die Merk-Anfragen (/benutzt): Board A zurückhalten, über die Übersicht Board B öffnen — die Verarbeitung bleibt A vor B.
    [Test]
    public async Task Wenn_die_Merk_Anfrage_fuer_Board_A_beim_Seitenwechsel_noch_aussteht_dann_wird_B_erst_nach_A_verarbeitet()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var zweit = await board.GegebenMiHatBoardAngelegtAsync("Zweitboard");
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await seite.Boardsicht.WechsleZurAdresseAsync("#/boards");
        await Expect(seite.Seite.Locator("#boards-seite")).ToBeVisibleAsync();
        var erstesIstDa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var angekommen = 0;
        var verarbeitet = new List<string>();
        await seite.Seite.RouteAsync("**/api/boards/*/benutzt", async route =>
        {
            var slug = new Uri(route.Request.Url).AbsolutePath.Split('/')[3];
            if (Interlocked.Increment(ref angekommen) == 1)
            {
                erstesIstDa.SetResult();
                await frei.Task;
            }

            lock (verarbeitet)
            {
                verarbeitet.Add(slug);
            }

            await route.ContinueAsync();
        });

        try
        {
            await seite.Boardsicht.WechsleZurAdresseAsync("#/board/entwicklung");
            await erstesIstDa.Task.WaitAsync(TimeSpan.FromSeconds(8));
            await seite.Boardsicht.WechsleZurAdresseAsync("#/boards");
            await Expect(seite.Seite.Locator("#boards-seite")).ToBeVisibleAsync();
            await seite.Boardsicht.WechsleZurAdresseAsync("#/board/" + zweit);
            await seite.Boardsicht.ZeigtTitelAsync("Zweitboard");

            await Task.Delay(1500);
            Assert.That(Volatile.Read(ref angekommen), Is.EqualTo(1), "die Merk-Anfrage für B geht nicht hinaus, solange die für A aussteht");
            frei.TrySetResult();
            await WarteBisAsync(() => { lock (verarbeitet) { return verarbeitet.Count == 2; } }, "beide Merk-Anfragen sind verarbeitet");
            lock (verarbeitet)
            {
                Assert.That(verarbeitet, Is.EqualTo(new[] { "entwicklung", zweit }));
            }
        }
        finally
        {
            frei.TrySetResult();
        }
    }

    // Abnahme-Probe 3 (Gegenkontrolle): endet die Sitzung wirklich (401), gehören die ausstehenden Aufträge der alten Sitzung; das Folgekonto wartet nicht auf sie.
    [Test]
    public async Task Wenn_die_Sitzung_mit_einem_Zug_im_Flug_durch_401_endet_dann_wartet_das_Folgekonto_nicht_auf_den_alten_Zug()
    {
        await using var board = await GegebenEinBoardMitZweiSpaltenKartenAsync();
        await board.GegebenKarteInSpalteAsync("Passwort prüfen", "Zu erledigen");
        await board.GegebenJbHatAufEntwicklungDieStufeAsync(2);
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync();
        var erstesIstDa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var zuege = 0;
        await seite.Seite.RouteAsync("**/bewegen", async route =>
        {
            if (Interlocked.Increment(ref zuege) == 1)
            {
                erstesIstDa.SetResult();
                await frei.Task;
            }

            await route.ContinueAsync();
        });

        try
        {
            await seite.Boardsicht.ZieheAnPlatzZweiAsync(Titel, 0, 1);
            await erstesIstDa.Task.WaitAsync(TimeSpan.FromSeconds(8));
            var ablauf = new Regex("/api/board-uebersicht");
            await seite.Seite.RouteAsync(ablauf, route => route.FulfillAsync(new() { Status = 401, ContentType = "application/json", Body = Abgelaufen }));
            await seite.Boardsicht.WechsleZurAdresseAsync("#/boards");
            await Expect(seite.Seite.Locator("#anmelden")).ToBeVisibleAsync(new() { Timeout = 20000 });
            await seite.Seite.UnrouteAsync(ablauf);

            await seite.MeldeAnAsync("jb", AufgabeAnlegen.PasswortVonJb);
            await seite.Boardsicht.WechsleZurAdresseAsync("#/board/entwicklung");
            await seite.Boardsicht.ZeigtTitelAsync("Entwicklung");
            await seite.Boardsicht.ZieheAnPlatzZweiAsync("Passwort prüfen", 0, 1);

            await WarteBisAsync(() => Volatile.Read(ref zuege) == 2, "der Zug des Folgekontos geht hinaus, ohne auf den alten Zug zu warten");
        }
        finally
        {
            frei.TrySetResult();
        }
    }
}
