using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

public enum Ladeausfall
{
    Serverfehler,
    KeineAntwort
}

internal sealed partial class Boardsicht(IPage seite)
{
    private ILocator Bereich => seite.Locator("#board-bereich");
    private ILocator Spalten => seite.Locator("#board-bereich section.bahn");
    private ILocator Erneut => seite.GetByRole(AriaRole.Button, new() { Name = "Erneut versuchen", Exact = true });

    public Task IstImZustandAsync(string zustand) => Assertions.Expect(Bereich).ToHaveAttributeAsync("data-zustand", zustand);

    // Die Kopfzeile ist fertig gezeichnet, wenn die Board-Sicht geladen ist und „Rechte“ sichtbar steht (kommt erst nach dem Lesen des Boards).
    public async Task IstMitFertigerKopfzeileGeladenAsync()
    {
        await Assertions.Expect(Bereich)
            .ToHaveAttributeAsync("data-zustand", "board", new() { Timeout = BrowserLesefrist.AufgabeUndBoardInMillisekunden });
        await Assertions.Expect(seite.GetByRole(AriaRole.Link, new() { Name = "Rechte", Exact = true })).ToBeVisibleAsync();
    }

    public async Task AdresseEndetAufAsync(string hash)
    {
        await Assertions.Expect(seite).ToHaveURLAsync(new Regex(Regex.Escape(hash) + "$"));
    }

    public async Task ZeigtSpaltenAsync(params (string Name, string Zahl)[] erwartet)
    {
        await IstImZustandAsync("board");
        await Assertions.Expect(Spalten).ToHaveCountAsync(erwartet.Length);
        for (var index = 0; index < erwartet.Length; index++)
        {
            var spalte = Spalten.Nth(index);
            var kopf = spalte.GetByRole(AriaRole.Heading);
            var einheit = erwartet[index].Zahl == "1" ? "Karte" : "Karten";
            await Assertions.Expect(kopf.Locator(".name")).ToHaveTextAsync(erwartet[index].Name);
            await Assertions.Expect(kopf.Locator(".n")).ToHaveTextAsync($"{erwartet[index].Zahl} {einheit}");
            await Assertions.Expect(spalte.GetByRole(AriaRole.List)).ToHaveAccessibleNameAsync($"{erwartet[index].Name} {erwartet[index].Zahl} {einheit}");
        }
    }

    public async Task ZeigtKartenAsync(int spalte, params string[] titel)
    {
        var karten = Spalten.Nth(spalte).Locator("li.ka .titel");
        await Assertions.Expect(karten).ToHaveTextAsync(titel);
    }

    public async Task ZieheAnPlatzZweiAsync(string titel, int von, int nach)
    {
        var karte = Spalten.Nth(von).Locator("li.ka").Filter(new() { HasText = titel });
        var erste = Spalten.Nth(nach).Locator("li.ka").Nth(0);
        var zweite = Spalten.Nth(nach).Locator("li.ka").Nth(1);
        var start = await karte.BoundingBoxAsync() ?? throw new InvalidOperationException("Die Quellkarte ist nicht sichtbar.");
        var davor = await erste.BoundingBoxAsync() ?? throw new InvalidOperationException("Die erste Karte ist nicht sichtbar.");
        var danach = await zweite.BoundingBoxAsync() ?? throw new InvalidOperationException("Die zweite Karte ist nicht sichtbar.");
        await seite.Mouse.MoveAsync(start.X + start.Width / 2, start.Y + start.Height / 2);
        await seite.Mouse.DownAsync();
        await seite.Mouse.MoveAsync(davor.X + davor.Width / 2, (davor.Y + davor.Height + danach.Y) / 2,
            new MouseMoveOptions { Steps = 8 });
        await seite.Mouse.UpAsync();
    }

    public async Task PruefeZiehschwelleAsync(bool mitTouch)
    {
        if (mitTouch)
        {
            await seite.SetViewportSizeAsync(360, 700);
        }

        var karte = Spalten.First.Locator("li.ka").First;
        var rect = await karte.BoundingBoxAsync() ?? throw new InvalidOperationException("Die Testkarte fehlt.");
        var x = rect.X + rect.Width / 2;
        var y = rect.Y + rect.Height / 2;
        var gegriffen = Bereich.Locator(".ka-gezogen");
        if (mitTouch)
        {
            var sitzung = await seite.Context.NewCDPSessionAsync(seite);
            await SendeTouchAsync(sitzung, "touchStart", [new { x, y }]);
            await Assertions.Expect(gegriffen).ToHaveCountAsync(1);
            await SendeTouchAsync(sitzung, "touchMove", [new { x, y = y + 30 }]);
            await Assertions.Expect(gegriffen).ToHaveCountAsync(1);
            await SendeTouchAsync(sitzung, "touchCancel", []);
            await sitzung.DetachAsync();
        }
        else
        {
            await seite.Mouse.MoveAsync(x, y);
            await seite.Mouse.DownAsync();
            await seite.Mouse.MoveAsync(x + 4, y);
            Assert.That(await gegriffen.CountAsync(), Is.Zero);
            await seite.Mouse.MoveAsync(x + 6, y);
            await Assertions.Expect(gegriffen).ToHaveCountAsync(1);
            await seite.Keyboard.PressAsync("Escape");
            await seite.Mouse.UpAsync();
        }

        await Assertions.Expect(gegriffen).ToHaveCountAsync(0);
        await Assertions.Expect(karte).ToContainTextAsync("Login reparieren");
    }

    private static Task<System.Text.Json.JsonElement?> SendeTouchAsync(ICDPSession sitzung, string art, object[] punkte) =>
        sitzung.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object> { ["type"] = art, ["touchPoints"] = punkte });

    // Je Karte Nummer, Titel und Zuständige, von oben nach unten; die Zuständigen als Kürzel mit Leerzeichen getrennt.
    public async Task ZeigtAufgabenAsync(int spalte, params (string Nummer, string Titel, string Zustaendige)[] erwartet)
    {
        var karten = Spalten.Nth(spalte).Locator("li.ka");
        await Assertions.Expect(karten).ToHaveCountAsync(erwartet.Length);
        for (var index = 0; index < erwartet.Length; index++)
        {
            var karte = karten.Nth(index);
            await Assertions.Expect(karte.Locator(".nr")).ToHaveTextAsync(erwartet[index].Nummer);
            await Assertions.Expect(karte.Locator(".titel")).ToHaveTextAsync(erwartet[index].Titel);
            var zustaendige = erwartet[index].Zustaendige.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            await Assertions.Expect(karte.Locator(".zust")).ToHaveTextAsync(zustaendige);
        }
    }

    public Task<int> KartenanzahlAsync(int spalte) => Spalten.Nth(spalte).Locator("li.ka").CountAsync();

    public Task ZeigtFussAsync(int spalte, string text) => Assertions.Expect(Spalten.Nth(spalte).Locator(".bahn-fuss")).ToHaveTextAsync(text);

    public Task ZeigtKeinenFussAsync(int spalte) => Assertions.Expect(Spalten.Nth(spalte).Locator(".bahn-fuss")).ToHaveCountAsync(0);

    public async Task ZeigtTitelAsync(string titel)
    {
        await Assertions.Expect(seite.GetByRole(AriaRole.Heading, new() { Level = 1, Name = titel, Exact = true }))
            .ToBeVisibleAsync(new() { Timeout = BrowserLesefrist.AufgabeUndBoardInMillisekunden });
    }

    public async Task ZeigtHinweisAsync(string zustand, string ueberschrift, string satz, bool mitStartseitenlink)
    {
        await IstImZustandAsync(zustand);
        await Assertions.Expect(seite.GetByRole(AriaRole.Heading, new() { Level = 1, Name = ueberschrift, Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(seite.Locator("#hinweis-text")).ToHaveTextAsync(satz);
        var link = seite.GetByRole(AriaRole.Link, new() { Name = "Zur Startseite", Exact = true });
        if (mitStartseitenlink)
        {
            await Assertions.Expect(link).ToHaveAttributeAsync("href", "#/");
            return;
        }

        await Assertions.Expect(link).ToBeHiddenAsync();
    }

    public async Task ZeigtLadefehlerAsync()
    {
        await IstImZustandAsync("ladefehler");
        var meldung = seite.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Das Board konnte nicht geladen werden." });
        await Assertions.Expect(meldung).ToBeVisibleAsync();
        await Assertions.Expect(Erneut).ToBeFocusedAsync();
        await Assertions.Expect(Spalten).ToHaveCountAsync(0);
    }

    public async Task ZeigtLadenAsync()
    {
        await IstImZustandAsync("laedt");
        await Assertions.Expect(seite.Locator("#board-laedt")).ToHaveTextAsync("Board wird geladen …");
        await Assertions.Expect(Bereich).ToHaveAttributeAsync("aria-busy", "true");
        await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync("Board wird geladen …");
        await Assertions.Expect(Spalten).ToHaveCountAsync(0);
    }

    public Task AnsageIstLeerAsync() => Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync("");

    public Task AnsageIstAsync(string text) => Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync(text);

    // Wie die Eingabe einer anderen Adresse in der Adressleiste: Nur der Fragment-Teil ändert sich, die Seite lädt nicht neu.
    public Task WechsleZurAdresseAsync(string hash) => seite.EvaluateAsync("hash => { window.location.hash = hash; }", hash);

    public async Task ZurStartseiteAsync()
    {
        await seite.GetByRole(AriaRole.Link, new() { Name = "Zur Startseite", Exact = true }).ClickAsync();
    }

    // Eine leere Ansagefläche (role=alert ohne Text, optisch auf 1 px beschnitten) ist keine Meldung: gezählt wird, was ein Mensch lesen könnte.
    public Task KeineSichtbareMeldungAsync() =>
        Assertions.Expect(seite.Locator("[role=alert]:visible").Filter(new() { HasTextRegex = new Regex(@"\S") })).ToHaveCountAsync(0);

    public async Task VersucheErneutAsync()
    {
        await Erneut.ClickAsync();
    }

    public async Task UeberschriftIstFokussiertAsync(string titel)
    {
        await Assertions.Expect(seite.GetByRole(AriaRole.Heading, new() { Level = 1, Name = titel, Exact = true })).ToBeFocusedAsync();
    }

    public Task KartenlisteIstFokussiertAsync(int spalte) =>
        Assertions.Expect(Spalten.Nth(spalte).GetByRole(AriaRole.List)).ToBeFocusedAsync();

    public async Task FokussiereDieKartenlisteAsync(int spalte)
    {
        var liste = Spalten.Nth(spalte).GetByRole(AriaRole.List);
        await liste.FocusAsync();
        await Assertions.Expect(liste).ToBeFocusedAsync();
    }

    public Task SeitentitelIstAsync(string titel) => Assertions.Expect(seite).ToHaveTitleAsync(titel);

    public Task AnsageRegionHatNamenAsync(string name) =>
        Assertions.Expect(seite.GetByRole(AriaRole.Status, new() { Name = name, Exact = true })).ToHaveCountAsync(1);

    public async Task UmschalterIstBedienbarAsync()
    {
        var umschalter = seite.Locator("#board-umschalter");
        await umschalter.ClickAsync();
        await Assertions.Expect(seite.GetByRole(AriaRole.Combobox, new() { Name = "Board suchen" })).ToBeFocusedAsync();
        await seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(seite.GetByRole(AriaRole.Button, new() { Name = "Board anlegen", Exact = true })).ToBeFocusedAsync();
        await seite.Keyboard.PressAsync("Escape");
        await Assertions.Expect(umschalter).ToBeFocusedAsync();
        await Assertions.Expect(seite.Locator("#board-popover")).ToBeHiddenAsync();
    }

    public async Task<bool> PasstOhneWaagrechtesScrollenAsync(int breite)
    {
        await seite.SetViewportSizeAsync(breite, 800);
        return await seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth === document.documentElement.clientWidth");
    }

    public async Task LasseLesenScheiternAsync(string slug, Ladeausfall ausfall, TaskCompletionSource freigabe)
    {
        await seite.RouteAsync(new Regex($"/api/boards/{Regex.Escape(slug)}\\?"), async route =>
        {
            await freigabe.Task;
            if (ausfall == Ladeausfall.Serverfehler)
            {
                await route.FulfillAsync(new() { Status = 500, Json = new { fehler = "server.fehler" } });
                return;
            }

            await route.AbortAsync("timedout");
        });
    }

    public async Task VerzoegereLesenUmAsync(string slug, TimeSpan dauer)
    {
        await seite.RouteAsync(new Regex($"/api/boards/{Regex.Escape(slug)}\\?"), async route =>
        {
            await Task.Delay(dauer);
            await route.ContinueAsync();
        });
    }

    public async Task VerzoegereLesenAsync(string slug, TaskCompletionSource freigabe)
    {
        await seite.RouteAsync(new Regex($"/api/boards/{Regex.Escape(slug)}\\?"), async route =>
        {
            await freigabe.Task;
            await route.ContinueAsync();
        });
    }

    // Gibt die gehaltene Leseantwort frei und kehrt erst zurück, nachdem die Seite sie verarbeitet hat.
    public async Task GibLesenFreiAsync(string slug, TaskCompletionSource freigabe)
    {
        var antwort = seite.WaitForResponseAsync(new Regex($"/api/boards/{Regex.Escape(slug)}\\?"));
        freigabe.TrySetResult();
        await antwort;
        await WarteBisDieSeiteDenAusgangVerarbeitetHatAsync();
    }

    public async Task LasseMerkenScheiternAsync(Ladeausfall ausfall, TaskCompletionSource angekommen, TaskCompletionSource freigabe)
    {
        await seite.RouteAsync(new Regex("/api/boards/[^/]+/benutzt$"), async route =>
        {
            angekommen.TrySetResult();
            if (ausfall == Ladeausfall.Serverfehler)
            {
                await freigabe.Task;
                await route.FulfillAsync(new() { Status = 500, Json = new { fehler = "server.fehler" } });
            }
        });
    }

    public async Task HalteMerkenAnAsync(string slug, TaskCompletionSource freigabe)
    {
        await seite.RouteAsync(new Regex($"/api/boards/{Regex.Escape(slug)}/benutzt$"), async route =>
        {
            await freigabe.Task;
            await route.ContinueAsync();
        });
    }

    public async Task FriereDieUhrEinAsync()
    {
        var beginn = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        await seite.Clock.InstallAsync(new() { TimeDate = beginn });
        await seite.Clock.PauseAtAsync(beginn.AddMinutes(1));
    }

    public Task TaueDieUhrAufAsync() => seite.Clock.ResumeAsync();

    // Der Ausgang ist das Ergebnis der Anfrage: Der verspätete 500 kommt an bzw. die 15-Sekunden-Frist läuft ab.
    public async Task LasseDasMerkenAusgehenAsync(Ladeausfall ausfall, TaskCompletionSource freigabe)
    {
        if (ausfall == Ladeausfall.KeineAntwort)
        {
            await seite.Clock.RunForAsync(15000);
            return;
        }

        var antwort = seite.WaitForResponseAsync(new Regex("/api/boards/[^/]+/benutzt$"));
        freigabe.TrySetResult();
        await antwort;
    }

    // Eine weitere vollständige Anfrage der Seite endet erst, nachdem die Seite den Ausgang davor verarbeitet hat.
    public Task WarteBisDieSeiteDenAusgangVerarbeitetHatAsync() =>
        seite.EvaluateAsync("async () => { await fetch('/api/instanz'); }");

    public async Task OeffnetDasPopoverMitNochKeinBoardAsync(bool sichtbar)
    {
        var umschalter = seite.Locator("#board-umschalter");
        await umschalter.ClickAsync();
        var hinweis = seite.Locator("#board-suchstatus");
        if (sichtbar)
        {
            await Assertions.Expect(hinweis).ToHaveTextAsync("Noch kein Board benutzt. Suche nach einem Namen.");
            await Assertions.Expect(hinweis).ToBeVisibleAsync();
        }
        else
        {
            await Assertions.Expect(seite.GetByRole(AriaRole.Listbox, new() { Name = "Zuletzt benutzt" })).ToBeVisibleAsync();
            await Assertions.Expect(hinweis).ToHaveTextAsync("");
        }

        await seite.Keyboard.PressAsync("Escape");
        await Assertions.Expect(seite.Locator("#board-popover")).ToBeHiddenAsync();
    }

    // Die Leseantworten einer Spalte (nach dem Anlegen) halten, bis der Test sie freigibt.
    public async Task<Spaltenlesungen> HalteSpaltenlesungenAnAsync(string slug, Func<string, string>? umformer = null)
    {
        var adresse = SpaltenAdresse(slug);
        var lesungen = new Spaltenlesungen(seite, adresse, umformer);
        await seite.RouteAsync(adresse, lesungen.BehandleAsync);
        return lesungen;
    }

    public async Task LasseSpaltenlesenScheiternAsync(string slug, Ladeausfall ausfall)
    {
        await seite.RouteAsync(SpaltenAdresse(slug), async route =>
        {
            if (ausfall == Ladeausfall.Serverfehler)
            {
                await route.FulfillAsync(new() { Status = 500, Json = new { fehler = "server.fehler" } });
                return;
            }

            await route.AbortAsync("connectionfailed");
        });
    }

    public async Task ZeigtSpaltenfehlerAsync(string text)
    {
        var meldung = seite.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Die Aufgabe ist angelegt." });
        await Assertions.Expect(meldung).ToBeVisibleAsync();
        await Assertions.Expect(meldung).ToContainTextAsync(text);
        await Assertions.Expect(meldung.GetByRole(AriaRole.Button, new() { Name = "Neu laden", Exact = true })).ToBeVisibleAsync();
    }

    public Task ZeigtKeinenSpaltenfehlerAsync() => Assertions.Expect(seite.Locator("#board-spalte-fehler")).ToBeHiddenAsync();

    public Task LadeDieSpalteNeuAsync() => seite.GetByRole(AriaRole.Button, new() { Name = "Neu laden", Exact = true }).ClickAsync();

    public Task FokusLiegtAufDemBoardtitelAsync() => Assertions.Expect(seite.Locator("#boardsicht-titel")).ToBeFocusedAsync();

    private static Regex SpaltenAdresse(string slug) => new($"/api/boards/{Regex.Escape(slug)}/spalten/\\d+/karten");

    public Task HebeAbfangenAufAsync() => seite.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.IgnoreErrors });
}
