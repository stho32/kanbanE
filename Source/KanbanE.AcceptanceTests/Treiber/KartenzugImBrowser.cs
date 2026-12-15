using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

public enum Bewegungsausgang { Bestaetigt, Bleibt, KeinRecht, Fehlt, SpalteEntfernt, Serverfehler, Netzabbruch, Frist, SitzungFehlt }
public enum Ziehabbruch { Keiner, Escape, Ausserhalb, Pointercancel, Neuladen }
public enum Zieheingabe { Maus, Touch }
public enum Erstantwort { Bestaetigt, Serverfehler }
public enum Zugstand { ImZug, VorDemZug }
public enum Zugziel { InArbeit, Erledigt }
public enum Fehlerantwort { NichtGefunden, Serverfehler }
public enum Haltepunkt { LueckeInDerZielspalte, EndeDerQuellspalte }
public enum Zugende { Ablegen, Abbrechen }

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

    public async Task ZieheAmRechtenRandBisErledigtAsync(string titel, int breite = 360, int zielspalte = 2)
    {
        await seite.SetViewportSizeAsync(breite, 700);
        var start = await ErmittleStartAsync(0, titel);
        var bahnen = await Bereich.Locator(".bahnen").BoundingBoxAsync() ?? throw new InvalidOperationException("Die Bahnen fehlen.");
        var rand = new Zeigerpunkt(bahnen.X + bahnen.Width - 4, start.Y);
        await BeobachteRandbildlaufAsync();
        var sitzung = await seite.Context.NewCDPSessionAsync(seite);
        try
        {
            await GreifeUndZieheAsync(start, rand, sitzung);
            await Assertions.Expect(Bereich.Locator(".bahnen")).ToHaveCSSAsync("scroll-snap-type", "none");
            await Assertions.Expect(Spalten.Nth(zielspalte).Locator(".zieh-einfuegemarke")).ToBeVisibleAsync(new() { Timeout = 8000 });
            await Assertions.Expect(seite.Locator("#spalten-waehler [aria-haspopup=menu]")).ToHaveAccessibleNameAsync(
                new System.Text.RegularExpressions.Regex("^Erledigt, "));
            await Assertions.Expect(seite.Locator("#spalten-waehler [role=status]")).ToBeEmptyAsync();
            await PruefeStetigenRandbildlaufAsync(zielspalte);
            await SendeTouchAsync(sitzung, "touchEnd", []);
            await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync($"„{titel}“ liegt jetzt in „Erledigt“ an Platz 1.");
            await ZeigtKartenAsync(zielspalte, titel);
            await Assertions.Expect(Bereich.Locator(".bahnen")).ToHaveCSSAsync("scroll-snap-type", "x mandatory");
        }
        finally
        {
            await sitzung.DetachAsync();
        }
    }

    private Task BeobachteRandbildlaufAsync() => Bereich.Locator(".bahnen").EvaluateAsync("""
        reihe => {
            window.randbildlauf = [0];
            reihe.addEventListener("scroll", () => window.randbildlauf.push(reihe.scrollLeft / reihe.clientWidth));
        }
        """);

    private async Task PruefeStetigenRandbildlaufAsync(int zielspalte)
    {
        await seite.WaitForFunctionAsync("""
            ziel => {
                const reihe = document.getElementById("bahnen");
                return reihe.scrollLeft / reihe.clientWidth >= ziel - 0.25;
            }
            """, zielspalte, new() { Timeout = 8000 });
        var werte = await seite.EvaluateAsync<double[]>("() => window.randbildlauf");
        var schritte = werte.Zip(werte.Skip(1), (vorher, nachher) => nachher - vorher);
        Assert.That(schritte, Is.All.InRange(0d, 0.99d));
        var durchfahreneSpalten = werte.Select(wert => (int)Math.Round(wert)).Distinct().ToArray();
        Assert.That(durchfahreneSpalten, Is.EqualTo(Enumerable.Range(0, zielspalte + 1)));
        TestContext.Out.WriteLine($"Randbildlauf: {werte.Length} Messpunkte, Spalten {string.Join(", ", durchfahreneSpalten)}");
    }

    public async Task BrichZugInBenachbarterSpalteAbAsync(string titel, bool mitEscape)
    {
        var start = await ErmittleStartAsync(0, titel);
        var bahnen = await Bereich.Locator(".bahnen").BoundingBoxAsync();
        Assert.That(bahnen, Is.Not.Null);
        var zuege = 0;
        const string bewegungsweg = "**/api/boards/entwicklung/bewegen";
        await seite.RouteAsync(bewegungsweg, async route =>
        {
            Interlocked.Increment(ref zuege);
            await route.ContinueAsync();
        });
        var sitzung = await seite.Context.NewCDPSessionAsync(seite);
        try
        {
            var rand = new Zeigerpunkt(bahnen!.X + bahnen.Width - 4, start.Y);
            await GreifeUndZieheAsync(start, rand, sitzung);
            await Assertions.Expect(Spalten.Nth(1).Locator(".zieh-einfuegemarke")).ToBeVisibleAsync();
            if (mitEscape)
            {
                await seite.Keyboard.PressAsync("Escape");
                await SendeTouchAsync(sitzung, "touchEnd", []);
            }
            else
            {
                await SendeTouchAsync(sitzung, "touchCancel", []);
            }
            await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync("Bewegen abgebrochen.");
            await Assertions.Expect(Bereich.Locator(".bahnen")).ToHaveCSSAsync("scroll-snap-type", "x mandatory");
            await ZeigtKartenAsync(0, titel);
            Assert.That(Volatile.Read(ref zuege), Is.Zero);
        }
        finally
        {
            await sitzung.DetachAsync();
            await seite.UnrouteAsync(bewegungsweg);
        }
    }

    public async Task BeiGegriffenerKarteAsync(int spalte, string titel, Func<Task> pruefe)
    {
        var start = await ErmittleStartAsync(spalte, titel);
        var sitzung = await seite.Context.NewCDPSessionAsync(seite);
        try
        {
            await SendeTouchAsync(sitzung, "touchStart", [new { x = start.X, y = start.Y }]);
            await Assertions.Expect(Bereich.Locator(".zieh-karte")).ToHaveCountAsync(1);
            await pruefe();
        }
        finally
        {
            await SendeTouchAsync(sitzung, "touchCancel", []);
            await sitzung.DetachAsync();
        }
        await Assertions.Expect(Bereich.Locator(".zieh-karte")).ToHaveCountAsync(0);
    }

    public async Task LegeTouchkarteInArbeitAbAsync(string titel, bool anAlteStelle)
    {
        var start = await ErmittleStartAsync(1, titel);
        var nachbarkarte = await ErmittleStartAsync(1, "Nachbarkarte");
        var ziel = start;
        if (!anAlteStelle) ziel = new(start.X, nachbarkarte.Y + 8);
        var postanzahl = 0;
        const string bewegungsweg = "**/api/boards/entwicklung/bewegen";
        await seite.RouteAsync(bewegungsweg, async route =>
        {
            Interlocked.Increment(ref postanzahl);
            await route.ContinueAsync();
        });
        var sitzung = await seite.Context.NewCDPSessionAsync(seite);
        try
        {
            await GreifeUndZieheAsync(start, ziel, sitzung);
            await SendeTouchAsync(sitzung, "touchEnd", []);
            if (anAlteStelle)
            {
                await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync("Bewegen abgebrochen.");
                await ZeigtKartenAsync(1, titel, "Nachbarkarte");
                Assert.That(Volatile.Read(ref postanzahl), Is.Zero);
            }
            else
            {
                await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync($"„{titel}“ liegt jetzt in „In Arbeit“ an Platz 2.");
                await ZeigtKartenAsync(1, "Nachbarkarte", titel);
                Assert.That(Volatile.Read(ref postanzahl), Is.EqualTo(1));
            }
        }
        finally
        {
            await sitzung.DetachAsync();
            await seite.UnrouteAsync(bewegungsweg);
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

    // Der Zug in die dritte Spalte aus der Spalte, in der die Karte gerade liegt (Maus); die Karte darf nach einem Seitenwechsel an ihrem Serverstand stehen.
    public async Task ZieheDieKarteInDieDritteSpalteAsync(string titel)
    {
        var von = 0;
        while (von < 2 && await Spalten.Nth(von).Locator("li.ka").Filter(new() { HasText = titel }).CountAsync() == 0)
        {
            von++;
        }

        var start = await ErmittleStartAsync(von, titel);
        var dritteSpalte = await Spalten.Nth(2).Locator(".karten").BoundingBoxAsync()
            ?? throw new InvalidOperationException("Die Zielspalte fehlt.");
        await GreifeUndZieheAsync(start, new Zeigerpunkt(dritteSpalte.X + dritteSpalte.Width / 2, dritteSpalte.Y + 55), null);
        await seite.Mouse.UpAsync();
    }

    public async Task ZieheZweiKartenUeberDieErsteAntwortAsync(Erstantwort erstantwort, Zieheingabe eingabe, Zugstand stand,
        Zugziel ziel, string erste, string zweite)
    {
        var istTouch = eingabe == Zieheingabe.Touch;
        if (istTouch)
        {
            await ZeigeZweiBahnenBeiTouchAsync();
        }

        var ersterPostIstDa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var ersteAntwortDarfWeiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var posts = 0;
        var quelle = await KartenpfadAsync(0);
        var erstesZiel = await KartenpfadAsync(1);
        var lesungen = BeobachteKartenlesungen();
        await seite.RouteAsync("**/bewegen", async route =>
        {
            if (Interlocked.Increment(ref posts) > 1)
            {
                await route.ContinueAsync();
                return;
            }

            ersterPostIstDa.SetResult();
            await ersteAntwortDarfWeiter.Task;
            if (erstantwort == Erstantwort.Serverfehler)
            {
                await route.FulfillAsync(new() { Status = 500, Json = new { fehler = "bewegung.fehlgeschlagen" } });
                return;
            }

            await route.ContinueAsync();
        });

        ICDPSession? sitzung = null;
        if (istTouch)
        {
            sitzung = await seite.Context.NewCDPSessionAsync(seite);
        }

        try
        {
            await GreifeUndZieheAsync(await ErmittleStartAsync(0, erste), await ErmittlePlatzZweiAsync(false), sitzung);
            await LasseLosAsync(sitzung);
            await ersterPostIstDa.Task.WaitAsync(TimeSpan.FromSeconds(8));

            var start = await ErmittleStartAsync(0, zweite);
            var zielpunkt = await ErmittleZielpunktAsync(ziel);
            await BeginneZweiteGesteAsync(stand, start, zielpunkt, sitzung);

            var erstePostAntwort = seite.WaitForResponseAsync(antwort => antwort.Url.EndsWith("/bewegen", StringComparison.Ordinal));
            ersteAntwortDarfWeiter.SetResult();
            await erstePostAntwort;
            if (erstantwort == Erstantwort.Bestaetigt)
            {
                await WarteAufLesungenAsync(lesungen, quelle, erstesZiel);
            }

            await WarteBisDieSeiteDenAusgangVerarbeitetHatAsync();
            if (stand == Zugstand.ImZug)
            {
                await Assertions.Expect(Bereich.Locator(".zieh-karte")).ToHaveCountAsync(1);
                await Assertions.Expect(Bereich.Locator(".ka-gezogen")).ToHaveCountAsync(1);
                await Assertions.Expect(seite.Locator("#board-ansage")).Not.ToHaveTextAsync("Bewegen abgebrochen.");
                if (erstantwort == Erstantwort.Bestaetigt)
                {
                    // Nur die Fehlermeldung schiebt das Bild; ohne sie steht der Zeiger noch über der Stelle, und die Marke bleibt.
                    await Assertions.Expect(Bereich.Locator(".zieh-einfuegemarke")).ToHaveCountAsync(1);
                }
            }

            zielpunkt = await ErmittleZielpunktAsync(ziel);
            await SetzeZweiteGesteFortAsync(stand, start, zielpunkt, sitzung);
            await LasseLosAsync(sitzung);
            var spalte = "In Arbeit";
            if (ziel == Zugziel.Erledigt)
            {
                spalte = "Erledigt";
            }

            await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync($"„{zweite}“ liegt jetzt in „{spalte}“ an Platz 1.");
            Assert.That(Volatile.Read(ref posts), Is.EqualTo(2), "beide Züge gehen hinaus");
        }
        finally
        {
            ersteAntwortDarfWeiter.TrySetResult();
            if (sitzung is not null)
            {
                await sitzung.DetachAsync();
            }
        }
    }

    // Der Zeiger bleibt, wo er war: Der Ablagepunkt wird vor der Fehlerantwort ermittelt und danach nicht neu gemessen.
    // Touch zielt auf die sichtbare Nachbarspalte, Maus auf „Erledigt“.
    public async Task ZieheWaehrendDerFehlerantwortOhneNeuMessungAsync(Fehlerantwort antwort, Zieheingabe eingabe, Haltepunkt haltepunkt,
        Zugende ende, string erste, string zweite)
    {
        var istTouch = eingabe == Zieheingabe.Touch;
        if (istTouch)
        {
            await ZeigeZweiBahnenBeiTouchAsync();
        }

        var zielspalte = 2;
        var zielname = "Erledigt";
        if (istTouch)
        {
            zielspalte = 1;
            zielname = "In Arbeit";
        }

        var status = 500;
        var grund = "bewegung.fehlgeschlagen";
        var meldung = "Die Karte konnte nicht bewegt werden.";
        if (antwort == Fehlerantwort.NichtGefunden)
        {
            status = 404;
            grund = "aufgabe.nicht-gefunden";
            meldung = "Diese Karte gibt es auf dem Board nicht mehr.";
        }

        var ersterPostIstDa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var ersteAntwortDarfWeiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var zweiterRumpf = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var posts = 0;
        await seite.RouteAsync("**/bewegen", async route =>
        {
            if (Interlocked.Increment(ref posts) > 1)
            {
                zweiterRumpf.TrySetResult(route.Request.PostData ?? string.Empty);
                await route.ContinueAsync();
                return;
            }

            ersterPostIstDa.SetResult();
            await ersteAntwortDarfWeiter.Task;
            await route.FulfillAsync(new() { Status = status, Json = new { fehler = grund } });
        });

        ICDPSession? sitzung = null;
        if (istTouch)
        {
            sitzung = await seite.Context.NewCDPSessionAsync(seite);
        }

        try
        {
            var bahnen = await Bereich.Locator(".bahnen").BoundingBoxAsync() ?? throw new InvalidOperationException("Die Bahnen fehlen.");
            var inArbeit = await ErmittleKartenAsync(1);
            var ablage = new Zeigerpunkt(Math.Min(inArbeit[0].X + inArbeit[0].Width / 2, bahnen.X + bahnen.Width - 52), inArbeit[^1].Y + inArbeit[^1].Height + 20);
            await GreifeUndZieheAsync(await ErmittleStartAsync(0, erste), ablage, sitzung);
            await LasseLosAsync(sitzung);
            await ersterPostIstDa.Task.WaitAsync(TimeSpan.FromSeconds(8));

            var start = await ErmittleStartAsync(0, zweite);
            Zeigerpunkt halt;
            if (haltepunkt == Haltepunkt.LueckeInDerZielspalte)
            {
                var ziel = await ErmittleKartenAsync(zielspalte);
                halt = new(Math.Min(ziel[0].X + ziel[0].Width / 2, bahnen.X + bahnen.Width - 52), (ziel[0].Y + ziel[0].Height + ziel[1].Y) / 2);
            }
            else
            {
                var quelle = await Spalten.Nth(0).Locator("li.ka").Filter(new() { HasText = zweite }).BoundingBoxAsync()
                    ?? throw new InvalidOperationException("Die gegriffene Karte fehlt.");
                halt = new(start.X, quelle.Y + quelle.Height + 120);
            }

            await GreifeUndZieheAsync(start, halt, sitzung);
            var ansage = seite.Locator("#board-ansage");
            await Assertions.Expect(ansage).ToContainTextAsync("Einfügestelle: ");
            var bahnenVorher = await Bereich.Locator(".bahnen").BoundingBoxAsync() ?? throw new InvalidOperationException("Die Bahnen fehlen.");

            var antwortDerErsten = seite.WaitForResponseAsync(a => a.Url.EndsWith("/bewegen", StringComparison.Ordinal));
            ersteAntwortDarfWeiter.SetResult();
            await antwortDerErsten;
            await ZeigtKartenAsync(0, zweite, erste);
            await WarteBisDieSeiteDenAusgangVerarbeitetHatAsync();
            var bahnenNachher = await Bereich.Locator(".bahnen").BoundingBoxAsync() ?? throw new InvalidOperationException("Die Bahnen fehlen.");
            Assert.That(bahnenNachher.Y, Is.EqualTo(bahnenVorher.Y).Within(0.5),
                "die Fehlermeldung verschiebt die Ablageziele nicht unter dem gehaltenen Zeiger");
            Assert.That(bahnenNachher.Height, Is.EqualTo(bahnenVorher.Height).Within(0.5));

            if (ende == Zugende.Abbrechen)
            {
                await BrichGesteAbAsync(sitzung);
                await Assertions.Expect(Bereich.Locator("#board-bewegungsfehler")).ToHaveTextAsync(meldung);
                await Assertions.Expect(Bereich.Locator("#board-bewegungsfehler")).ToBeVisibleAsync();
                Assert.That(Volatile.Read(ref posts), Is.EqualTo(1), "der abgebrochene Zug geht nicht hinaus");
                return;
            }

            await LasseLosAsync(sitzung);
            using var dokument = JsonDocument.Parse(await zweiterRumpf.Task.WaitAsync(TimeSpan.FromSeconds(8)));
            Assert.That(dokument.RootElement.GetProperty("index").GetInt32(), Is.EqualTo(1), "der Zug trifft die Stelle, über der der Zeiger gehalten wurde");
            var spalte = "Zu erledigen";
            if (haltepunkt == Haltepunkt.LueckeInDerZielspalte)
            {
                spalte = zielname;
            }

            await Assertions.Expect(ansage).ToHaveTextAsync($"„{zweite}“ liegt jetzt in „{spalte}“ an Platz 2.");
        }
        finally
        {
            ersteAntwortDarfWeiter.TrySetResult();
            if (sitzung is not null)
            {
                await sitzung.DetachAsync();
            }
        }
    }

    private async Task<IReadOnlyList<LocatorBoundingBoxResult>> ErmittleKartenAsync(int spalte)
    {
        var karten = Spalten.Nth(spalte).Locator("li.ka");
        var anzahl = await karten.CountAsync();
        var rechtecke = new List<LocatorBoundingBoxResult>();
        for (var i = 0; i < anzahl; i++)
        {
            rechtecke.Add(await karten.Nth(i).BoundingBoxAsync() ?? throw new InvalidOperationException("Eine Karte ist nicht sichtbar."));
        }

        return rechtecke;
    }

    // Der Zug ist unterwegs (der Server hat die Anfrage, die Antwort steht aus), und die Seite lädt neu: Der Zug darf nicht mit der Seite sterben.
    public async Task LegeAbUndLadeNeuWaehrendDieAntwortAussteht(string titel)
    {
        var anfrageIstDa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var antwortDarfWeiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await seite.RouteAsync("**/bewegen", async route =>
        {
            anfrageIstDa.TrySetResult();
            await antwortDarfWeiter.Task;
            try
            {
                await route.ContinueAsync();
            }
            catch (PlaywrightException)
            {
                // Die Seite hat die Anfrage mit dem Neuladen abgebrochen: Es gibt nichts mehr weiterzuleiten.
            }
        });

        try
        {
            await ZieheAnPlatzZweiAsync(titel, 0, 1);
            await anfrageIstDa.Task.WaitAsync(TimeSpan.FromSeconds(8));
            await seite.ReloadAsync();
        }
        finally
        {
            antwortDarfWeiter.TrySetResult();
        }
    }

    private async Task BeginneZweiteGesteAsync(Zugstand stand, Zeigerpunkt start, Zeigerpunkt ziel, ICDPSession? sitzung)
    {
        if (stand == Zugstand.ImZug)
        {
            await GreifeUndZieheAsync(start, ziel, sitzung);
            return;
        }

        if (sitzung is null)
        {
            await seite.Mouse.MoveAsync(start.X, start.Y);
            await seite.Mouse.DownAsync();
            await seite.Mouse.MoveAsync(start.X + 3, start.Y);
            await Assertions.Expect(Bereich.Locator(".zieh-karte")).ToHaveCountAsync(0);
            return;
        }

        var beginn = new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc);
        await seite.Clock.InstallAsync(new() { TimeDate = beginn });
        await seite.Clock.PauseAtAsync(beginn.AddMinutes(1));
        await SendeTouchAsync(sitzung, "touchStart", [new { x = start.X, y = start.Y }]);
    }

    private async Task SetzeZweiteGesteFortAsync(Zugstand stand, Zeigerpunkt start, Zeigerpunkt ziel, ICDPSession? sitzung)
    {
        if (sitzung is null)
        {
            if (stand == Zugstand.VorDemZug)
            {
                await seite.Mouse.MoveAsync(start.X + 6, start.Y);
            }

            await seite.Mouse.MoveAsync(ziel.X, ziel.Y);
        }
        else
        {
            if (stand == Zugstand.ImZug)
            {
                await SendeTouchAsync(sitzung, "touchMove", [new { x = ziel.X, y = ziel.Y }]);
                await Assertions.Expect(Bereich.Locator(".zieh-einfuegemarke")).ToHaveCountAsync(1);
                return;
            }

            await seite.Clock.RunForAsync(400);
            await seite.Clock.ResumeAsync();
            await Assertions.Expect(Bereich.Locator(".zieh-karte")).ToHaveCountAsync(1);
            await SendeTouchAsync(sitzung, "touchMove", [new { x = start.X, y = start.Y + 12 }]);
            await SendeTouchAsync(sitzung, "touchMove", [new { x = ziel.X, y = ziel.Y }]);
        }

        await Assertions.Expect(Bereich.Locator(".zieh-einfuegemarke")).ToHaveCountAsync(1);
    }

    private async Task<Zeigerpunkt> ErmittleZielpunktAsync(Zugziel ziel)
    {
        var bahnen = await Bereich.Locator(".bahnen").BoundingBoxAsync() ?? throw new InvalidOperationException("Die Bahnen fehlen.");
        if (ziel == Zugziel.Erledigt)
        {
            var liste = await Spalten.Nth(2).Locator(".karten").BoundingBoxAsync() ?? throw new InvalidOperationException("Die Zielspalte fehlt.");
            return new(liste.X + liste.Width / 2, liste.Y + 55);
        }

        var erste = await Spalten.Nth(1).Locator("li.ka").Nth(0).BoundingBoxAsync() ?? throw new InvalidOperationException("Die erste Karte fehlt.");
        return new(Math.Min(erste.X + erste.Width / 2, bahnen.X + bahnen.Width - 52), erste.Y + 4);
    }

    private async Task BrichGesteAbAsync(ICDPSession? sitzung)
    {
        if (sitzung is not null)
        {
            await SendeTouchAsync(sitzung, "touchCancel", []);
            return;
        }

        await seite.Keyboard.PressAsync("Escape");
        await seite.Mouse.UpAsync();
    }

    private async Task LasseLosAsync(ICDPSession? sitzung)
    {
        if (sitzung is null)
        {
            await seite.Mouse.UpAsync();
            return;
        }

        await SendeTouchAsync(sitzung, "touchEnd", []);
    }

    // Mit Touch, weil die Maus beim Greifen sofort eine Einfügestelle nennt und „Gegriffen“ in derselben Runde überschreibt.
    public async Task PruefeAnsagenBeimZiehenAsync(string titel)
    {
        await seite.SetViewportSizeAsync(1120, 700);
        var ansage = seite.Locator("#board-ansage");
        var start = await ErmittleStartAsync(0, titel);
        var karten = Spalten.Nth(1).Locator("li.ka");
        var erste = await karten.Nth(0).BoundingBoxAsync() ?? throw new InvalidOperationException("Die erste Karte fehlt.");
        var zweite = await karten.Nth(1).BoundingBoxAsync() ?? throw new InvalidOperationException("Die zweite Karte fehlt.");
        var x = erste.X + erste.Width / 2;
        var sitzung = await seite.Context.NewCDPSessionAsync(seite);
        try
        {
            await SendeTouchAsync(sitzung, "touchStart", [new { x = start.X, y = start.Y }]);
            await Assertions.Expect(ansage).ToHaveTextAsync($"Gegriffen: „{titel}“. Der Platz bleibt frei.");
            await SendeTouchAsync(sitzung, "touchMove", [new { x = start.X, y = start.Y + 12 }]);
            await SendeTouchAsync(sitzung, "touchMove", [new { x, y = (erste.Y + erste.Height + zweite.Y) / 2 }]);
            await Assertions.Expect(ansage).ToHaveTextAsync("Einfügestelle: Platz 2 in „In Arbeit“.");
            await SendeTouchAsync(sitzung, "touchMove", [new { x, y = erste.Y + 2 }]);
            await Assertions.Expect(ansage).ToHaveTextAsync("Einfügestelle: oben in „In Arbeit“.");
            await SendeTouchAsync(sitzung, "touchCancel", []);
            await Assertions.Expect(ansage).ToHaveTextAsync("Bewegen abgebrochen.");
        }
        finally
        {
            await sitzung.DetachAsync();
        }
    }

    // Die Kartenkopie liegt über der Liste, und die Marke muss trotzdem sichtbar bleiben: Der oberste Treffer an Linie und Endmarken ist die Marke selbst.
    public async Task<string[]> LiesDenObersteTrefferAnDerEinfuegemarkeAsync(Zieheingabe eingabe, int breite, string[] titelVonObenNachUnten)
    {
        var istTouch = eingabe == Zieheingabe.Touch;
        await seite.SetViewportSizeAsync(breite, 700);
        ICDPSession? sitzung = null;
        if (istTouch)
        {
            sitzung = await seite.Context.NewCDPSessionAsync(seite);
        }

        try
        {
            var start = await ErmittleStartAsync(0, titelVonObenNachUnten[0]);
            var zweite = await Spalten.Nth(0).Locator("li.ka").Nth(1).BoundingBoxAsync() ?? throw new InvalidOperationException("Die zweite Karte fehlt.");
            var dritte = await Spalten.Nth(0).Locator("li.ka").Nth(2).BoundingBoxAsync() ?? throw new InvalidOperationException("Die dritte Karte fehlt.");
            var luecke = new Zeigerpunkt(start.X, (zweite.Y + zweite.Height + dritte.Y) / 2);
            await GreifeUndZieheAsync(start, luecke, sitzung);
            await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync("Einfügestelle: Platz 2 in „Zu erledigen“.");
            var treffer = await seite.EvaluateAsync<string[]>("""
                () => {
                  const marke = document.querySelector('.zieh-einfuegemarke');
                  const karte = document.querySelector('.zieh-karte');
                  const rect = marke.getBoundingClientRect();
                  const alt = [marke.style.pointerEvents, karte.style.pointerEvents];
                  marke.style.pointerEvents = 'auto';
                  karte.style.pointerEvents = 'auto';
                  const mitte = rect.top + rect.height / 2;
                  const punkte = [
                    [rect.left + 3.5, mitte], [rect.left + rect.width * 0.25, mitte], [rect.left + rect.width * 0.5, mitte],
                    [rect.left + rect.width * 0.75, mitte], [rect.right - 3.5, mitte],
                    [rect.left + 1, rect.top - 1.5], [rect.right - 1, rect.top + 4.5]
                  ];
                  const oben = punkte.map(([x, y]) => {
                    const element = document.elementFromPoint(x, y);
                    return element === null ? 'nichts' : (element.className || element.tagName);
                  });
                  marke.style.pointerEvents = alt[0];
                  karte.style.pointerEvents = alt[1];
                  return oben;
                }
                """);
            await BrichGesteAbAsync(sitzung);
            return treffer;
        }
        finally
        {
            if (sitzung is not null)
            {
                await sitzung.DetachAsync();
            }
        }
    }

    public async Task<double[]> LiesDenKontrastDerGezogenenKarteAsync(int breite, string titel)
    {
        await seite.SetViewportSizeAsync(breite, 700);
        var sitzung = await seite.Context.NewCDPSessionAsync(seite);
        try
        {
            var start = await ErmittleStartAsync(0, titel);
            await SendeTouchAsync(sitzung, "touchStart", [new { x = start.X, y = start.Y }]);
            await Assertions.Expect(Bereich.Locator(".zieh-karte")).ToHaveCountAsync(1);
            var kontraste = await seite.EvaluateAsync<double[]>("""
                () => {
                  const lies = farbe => {
                    const flaeche = document.createElement('canvas');
                    flaeche.width = flaeche.height = 1;
                    const stift = flaeche.getContext('2d');
                    stift.fillStyle = '#000';
                    stift.fillStyle = farbe;
                    stift.fillRect(0, 0, 1, 1);
                    return Array.from(stift.getImageData(0, 0, 1, 1).data);
                  };
                  const leuchtdichte = ([rot, gruen, blau]) => {
                    const linear = wert => { const v = wert / 255; return v <= 0.04045 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); };
                    return 0.2126 * linear(rot) + 0.7152 * linear(gruen) + 0.0722 * linear(blau);
                  };
                  const karte = document.querySelector('.zieh-karte');
                  const grund = leuchtdichte(lies(getComputedStyle(karte).backgroundColor));
                  const verhaeltnis = auswahl => {
                    const vorn = leuchtdichte(lies(getComputedStyle(karte.querySelector(auswahl)).color));
                    return (Math.max(vorn, grund) + 0.05) / (Math.min(vorn, grund) + 0.05);
                  };
                  return [verhaeltnis('.nr'), verhaeltnis('.titel')];
                }
                """);
            await SendeTouchAsync(sitzung, "touchCancel", []);
            return kontraste;
        }
        finally
        {
            await sitzung.DetachAsync();
        }
    }

    public async Task ZieheNachInArbeitUndDrueckePfeilAbwaertsAsync(int breite, string titel)
    {
        await seite.SetViewportSizeAsync(breite, 700);
        var sitzung = await seite.Context.NewCDPSessionAsync(seite);
        try
        {
            var start = await ErmittleStartAsync(0, titel);
            var bahnen = await Bereich.Locator(".bahnen").BoundingBoxAsync() ?? throw new InvalidOperationException("Die Bahnen fehlen.");
            await GreifeUndZieheAsync(start, new Zeigerpunkt(bahnen.X + bahnen.Width - 4, start.Y), sitzung);
            await seite.WaitForFunctionAsync("() => document.querySelectorAll('section.bahn')[1].getBoundingClientRect().left <= 20");
            var liste = await Spalten.Nth(1).Locator(".karten").BoundingBoxAsync() ?? throw new InvalidOperationException("Die Zielspalte fehlt.");
            var links = Math.Max(liste.X, 0);
            var rechts = Math.Min(liste.X + liste.Width, breite);
            await SendeTouchAsync(sitzung, "touchMove", [new { x = (links + rechts) / 2, y = liste.Y + 40 }]);
            await Assertions.Expect(Spalten.Nth(1).Locator(".zieh-einfuegemarke")).ToHaveCountAsync(1);
            await SendeTouchAsync(sitzung, "touchEnd", []);
            await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync($"„{titel}“ liegt jetzt in „In Arbeit“ an Platz 1.");

            await seite.Keyboard.PressAsync("ArrowDown");

            var sichtbareBreite = await seite.EvaluateAsync<double>("""
                () => {
                  const rect = document.activeElement.getBoundingClientRect();
                  const breite = Math.min(rect.right, window.innerWidth) - Math.max(rect.left, 0);
                  const hoehe = Math.min(rect.bottom, window.innerHeight) - Math.max(rect.top, 0);
                  return hoehe > 0 ? breite : 0;
                }
                """);
            Assert.That(sichtbareBreite, Is.GreaterThanOrEqualTo(100), "der Fokus liegt im aktuellen Ausschnitt");
            await Assertions.Expect(Spalten.Nth(1).GetByRole(AriaRole.List)).ToBeFocusedAsync();
        }
        finally
        {
            await sitzung.DetachAsync();
        }
    }

    public async Task PruefeZugAsync(Bewegungsausgang ausgang, Ziehabbruch abbruch, Zieheingabe eingabe, string titel, int spalte)
    {
        if (eingabe == Zieheingabe.Touch)
        {
            await ZeigeZweiBahnenBeiTouchAsync();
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
        var quelle = await KartenpfadAsync(von);
        var zielpfad = await KartenpfadAsync(1);
        var lesungen = BeobachteKartenlesungen();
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
                await WarteAufLesungenAsync(lesungen, quelle, zielpfad);
            }
            else
            {
                await WarteAufLesungenAsync(lesungen);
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

    private Task ZeigeZweiBahnenBeiTouchAsync() => seite.SetViewportSizeAsync(640, 700);

    private async Task<Zeigerpunkt> ErmittleStartAsync(int spalte, string titel)
    {
        var karte = Spalten.Nth(spalte).Locator("li.ka").Filter(new() { HasText = titel });
        await Assertions.Expect(karte).ToBeVisibleAsync();
        var mitte = await karte.EvaluateAsync<float[]>("""
            karte => {
                const rect = karte.getBoundingClientRect();
                return [rect.x + rect.width / 2, rect.y + rect.height / 2];
            }
            """);
        var bahnen = await Bereich.Locator(".bahnen").BoundingBoxAsync() ?? throw new InvalidOperationException("Die Bahnen fehlen.");
        return new(Math.Min(mitte[0], bahnen.X + bahnen.Width - 52), mitte[1]);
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

    private async Task<string> KartenpfadAsync(int spaltenindex)
    {
        var id = await Spalten.Nth(spaltenindex).GetAttributeAsync("data-spalte");
        Assert.That(id, Is.Not.Null.And.Not.Empty);
        return $"/api/boards/entwicklung/spalten/{id}/karten?limit=50";
    }

    private ConcurrentQueue<string> BeobachteKartenlesungen()
    {
        var lesungen = new ConcurrentQueue<string>();
        seite.Request += (_, anfrage) =>
        {
            var adresse = new Uri(anfrage.Url);
            var pfad = adresse.AbsolutePath;
            var istSpaltenlesung = anfrage.Method == "GET" && pfad.Contains("/spalten/", StringComparison.Ordinal)
                && pfad.EndsWith("/karten", StringComparison.Ordinal);
            if (istSpaltenlesung)
            {
                lesungen.Enqueue(adresse.PathAndQuery);
            }
        };
        return lesungen;
    }

    private static async Task WarteAufLesungenAsync(ConcurrentQueue<string> lesungen, params string[] kartenpfade)
    {
        var erwartet = kartenpfade.Distinct().ToArray();
        var gelesen = await BeruhigteLesungenAsync(lesungen, erwartet.Length);
        Assert.That(gelesen.Distinct(), Is.EquivalentTo(erwartet));
        foreach (var spalte in gelesen.CountBy(pfad => pfad))
        {
            Assert.That(spalte.Value, Is.LessThanOrEqualTo(2), $"{spalte.Key}: höchstens Bestätigung und Weckruf");
        }
    }

    private static async Task<string[]> BeruhigteLesungenAsync(ConcurrentQueue<string> lesungen, int mindestens)
    {
        var ruhezeit = TimeSpan.FromMilliseconds(1500);
        var frist = Stopwatch.StartNew();
        while (frist.Elapsed < TimeSpan.FromSeconds(8))
        {
            var anzahl = lesungen.Count;
            if (anzahl < mindestens)
            {
                await Task.Delay(30);
                continue;
            }

            await Task.Delay(ruhezeit);
            var gelesen = lesungen.ToArray();
            var keineWeitereLesung = gelesen.Length == anzahl;
            if (keineWeitereLesung)
            {
                return gelesen;
            }
        }

        throw new TimeoutException($"Erwarte mindestens {mindestens} Lesungen und 1,5 s Ruhe, gelesen: {string.Join(", ", lesungen)}");
    }

    private sealed record Zeigerpunkt(float X, float Y);
}
