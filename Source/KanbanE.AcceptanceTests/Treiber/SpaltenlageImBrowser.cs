using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class SpaltenlageImBrowser(IPage seite)
{
    private ILocator Bahnen => seite.Locator("#bahnen");
    private ILocator Ansage => seite.Locator("#board-ansage");

    public Task WechsleBoardAsync(string slug) => new Boardsicht(seite).WechsleZurAdresseAsync($"#/board/{slug}");

    public Task OeffneKartenadresseAsync(Guid karte) =>
        new Boardsicht(seite).WechsleZurAdresseAsync($"#/board/entwicklung/aufgabe/{karte:D}");

    public Task OeffneAnlageAmBoardAsync() => seite.Locator("#aufgabe-neu-knopf").ClickAsync();

    public Task BitteBeimNeuladenNurUmDieErsteKarteAsync() => seite.RouteAsync("**/api/boards/entwicklung?kartenProSpalte=50",
        route => route.ContinueAsync(new() { Url = route.Request.Url.Replace("kartenProSpalte=50", "kartenProSpalte=1", StringComparison.Ordinal) }),
        new() { Times = 1 });

    public async Task KlickeSchalterAsync(string spalte)
    {
        var schalter = Schalter(spalte);
        await Assertions.Expect(schalter).ToBeVisibleAsync();
        await schalter.ClickAsync();
    }

    public async Task DrueckeAmSchalterAsync(string spalte, string taste)
    {
        var schalter = Schalter(spalte);
        await Assertions.Expect(schalter).ToBeVisibleAsync();
        await schalter.PressAsync(taste);
    }

    public async Task HalteEnterAmSchalterAsync(string spalte)
    {
        var schalter = Schalter(spalte);
        await schalter.FocusAsync();
        await seite.Keyboard.PressAsync("Tab");
        await seite.Keyboard.PressAsync("Shift+Tab");
        await SchalterIstFokussiertAsync(spalte);
        await seite.Keyboard.DownAsync("Enter");
        try
        {
            await seite.Keyboard.DownAsync("Enter");
        }
        finally
        {
            await seite.Keyboard.UpAsync("Enter");
        }
    }

    public async Task IstOffenAsync(string spalte)
    {
        var schalter = Schalter(spalte);
        var liste = Bahn(spalte).GetByRole(AriaRole.List);
        await Assertions.Expect(schalter).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(schalter).ToHaveAttributeAsync("title", "Spalte zuklappen");
        await Assertions.Expect(schalter).ToHaveAccessibleNameAsync($"Spalte „{spalte}“");
        await Assertions.Expect(liste).ToBeVisibleAsync();
        var listenId = await liste.GetAttributeAsync("id");
        Assert.That(listenId, Is.Not.Null.And.Not.Empty);
        await Assertions.Expect(schalter).ToHaveAttributeAsync("aria-controls", listenId!);
    }

    public async Task IstStreifenAsync(string spalte, int karten)
    {
        var bahn = Bahn(spalte);
        var schalter = Schalter(spalte);
        var einheit = "Karten";
        if (karten == 1) einheit = "Karte";
        await Assertions.Expect(schalter).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(schalter).ToHaveAccessibleNameAsync($"Spalte „{spalte}“, {karten} {einheit}");
        await Assertions.Expect(schalter.Locator(".spaltenlage-zahl")).ToHaveTextAsync(karten.ToString());
        await Assertions.Expect(schalter.Locator(".spaltenlage-name")).ToHaveTextAsync(spalte);
        await Assertions.Expect(schalter.Locator(".spaltenlage-name")).ToHaveCSSAsync("writing-mode", "vertical-rl");
        await Assertions.Expect(bahn.GetByRole(AriaRole.Heading, new() { Name = spalte, Exact = true })).ToHaveCountAsync(1);
        await Assertions.Expect(bahn.GetByRole(AriaRole.Button)).ToHaveCountAsync(1);
        await Assertions.Expect(bahn.Locator(".karten, .ka, b")).ToHaveCountAsync(0);
    }

    public Task SchalterIstFokussiertAsync(string spalte) => Assertions.Expect(Schalter(spalte)).ToBeFocusedAsync();

    public Task HatAufklapphinweisAsync(string spalte, string hinweis) =>
        Assertions.Expect(Schalter(spalte)).ToHaveAttributeAsync("title", hinweis);

    public Task IstStillAsync() => Assertions.Expect(Ansage).ToBeEmptyAsync();

    public Task BeobachteAnsagenAsync() => Ansage.EvaluateAsync("""
        ansage => {
          window.ansageHatSichGeaendert = false;
          new MutationObserver(() => { window.ansageHatSichGeaendert = true; })
            .observe(ansage, { childList: true, characterData: true, subtree: true });
        }
        """);

    public async Task HatKeineAnsageErzeugtAsync()
    {
        var hatteAnsage = await seite.EvaluateAsync<bool>("() => window.ansageHatSichGeaendert");
        Assert.That(hatteAnsage, Is.False);
        await IstStillAsync();
    }

    public Task VerfaelscheLageAsync(string roh) =>
        seite.EvaluateAsync("roh => localStorage.setItem('kanbanE.spalten.entwicklung', roh)", roh);

    public Task<string?> GespeicherteLageAsync() =>
        seite.EvaluateAsync<string?>("() => localStorage.getItem('kanbanE.spalten.entwicklung')");

    public async Task HalteBoardlesenUndBeobachteErstesZeichnenAsync(int spaltenId, Func<Task> neuLaden)
    {
        await BeobachteKartenBeimStartAsync(spaltenId);
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var angefragt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var leseweg = new Regex("/api/boards/entwicklung\\?kartenProSpalte=[1-9]");
        await seite.RouteAsync(leseweg, async route =>
        {
            angefragt.TrySetResult();
            await frei.Task.WaitAsync(frist.Token);
            await route.ContinueAsync();
        }, new() { Times = 1 });
        var laden = neuLaden();
        try
        {
            await angefragt.Task.WaitAsync(frist.Token);
            await Assertions.Expect(Bahnen.Locator(".bahn")).ToHaveCountAsync(0);
        }
        finally
        {
            frei.TrySetResult();
            await laden;
        }
    }

    public async Task WurdeNieMitKartenGezeichnetAsync()
    {
        var wurdeOffenGezeichnet = await seite.EvaluateAsync<bool>("() => window.spalteWarBeimZeichnenOffen");
        Assert.That(wurdeOffenGezeichnet, Is.False);
    }

    private Task BeobachteKartenBeimStartAsync(int spaltenId) => seite.AddInitScriptAsync($$"""
        window.spalteWarBeimZeichnenOffen = false;
        const bahnMitKarten = 'section.bahn[data-spalte="{{spaltenId}}"]:has(.karten)';
        const beobachter = new MutationObserver(protokoll => {
          for (const eintrag of protokoll) {
            for (const knoten of eintrag.addedNodes) {
              if (knoten.nodeType === Node.ELEMENT_NODE &&
                  (knoten.matches(bahnMitKarten) || knoten.querySelector(bahnMitKarten))) {
                window.spalteWarBeimZeichnenOffen = true;
              }
            }
          }
        });
        beobachter.observe(document, { childList: true, subtree: true });
        """);

    public async Task PruefeGestaltAsync(string spalte, int mindestbreite)
    {
        var schalter = Schalter(spalte);
        var rahmen = await RechteckAsync(schalter);
        var streifen = await RechteckAsync(Bahn(spalte));
        Assert.Multiple(() =>
        {
            Assert.That(rahmen.Width, Is.GreaterThanOrEqualTo(mindestbreite), spalte);
            Assert.That(rahmen.Width, Is.EqualTo(streifen.Width));
            Assert.That(rahmen.Height, Is.EqualTo(streifen.Height));
        });
        var kontrast = await new FeldkontrastImBrowser(seite).MissTextkontrastAsync(".spaltenlage-name, .spaltenlage-zahl");
        Assert.That(kontrast, Is.Not.Empty);
        Assert.That(kontrast.Select(wert => wert.Kontrast), Is.All.GreaterThanOrEqualTo(4.5));
        await schalter.PressAsync("Enter");
        await IstOffenAsync(spalte);
        await Schalter(spalte).PressAsync("Space");
        await SchalterIstFokussiertAsync(spalte);
        await Assertions.Expect(schalter).ToHaveCSSAsync("outline-style", "solid");
        await Assertions.Expect(schalter).ToHaveCSSAsync("outline-width", "3px");
        await KlickInEckeAsync(schalter, oben: true);
        await IstOffenAsync(spalte);
        await Schalter(spalte).PressAsync("Enter");
        await KlickInEckeAsync(schalter, oben: false);
        await IstOffenAsync(spalte);
    }

    public async Task PasstOhneQuerscrollenAsync()
    {
        var passt = await Bahnen.EvaluateAsync<bool>("bahnen => bahnen.scrollWidth === bahnen.clientWidth");
        Assert.That(passt, Is.True);
    }

    public Task IstImFarbschemaAsync(bool dunkel)
    {
        var schema = "light";
        if (dunkel) schema = "dark";
        return Assertions.Expect(Bahnen).ToHaveCSSAsync("color-scheme", schema);
    }

    public async Task NenntGekuerztenNamenImHinweisAsync(string name)
    {
        var schalter = Schalter(name);
        await Assertions.Expect(schalter).ToHaveAttributeAsync("title", $"Spalte aufklappen: {name}");
        var namensanzeige = schalter.Locator(".spaltenlage-name");
        await Assertions.Expect(namensanzeige).ToHaveCSSAsync("text-overflow", "ellipsis");
        var istGekuerzt = await namensanzeige.EvaluateAsync<bool>("name => name.scrollHeight > name.clientHeight");
        Assert.That(istGekuerzt, Is.True);
    }

    private async Task KlickInEckeAsync(ILocator schalter, bool oben)
    {
        var rahmen = await RechteckAsync(schalter);
        var position = new Position { X = 3, Y = 3 };
        if (!oben) position = new Position { X = rahmen.Width - 4, Y = rahmen.Height - 4 };
        var istTouch = await seite.EvaluateAsync<bool>("() => matchMedia('(pointer: coarse)').matches");
        if (istTouch)
        {
            await schalter.TapAsync(new() { Position = position });
            return;
        }

        await schalter.ClickAsync(new() { Position = position });
    }

    public async Task ZieheErstAufDenStreifenDannInsOffeneZielAsync(string titel, string streifen, string ziel)
    {
        var zuege = 0;
        const string zugweg = "**/api/boards/entwicklung/bewegen";
        await seite.RouteAsync(zugweg, async route =>
        {
            Interlocked.Increment(ref zuege);
            await route.ContinueAsync();
        });
        var quelle = Bahnen.Locator("li.ka").Filter(new() { HasText = titel });
        await ZieheAsync(quelle, Schalter(streifen), erwartetMarke: false);
        await Assertions.Expect(Ansage).ToHaveTextAsync("Bewegen abgebrochen.");
        await Assertions.Expect(Bahn("In Arbeit").Locator("li.ka")).ToHaveCountAsync(3);
        await Assertions.Expect(Bahn("In Arbeit").Locator("li.ka").Filter(new() { HasText = titel })).ToBeVisibleAsync();
        await IstStreifenAsync(streifen, 7);
        Assert.That(Volatile.Read(ref zuege), Is.Zero);

        var zielbahn = Bahn(ziel);
        await ZieheAsync(quelle, zielbahn.GetByRole(AriaRole.List), erwartetMarke: true);
        await Assertions.Expect(zielbahn.Locator("li.ka")).ToContainTextAsync(titel);
        await Assertions.Expect(Ansage).ToContainTextAsync($"liegt jetzt in „{ziel}“");
        Assert.That(Volatile.Read(ref zuege), Is.EqualTo(1));
    }

    private async Task ZieheAsync(ILocator karte, ILocator ziel, bool erwartetMarke)
    {
        var start = await RechteckAsync(karte);
        var ende = await RechteckAsync(ziel);
        await seite.Mouse.MoveAsync(start.X + start.Width / 2, start.Y + start.Height / 2);
        await seite.Mouse.DownAsync();
        try
        {
            await seite.Mouse.MoveAsync(ende.X + ende.Width / 2, ende.Y + ende.Height / 2, new() { Steps = 8 });
            await Assertions.Expect(Bahnen.Locator(".ka-gezogen")).ToHaveCountAsync(1);
            var marke = 0;
            if (erwartetMarke) marke = 1;
            await Assertions.Expect(Bahnen.Locator(".zieh-einfuegemarke")).ToHaveCountAsync(marke);
        }
        finally
        {
            await seite.Mouse.UpAsync();
        }
    }

    private static async Task<LocatorBoundingBoxResult> RechteckAsync(ILocator element)
    {
        var rechteck = await element.BoundingBoxAsync();
        if (rechteck is null)
        {
            throw new InvalidOperationException("Das Zielelement fehlt.");
        }

        return rechteck;
    }

    private ILocator Bahn(string spalte)
    {
        var namensanzeige = seite.Locator("h2 .name, h2.nur-screen").And(seite.GetByText(spalte, new() { Exact = true }));
        return Bahnen.Locator("section.bahn").Filter(new() { Has = namensanzeige });
    }

    private ILocator Schalter(string spalte) => Bahn(spalte).Locator("button.spaltenlage-knopf");
}
