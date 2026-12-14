using System.Text.RegularExpressions;
using System.Net;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class BoardwechselImBrowser(IPage seite)
{
    private static readonly Regex Sammlungsadresse = new(@"/api/boards\?[^#]*\bq=");
    private ILocator Umschalter => seite.Locator("#board-umschalter");
    private ILocator Popover => seite.Locator("#board-popover");
    private ILocator Suche => Popover.GetByRole(AriaRole.Combobox, new() { Name = "Board suchen" });
    private ILocator Weitere => Popover.GetByRole(AriaRole.Button, new() { Name = "Weitere Treffer" });
    private ILocator Erneut => Popover.GetByRole(AriaRole.Button, new() { Name = "Erneut versuchen" });

    public async Task OeffneAsync()
    {
        await Umschalter.ClickAsync();
        await Assertions.Expect(Suche).ToBeFocusedAsync();
    }

    public async Task SucheAsync(string text) => await Suche.FillAsync(text);

    public async Task ZeigtBoardsAsync(params string[] titel)
    {
        var optionen = Popover.GetByRole(AriaRole.Option);
        await Assertions.Expect(optionen).ToHaveCountAsync(titel.Length);
        if (titel.Length > 0)
        {
            await Assertions.Expect(optionen).ToHaveTextAsync(titel);
        }
    }

    public async Task ZeigtBoardsMitAdressenAsync(params (string Titel, string? Adresse)[] erwartet)
    {
        var optionen = Popover.GetByRole(AriaRole.Option);
        await Assertions.Expect(optionen).ToHaveCountAsync(erwartet.Length);
        for (var index = 0; index < erwartet.Length; index++)
        {
            var (titel, adresse) = erwartet[index];
            var option = optionen.Nth(index);
            await Assertions.Expect(option).ToHaveAccessibleNameAsync(Optionsname(titel, adresse));
            Assert.That(await option.GetAttributeAsync("aria-label"), Is.Null);
        }
        await NurDieseAdressenAsync(erwartet.Select(board => board.Adresse).OfType<string>().ToArray());
    }

    public Task ZeigtBoardMitAdresseAsync(string titel, string? adresse) =>
        Assertions.Expect(Popover.GetByRole(AriaRole.Option, new() { Name = Optionsname(titel, adresse), Exact = true })).ToHaveCountAsync(1);

    public async Task NurDieseAdressenAsync(string[] adressen)
    {
        var zeilen = Popover.Locator("[role=option] .board-adresse");
        await Assertions.Expect(zeilen).ToHaveCountAsync(adressen.Length);
        for (var index = 0; index < adressen.Length; index++)
        {
            await Assertions.Expect(zeilen.Nth(index)).ToHaveTextAsync("Adresse " + adressen[index]);
            await Assertions.Expect(zeilen.Nth(index)).ToBeVisibleAsync();
        }
    }

    public async Task AktiveOptionIstGanzSichtbarAsync(int index)
    {
        var option = Popover.GetByRole(AriaRole.Option).Nth(index);
        var kennung = $"board-option-{index}";
        await Assertions.Expect(option).ToHaveAttributeAsync("id", kennung);
        await Assertions.Expect(Suche).ToHaveAttributeAsync("aria-activedescendant", kennung);
        Assert.That(await option.EvaluateAsync<bool>("""
            eintrag => {
              const liste = eintrag.parentElement;
              const listenRect = liste.getBoundingClientRect();
              const oben = listenRect.top + liste.clientTop;
              const eintragRect = eintrag.getBoundingClientRect();
              return eintragRect.top >= oben - 1 && eintragRect.bottom <= oben + liste.clientHeight + 1;
            }
            """), Is.True);
    }

    public static Task AntworteMitZweiBauAsync(IRoute route) => route.FulfillAsync(new()
    {
        Status = (int)HttpStatusCode.OK,
        Json = new { boards = new[] { new { slug = "entwicklung", titel = "Bau" }, new { slug = "personal", titel = "Bau" } }, weiter = false }
    });

    private static string Optionsname(string titel, string? adresse)
    {
        if (adresse is null)
        {
            return titel;
        }
        return $"{titel}, Adresse {adresse}";
    }

    public async Task ZeigtHinweisAsync(string text) =>
        await Assertions.Expect(Popover.GetByRole(AriaRole.Status)).ToHaveTextAsync(text);

    // Wählt den Treffer mit diesem Titel mit der Maus; es muss genau einen geben.
    public async Task WaehleAsync(string titel)
    {
        var treffer = Popover.GetByRole(AriaRole.Option).Filter(new() { HasText = titel });
        await Assertions.Expect(treffer).ToHaveCountAsync(1);
        await treffer.ClickAsync();
    }

    public async Task WaehleZweitenTrefferAsync()
    {
        await Suche.PressAsync("ArrowDown");
        await Suche.PressAsync("Enter");
    }

    /// <summary>Tippt, drückt Pfeil nach unten und Enter in einem Zug im Browser: null Millisekunden Abstand zum letzten Zeichen.</summary>
    public Task SucheUndWaehleZweitenTrefferOhnePauseAsync(string text) => Suche.EvaluateAsync("""
        (feld, text) => {
          const taste = key => feld.dispatchEvent(new KeyboardEvent("keydown", { key, bubbles: true, cancelable: true }));
          feld.value = text;
          feld.dispatchEvent(new Event("input", { bubbles: true }));
          taste("ArrowDown");
          taste("Enter");
        }
        """, text);

    public Task TasteAsync(string taste) => seite.Keyboard.PressAsync(taste);

    public Task SuchfeldHatFokusAsync() => Assertions.Expect(Suche).ToBeFocusedAsync();

    public Task UmschalterHatFokusAsync() => Assertions.Expect(Umschalter).ToBeFocusedAsync();

    public Task IstGeschlossenAsync() => Assertions.Expect(Popover).ToBeHiddenAsync();

    public Task ZweiteSeiteAnfordernAsync() => Weitere.ClickAsync();

    public Task WeitereTrefferHatFokusAsync() => Assertions.Expect(Weitere).ToBeFocusedAsync();

    public Task ZeigtAnmeldungAsync() => Assertions.Expect(seite.GetByRole(AriaRole.Heading, new() { Name = "Anmelden", Exact = true }))
        .ToBeVisibleAsync();

    public Task WeiseSucheWegenFehlenderSitzungAbAsync() => AntworteAufSucheAsync((_, _, route) =>
        route.FulfillAsync(new() { Status = 401, Json = new { fehler = "anmeldung.erforderlich" } }));

    public Task SetzeSchmalenViewportAsync() => seite.SetViewportSizeAsync(320, 800);

    public Task SetzeAnsichtAsync(Ansicht ansicht) => seite.SetViewportSizeAsync(ansicht.Breite, ansicht.Hoehe);

    public async Task<int> LaengeDesSuchtextesAsync() => (await Suche.InputValueAsync()).Length;

    public Task<string?> MaximaleLaengeDesSuchfeldesAsync() => Suche.GetAttributeAsync("maxlength");

    public Task<double> HoeheDerTrefferlisteAsync() => seite.EvaluateAsync<double>("document.querySelector('#board-optionen').getBoundingClientRect().height");

    /// <summary>Namen der Bedienstellen des Umschalters, die ohne Seitenscrollen nicht ganz im Bild liegen oder nicht anklickbar sind.</summary>
    public async Task<string[]> NichtBedienbareStellenAsync(bool mitWeiterenTreffern, bool mitDuplizieren)
    {
        var namen = new List<string> { "Suchfeld", "Status", "Board anlegen" };
        if (mitWeiterenTreffern)
        {
            namen.Add("Weitere Treffer");
        }

        if (mitDuplizieren)
        {
            namen.Add("Duplizieren …");
        }

        var stellen = new Dictionary<string, string>
        {
            ["Suchfeld"] = "#board-suche", ["Status"] = "#board-suchstatus",
            ["Weitere Treffer"] = "#board-weitere", ["Board anlegen"] = "#board-neu", ["Duplizieren …"] = "#board-duplizieren"
        };
        var ergebnis = await seite.EvaluateAsync<string[]>("""
            auswahl => auswahl.filter(([name, selektor]) => {
              const element = document.querySelector(selektor);
              const rect = element.getBoundingClientRect();
              const mitte = document.elementFromPoint((rect.left + rect.right) / 2, (rect.top + rect.bottom) / 2);
              const liegtImBild = rect.width > 0 && rect.height > 0 && rect.top >= 0 && rect.bottom <= window.innerHeight
                && rect.left >= 0 && rect.right <= window.innerWidth;
              return !(liegtImBild && mitte !== null && element.contains(mitte));
            }).map(([name]) => name)
            """, namen.Select(name => new[] { name, stellen[name] }).ToArray());
        return ergebnis;
    }

    public async Task<Wischergebnis> WischeUeberDieListeAsync()
    {
        var vorher = await LesePositionenAsync();
        var sitzung = await seite.Context.NewCDPSessionAsync(seite);
        await sitzung.SendAsync("Input.synthesizeScrollGesture", new Dictionary<string, object>
        {
            ["x"] = vorher.ListeMitteX, ["y"] = vorher.ListeMitteY, ["yDistance"] = -240, ["speed"] = 800
        });
        var nachher = await LesePositionenAsync();
        return new Wischergebnis(nachher.ListeScrollTop, nachher.SeiteScrollY, vorher.PopoverOben, nachher.PopoverOben);
    }

    private async Task<Positionen> LesePositionenAsync()
    {
        var werte = await seite.EvaluateAsync<System.Text.Json.JsonElement>("""
        () => {
          const liste = document.querySelector('#board-optionen');
          const rect = liste.getBoundingClientRect();
          return {
            listeMitteX: (rect.left + rect.right) / 2, listeMitteY: (rect.top + rect.bottom) / 2,
            listeScrollTop: liste.scrollTop, seiteScrollY: window.scrollY,
            popoverOben: document.querySelector('#board-popover').getBoundingClientRect().top
          };
        }
        """);
        double Wert(string name) => werte.GetProperty(name).GetDouble();
        return new Positionen(Wert("listeMitteX"), Wert("listeMitteY"), Wert("listeScrollTop"), Wert("seiteScrollY"), Wert("popoverOben"));
    }

    public Task<bool> SuchfeldIstAnklickbarAsync() => Suche.EvaluateAsync<bool>("""
        element => {
          const rect = element.getBoundingClientRect();
          return rect.width > 0 && rect.height > 0 && element === document.elementFromPoint(
            (rect.left + rect.right) / 2, (rect.top + rect.bottom) / 2);
        }
        """);

    public Task<bool> OptionenPassenInDenViewportAsync() => Popover.EvaluateAsync<bool>("""
        element => {
          const wurzel = document.documentElement;
          const liste = element.querySelector('[role=listbox]');
          return wurzel.clientWidth === 320 && wurzel.scrollWidth === 320 && liste.scrollWidth === liste.clientWidth;
        }
        """);

    public Task KeineHtmlElementeInOptionenAsync() => Assertions.Expect(Popover.Locator("[role=option] b")).ToHaveCountAsync(0);

    public async Task VerlasseAsync(Suchschliessweg weg)
    {
        switch (weg)
        {
            case Suchschliessweg.Tab:
                await Suche.FocusAsync();
                if (await Weitere.IsVisibleAsync())
                {
                    await TasteAsync("Tab");
                }
                await TasteAsync("Tab");
                await Assertions.Expect(Popover.GetByRole(AriaRole.Button, new() { Name = "Board anlegen", Exact = true })).ToBeFocusedAsync();
                await TasteAsync("Tab");
                await Assertions.Expect(Popover.GetByRole(AriaRole.Button, new() { Name = "Duplizieren …", Exact = true })).ToBeFocusedAsync();
                await TasteAsync("Tab");
                await Assertions.Expect(NaechstesKopfelement()).ToBeFocusedAsync();
                break;
            case Suchschliessweg.KlickDaneben:
                await seite.Mouse.ClickAsync(900, 600);
                break;
            case Suchschliessweg.Kontoknopf:
                await seite.Locator("#kontoknopf").ClickAsync();
                await Assertions.Expect(seite.GetByRole(AriaRole.Menuitem, new() { Name = "Passwort ändern" })).ToBeFocusedAsync();
                break;
            case Suchschliessweg.Escape:
                await TasteAsync("Escape");
                await UmschalterHatFokusAsync();
                break;
            case Suchschliessweg.EnterAufOption:
                await Suche.FocusAsync();
                await TasteAsync("Enter");
                await UmschalterHatFokusAsync();
                break;
            case Suchschliessweg.KlickAufOption:
                await Popover.GetByRole(AriaRole.Option, new() { Name = "Entwicklung", Exact = true }).ClickAsync();
                await UmschalterHatFokusAsync();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(weg), weg, null);
        }

        await IstGeschlossenAsync();
    }

    public Task AntworteAufSucheAsync(Func<string, int, IRoute, Task> antworte) =>
        seite.RouteAsync(Sammlungsadresse, route =>
        {
            var adresse = new Uri(route.Request.Url);
            var abfrage = System.Web.HttpUtility.ParseQueryString(adresse.Query);
            var text = abfrage["q"];
            var seite = abfrage["seite"];
            if (text is null || seite is null)
            {
                throw new InvalidOperationException("Die Boardsuche muss Suchtext und Seite anfragen.");
            }

            var seitenzahl = int.Parse(seite, System.Globalization.CultureInfo.InvariantCulture);
            return antworte(text, seitenzahl, route);
        });

    public static Task AntworteMitEntwicklungAsync(IRoute route, bool weiter = false) => route.FulfillAsync(new()
    {
        Status = 200,
        Json = new { boards = new[] { new { slug = "entwicklung", titel = "Entwicklung" } }, weiter }
    });

    public static Task AntworteOhneTrefferAsync(IRoute route) => route.FulfillAsync(new()
    {
        Status = 200,
        Json = new { boards = Array.Empty<object>(), weiter = false }
    });

    public Task<string> FokuszielAsync() => seite.EvaluateAsync<string>("document.activeElement.id");

    public Task WarteAufBrowserNachNetzantwortAsync() => seite.EvaluateAsync("""
        async () => {
          await fetch('/api/instanz');
          await new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)));
        }
        """);

    public Task LoeseAntwortenAsync() => seite.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.Wait });

    public async Task PruefeAusgangUndSchliesswegAsync(Suchausgang ausgang, Suchschliessweg weg)
    {
        var alteAnfrage = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var antwortFreigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var ersteAntwortFehlt = true;
        await AntworteAufSucheAsync(async (text, seitenzahl, route) =>
        {
            var istVerspaetet = text == "e" || seitenzahl == 2;
            if (istVerspaetet)
            {
                alteAnfrage.TrySetResult();
                await antwortFreigabe.Task;
                await route.FulfillAsync(new()
                {
                    Status = 200,
                    Json = new { boards = new[] { new { slug = "gentest", titel = "Gentest" } }, weiter = false }
                });
                return;
            }

            if (text == "en" && ersteAntwortFehlt)
            {
                ersteAntwortFehlt = false;
                await AntworteMitSuchausgangAsync(ausgang, route);
                return;
            }

            await AntworteMitEntwicklungAsync(route, weiter: ausgang == Suchausgang.AntwortNachSchliessen);
        });

        try
        {
            await OeffneAsync();
            if (ausgang == Suchausgang.AeltereAntwort)
            {
                await SucheAsync("e");
                await alteAnfrage.Task.WaitAsync(TimeSpan.FromSeconds(5));
            }

            await SucheAsync("en");
            await PruefeSuchausgangAsync(ausgang);
            if (ausgang == Suchausgang.AeltereAntwort)
            {
                await LasseAlteAntwortAnkommenAsync(antwortFreigabe);
                await ZeigtBoardsAsync("Entwicklung");
                await SuchfeldHatFokusAsync();
            }

            if (ausgang == Suchausgang.AntwortNachSchliessen)
            {
                await ZweiteSeiteAnfordernAsync();
                await alteAnfrage.Task.WaitAsync(TimeSpan.FromSeconds(5));
            }

            await VerlasseAsync(weg);
            if (ausgang == Suchausgang.AntwortNachSchliessen)
            {
                var fokusNachSchliessen = await FokuszielAsync();
                await LasseAlteAntwortAnkommenAsync(antwortFreigabe);
                await IstGeschlossenAsync();
                Assert.That(await FokuszielAsync(), Is.EqualTo(fokusNachSchliessen));
            }

            await OeffneAsync();
            Assert.That(await SuchfeldIstAnklickbarAsync(), Is.True);
        }
        finally
        {
            antwortFreigabe.TrySetResult();
            await LoeseAntwortenAsync();
        }
    }

    private static Task AntworteMitSuchausgangAsync(Suchausgang ausgang, IRoute route) => ausgang switch
    {
        Suchausgang.KeineTreffer => AntworteOhneTrefferAsync(route),
        Suchausgang.Serverfehler => route.FulfillAsync(new() { Status = 503 }),
        Suchausgang.Netzabbruch => route.AbortAsync("connectionfailed"),
        Suchausgang.AntwortNachSchliessen => AntworteMitEntwicklungAsync(route, weiter: true),
        Suchausgang.Treffer or Suchausgang.AeltereAntwort => AntworteMitEntwicklungAsync(route),
        _ => throw new ArgumentOutOfRangeException(nameof(ausgang), ausgang, null)
    };

    private async Task PruefeSuchausgangAsync(Suchausgang ausgang)
    {
        if (ausgang == Suchausgang.KeineTreffer)
        {
            await ZeigtHinweisAsync("Keine Treffer");
            await SuchfeldHatFokusAsync();
            await SucheAsync("neuer Treffer");
        }
        if (ausgang is Suchausgang.Serverfehler or Suchausgang.Netzabbruch)
        {
            await ZeigtHinweisAsync("Suche fehlgeschlagen");
            await SuchfeldHatFokusAsync();
            await TasteAsync("Tab");
            await Assertions.Expect(Erneut).ToBeFocusedAsync();
            await TasteAsync("Enter");
        }

        await ZeigtBoardsAsync("Entwicklung");
        await ZeigtHinweisAsync("1 Treffer angezeigt");
        await SuchfeldHatFokusAsync();
    }

    private async Task LasseAlteAntwortAnkommenAsync(TaskCompletionSource antwortFreigabe)
    {
        var antwort = seite.WaitForResponseAsync(Sammlungsadresse);
        antwortFreigabe.TrySetResult();
        await antwort;
        await WarteAufBrowserNachNetzantwortAsync();
    }

    private ILocator NaechstesKopfelement() => seite.Locator("#hauptnavigation :is(a,button):visible").First;
}

public sealed record Ansicht(int Breite, int Hoehe, bool IstTouch)
{
    public Darstellung Darstellung => new(IstTouch, false);

    public override string ToString()
    {
        var geraet = "desktop";
        if (IstTouch)
        {
            geraet = "touch";
        }

        return $"{Breite}x{Hoehe} {geraet}";
    }
}

internal sealed record Wischergebnis(double ListeScrollTop, double SeiteScrollY, double PopoverObenVorher, double PopoverObenNachher);

internal sealed record Positionen(double ListeMitteX, double ListeMitteY, double ListeScrollTop, double SeiteScrollY, double PopoverOben);
