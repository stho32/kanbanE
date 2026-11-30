using System.Text.Json;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

public enum Bewegungsausgang { Bestaetigt, Bleibt, KeinRecht, Fehlt, SpalteEntfernt, Serverfehler, Netzabbruch, Frist, SitzungFehlt }
public enum Ziehabbruch { Keiner, Escape, Ausserhalb, Pointercancel, Neuladen }
public enum Zieheingabe { Maus, Touch }

internal sealed partial class Boardsicht
{
    public async Task WischeVorDerHaltefristAsync(string titel)
    {
        await seite.SetViewportSizeAsync(360, 550);
        var start = await ErmittleStartAsync(0, titel);
        var sitzung = await seite.Context.NewCDPSessionAsync(seite);
        var sekunde = new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc);
        await seite.Clock.InstallAsync(new() { TimeDate = sekunde });
        await seite.Clock.PauseAtAsync(sekunde.AddMinutes(1));
        try
        {
            await SendeTouchAsync(sitzung, "touchStart", [new { x = start.X, y = start.Y }]);
            await seite.Clock.RunForAsync(300);
            for (var abstand = 15; abstand <= 100; abstand += 15)
            {
                await SendeTouchAsync(sitzung, "touchMove", [new { x = start.X, y = start.Y - abstand }]);
            }

            await SendeTouchAsync(sitzung, "touchEnd", []);
            await seite.Clock.ResumeAsync();
            await seite.WaitForFunctionAsync("() => document.querySelector('.bahn .karten').scrollTop > 15");
            await Assertions.Expect(Bereich.Locator(".zieh-karte")).ToHaveCountAsync(0);
            await Assertions.Expect(Spalten.First.Locator("li.ka").First).ToContainTextAsync(titel);
        }
        finally
        {
            await sitzung.DetachAsync();
        }
    }

    public async Task ZieheAmRechtenRandBisErledigtAsync(string titel)
    {
        await seite.SetViewportSizeAsync(360, 700);
        var start = await ErmittleStartAsync(0, titel);
        var bahnen = await Bereich.Locator(".bahnen").BoundingBoxAsync() ?? throw new InvalidOperationException("Die Bahnen fehlen.");
        var rand = new Zeigerpunkt(bahnen.X + bahnen.Width - 4, start.Y);
        var sitzung = await seite.Context.NewCDPSessionAsync(seite);
        try
        {
            await GreifeUndZieheAsync(start, rand, sitzung);
            await Assertions.Expect(Spalten.Nth(2).Locator(".zieh-einfuegemarke")).ToBeVisibleAsync(new() { Timeout = 8000 });
            await SendeTouchAsync(sitzung, "touchEnd", []);
            await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync($"„{titel}“ liegt jetzt in „Erledigt“ an Platz 1.");
            await ZeigtKartenAsync(2, titel);
        }
        finally
        {
            await sitzung.DetachAsync();
        }
    }

    public async Task ZieheAmUnterenRandBisAnsEndeAsync(string titel)
    {
        await seite.SetViewportSizeAsync(1120, 700);
        var start = await ErmittleStartAsync(0, titel);
        var liste = await Spalten.First.Locator(".karten").BoundingBoxAsync() ?? throw new InvalidOperationException("Die Kartenliste fehlt.");
        var rand = new Zeigerpunkt(start.X, liste.Y + liste.Height - 4);
        await GreifeUndZieheAsync(start, rand, null);
        await seite.WaitForFunctionAsync("""
            () => {
              const liste = document.querySelector('.bahn .karten');
              return liste.scrollTop > 0 && liste.scrollTop + liste.clientHeight >= liste.scrollHeight - 2;
            }
            """);
        await seite.Mouse.UpAsync();
        await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync($"„{titel}“ liegt jetzt in „Zu erledigen“ an Platz 50.");
        await Assertions.Expect(Spalten.First.Locator("li.ka").Last).ToContainTextAsync(titel);
    }

    public async Task ZieheZweimalVorDerErstenAntwortAsync(string titel)
    {
        var ersterZugIstDa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var ersterZugDarfWeiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var zuege = 0;
        await seite.RouteAsync("**/bewegen", async route =>
        {
            if (Interlocked.Increment(ref zuege) == 1)
            {
                ersterZugIstDa.SetResult();
                await ersterZugDarfWeiter.Task;
            }

            await route.ContinueAsync();
        });

        try
        {
            await ZieheAnPlatzZweiAsync(titel, 0, 1);
            await ersterZugIstDa.Task.WaitAsync(TimeSpan.FromSeconds(8));
            var start = await ErmittleStartAsync(1, titel);
            var dritteSpalte = await Spalten.Nth(2).Locator(".karten").BoundingBoxAsync()
                ?? throw new InvalidOperationException("Die Zielspalte fehlt.");
            var ziel = new Zeigerpunkt(dritteSpalte.X + dritteSpalte.Width / 2, dritteSpalte.Y + 55);
            await GreifeUndZieheAsync(start, ziel, null);
            await seite.Mouse.UpAsync();
            await ZeigtKartenAsync(2, titel);
            Assert.That(Volatile.Read(ref zuege), Is.EqualTo(1), "der zweite Zug wird erst nach dem ersten gesendet");
            ersterZugDarfWeiter.TrySetResult();
            await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync($"„{titel}“ liegt jetzt in „Erledigt“ an Platz 1.");
            Assert.That(Volatile.Read(ref zuege), Is.EqualTo(2));
            await ZeigtKartenAsync(2, titel);
        }
        finally
        {
            ersterZugDarfWeiter.TrySetResult();
        }
    }

    public async Task PruefeZugAsync(Bewegungsausgang ausgang, Ziehabbruch abbruch, Zieheingabe eingabe, string titel, int spalte)
    {
        if (eingabe == Zieheingabe.Touch)
        {
            await seite.SetViewportSizeAsync(360, 700);
        }

        var standVorher = ausgang == Bewegungsausgang.Bleibt;
        var von = 0;
        if (standVorher)
        {
            von = 1;
        }
        var start = await ErmittleStartAsync(von, titel);
        var ziel = await ErmittlePlatzZweiAsync(standVorher);
        var post = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var antwortFreigegeben = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var postanzahl = 0;
        var lesungen = 0;
        seite.Request += (_, anfrage) =>
        {
            if (anfrage.Method == "GET" && anfrage.Url.Contains("/karten?limit=50", StringComparison.Ordinal))
            {
                Interlocked.Increment(ref lesungen);
            }
        };
        await seite.RouteAsync("**/bewegen", async route =>
        {
            Interlocked.Increment(ref postanzahl);
            post.TrySetResult(route.Request.PostData ?? string.Empty);
            await antwortFreigegeben.Task;
            await BeantworteBewegungAsync(route, ausgang);
        });

        ICDPSession? sitzung = null;
        if (eingabe == Zieheingabe.Touch)
        {
            sitzung = await seite.Context.NewCDPSessionAsync(seite);
        }

        try
        {
            var uhrbeginn = new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc);
            var pruefeFrist = ausgang == Bewegungsausgang.Frist && abbruch == Ziehabbruch.Keiner;
            if (pruefeFrist)
            {
                await seite.Clock.InstallAsync(new() { TimeDate = uhrbeginn });
            }

            await GreifeUndZieheAsync(start, ziel, sitzung);
            if (pruefeFrist)
            {
                await seite.Clock.PauseAtAsync(uhrbeginn.AddMinutes(1));
            }

            await BeendeZeigergesteAsync(ziel, abbruch, sitzung);
            if (abbruch != Ziehabbruch.Keiner)
            {
                await PruefeAbbruchAsync(abbruch, von, titel);
                Assert.That(Volatile.Read(ref postanzahl), Is.Zero);
                return;
            }

            var rumpf = await post.Task.WaitAsync(TimeSpan.FromSeconds(8));
            using var dokument = JsonDocument.Parse(rumpf);
            Assert.That(dokument.RootElement.GetProperty("index").GetInt32(), Is.EqualTo(1));
            Assert.That(dokument.RootElement.GetProperty("spalte").GetInt32(), Is.EqualTo(spalte));
            await ZeigtKartenAsync(1, "Anmeldung prüfen", titel, "Bericht schreiben", "Server warten");

            if (ausgang == Bewegungsausgang.Frist)
            {
                await seite.Clock.RunForAsync(14999);
                await Assertions.Expect(Bereich.Locator("#board-bewegungsfehler")).ToBeHiddenAsync();
                await seite.Clock.RunForAsync(1);
                await seite.Clock.ResumeAsync();
            }
            else
            {
                antwortFreigegeben.TrySetResult();
            }

            await PruefeAusgangAsync(ausgang, titel);
            Assert.That(Volatile.Read(ref postanzahl), Is.EqualTo(1));
            var mitLesung = ausgang is Bewegungsausgang.Bestaetigt or Bewegungsausgang.Bleibt or Bewegungsausgang.Netzabbruch or Bewegungsausgang.Frist;
            if (mitLesung)
            {
                var sollLesungen = 2;
                if (standVorher)
                {
                    sollLesungen = 1;
                }
                await WarteAufLesungenAsync(sollLesungen, () => Volatile.Read(ref lesungen));
            }
            else
            {
                Assert.That(Volatile.Read(ref lesungen), Is.Zero);
            }
        }
        finally
        {
            antwortFreigegeben.TrySetResult();
            if (sitzung is not null)
            {
                await sitzung.DetachAsync();
            }
        }
    }

    private async Task<Zeigerpunkt> ErmittleStartAsync(int spalte, string titel)
    {
        var karte = Spalten.Nth(spalte).Locator("li.ka").Filter(new() { HasText = titel });
        var rect = await karte.BoundingBoxAsync() ?? throw new InvalidOperationException("Die Testkarte fehlt.");
        var bahnen = await Bereich.Locator(".bahnen").BoundingBoxAsync() ?? throw new InvalidOperationException("Die Bahnen fehlen.");
        return new(Math.Min(rect.X + rect.Width / 2, bahnen.X + bahnen.Width - 52), rect.Y + rect.Height / 2);
    }

    private async Task<Zeigerpunkt> ErmittlePlatzZweiAsync(bool standVorher)
    {
        var karten = Spalten.Nth(1).Locator("li.ka");
        var erste = await karten.Nth(0).BoundingBoxAsync() ?? throw new InvalidOperationException("Die erste Karte fehlt.");
        var index = 1;
        if (standVorher)
        {
            index = 2;
        }
        var zweite = await karten.Nth(index).BoundingBoxAsync() ?? throw new InvalidOperationException("Die zweite Karte fehlt.");
        var bahnen = await Bereich.Locator(".bahnen").BoundingBoxAsync() ?? throw new InvalidOperationException("Die Bahnen fehlen.");
        return new(Math.Min(erste.X + erste.Width / 2, bahnen.X + bahnen.Width - 52), (erste.Y + erste.Height + zweite.Y) / 2);
    }

    private async Task GreifeUndZieheAsync(Zeigerpunkt start, Zeigerpunkt ziel, ICDPSession? sitzung)
    {
        if (sitzung is null)
        {
            await seite.Mouse.MoveAsync(start.X, start.Y);
            await seite.Mouse.DownAsync();
            await seite.Mouse.MoveAsync(start.X + 6, start.Y);
            await seite.Mouse.MoveAsync(ziel.X, ziel.Y);
        }
        else
        {
            await SendeTouchAsync(sitzung, "touchStart", [new { x = start.X, y = start.Y }]);
            await Assertions.Expect(Bereich.Locator(".zieh-karte")).ToHaveCountAsync(1);
            await SendeTouchAsync(sitzung, "touchMove", [new { x = start.X, y = start.Y + 12 }]);
            await SendeTouchAsync(sitzung, "touchMove", [new { x = ziel.X, y = ziel.Y }]);
        }

        await Assertions.Expect(Bereich.Locator(".zieh-einfuegemarke")).ToHaveCountAsync(1);
    }

    private async Task BeendeZeigergesteAsync(Zeigerpunkt ziel, Ziehabbruch abbruch, ICDPSession? sitzung)
    {
        if (abbruch == Ziehabbruch.Neuladen)
        {
            await seite.ReloadAsync();
            return;
        }

        if (abbruch == Ziehabbruch.Escape)
        {
            await seite.Keyboard.PressAsync("Escape");
        }

        if (sitzung is not null)
        {
            if (abbruch == Ziehabbruch.Ausserhalb)
            {
                await SendeTouchAsync(sitzung, "touchMove", [new { x = ziel.X, y = 10 }]);
            }

            var art = "touchEnd";
            if (abbruch == Ziehabbruch.Pointercancel)
            {
                art = "touchCancel";
            }
            await SendeTouchAsync(sitzung, art, []);
            return;
        }

        if (abbruch == Ziehabbruch.Ausserhalb)
        {
            await seite.Mouse.MoveAsync(ziel.X, 10);
        }
        if (abbruch == Ziehabbruch.Pointercancel)
        {
            await Bereich.Locator(".bahnen").DispatchEventAsync("pointercancel", new { pointerId = 1 });
        }

        await seite.Mouse.UpAsync();
    }

    private async Task PruefeAbbruchAsync(Ziehabbruch abbruch, int von, string titel)
    {
        await IstImZustandAsync("board");
        await Assertions.Expect(Bereich.Locator(".zieh-karte, .zieh-einfuegemarke")).ToHaveCountAsync(0);
        await Assertions.Expect(Spalten.Nth(von).GetByText(titel, new() { Exact = true })).ToBeVisibleAsync();
        if (abbruch != Ziehabbruch.Neuladen)
        {
            await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync("Bewegen abgebrochen.");
        }
    }

    private async Task PruefeAusgangAsync(Bewegungsausgang ausgang, string titel)
    {
        var ansage = seite.Locator("#board-ansage");
        var fehler = Bereich.Locator("#board-bewegungsfehler");
        if (ausgang == Bewegungsausgang.SitzungFehlt)
        {
            await Assertions.Expect(seite.Locator("#anmelden")).ToBeVisibleAsync();
            return;
        }

        if (ausgang is Bewegungsausgang.Bestaetigt or Bewegungsausgang.Bleibt)
        {
            var verb = "bleibt";
            if (ausgang == Bewegungsausgang.Bestaetigt)
            {
                verb = "liegt jetzt";
            }
            await Assertions.Expect(ansage).ToHaveTextAsync($"„{titel}“ {verb} in „In Arbeit“ an Platz 2.");
            await Assertions.Expect(ansage.Locator("b")).ToHaveCountAsync(0);
            await Assertions.Expect(fehler).ToBeHiddenAsync();
            return;
        }

        var erwartet = ausgang switch
        {
            Bewegungsausgang.KeinRecht => "Du darfst auf diesem Board keine Karten bewegen.",
            Bewegungsausgang.Fehlt => "Diese Karte gibt es auf dem Board nicht mehr.",
            Bewegungsausgang.SpalteEntfernt => "Diese Spalte gibt es nicht mehr.",
            Bewegungsausgang.Serverfehler => "Die Karte konnte nicht bewegt werden.",
            Bewegungsausgang.Netzabbruch or Bewegungsausgang.Frist => "Die Bewegung konnte nicht bestätigt werden.",
            _ => throw new ArgumentOutOfRangeException(nameof(ausgang))
        };
        await Assertions.Expect(fehler).ToHaveTextAsync(erwartet);
        await Assertions.Expect(ansage).ToContainTextAsync(erwartet);
        await ZeigtKartenAsync(0, titel);
        await ZeigtKartenAsync(1, "Anmeldung prüfen", "Bericht schreiben", "Server warten");
        await Assertions.Expect(Spalten.First.GetByRole(AriaRole.List)).ToBeFocusedAsync();
    }

    private static async Task BeantworteBewegungAsync(IRoute route, Bewegungsausgang ausgang)
    {
        if (ausgang is Bewegungsausgang.Bestaetigt or Bewegungsausgang.Bleibt)
        {
            await route.ContinueAsync();
            return;
        }

        if (ausgang is Bewegungsausgang.Netzabbruch or Bewegungsausgang.Frist)
        {
            await route.AbortAsync();
            return;
        }

        var (status, grund) = ausgang switch
        {
            Bewegungsausgang.KeinRecht => (403, "recht.fehlt"),
            Bewegungsausgang.Fehlt => (404, "aufgabe.nicht-gefunden"),
            Bewegungsausgang.SpalteEntfernt => (400, "spalte.ungueltig"),
            Bewegungsausgang.Serverfehler => (500, "bewegung.fehlgeschlagen"),
            Bewegungsausgang.SitzungFehlt => (401, "anmeldung.erforderlich"),
            _ => throw new ArgumentOutOfRangeException(nameof(ausgang))
        };
        await route.FulfillAsync(new() { Status = status, Json = new { fehler = grund } });
    }

    private static async Task WarteAufLesungenAsync(int erwartet, Func<int> liesAnzahl)
    {
        using var beschraenkt = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var uhr = new PeriodicTimer(TimeSpan.FromMilliseconds(30));
        while (liesAnzahl() < erwartet && await uhr.WaitForNextTickAsync(beschraenkt.Token))
        {
        }

        Assert.That(liesAnzahl(), Is.EqualTo(erwartet));
    }

    private sealed record Zeigerpunkt(float X, float Y);
}
