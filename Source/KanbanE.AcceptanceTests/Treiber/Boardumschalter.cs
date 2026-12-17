using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

public enum Verlassen
{
    Tab,
    KlickDaneben,
    Kontoknopf,
    Escape
}

public enum Anlegeausgang
{
    Angelegt,
    AdresseVergeben,
    TitelUngueltig,
    Netzabbruch,
    Fristablauf
}

internal sealed class Boardumschalter(IPage seite)
{
    private const string Pfad = "**/api/boards";
    private const string LiesKopffokus = """
        () => {
            const aktiv = document.activeElement;
            const stil = getComputedStyle(aktiv);
            if (aktiv.matches(":focus-visible") && stil.outlineStyle !== "none" && parseFloat(stil.outlineWidth) >= 2) {
                return aktiv.id + ":sichtbar";
            }
            return aktiv.id || aktiv.tagName;
        }
        """;
    private ILocator Umschalter => seite.Locator("#board-umschalter");
    private ILocator Titel => seite.Locator("#board-titel");
    private ILocator Meldung => seite.Locator("#board-fehler");
    private ILocator Anlegen => seite.Locator("#board-absenden");

    public Task ZeigtAktuellAsync(string titel) => Assertions.Expect(Umschalter).ToHaveTextAsync(titel);

    public async Task ZeigtAngelegtAsync(string titel)
    {
        await Assertions.Expect(Umschalter).ToBeFocusedAsync();
        await Assertions.Expect(Umschalter).ToHaveAccessibleNameAsync($"Board-Umschalter: {titel}");
        await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync($"Board „{titel}“ angelegt.");
        await Assertions.Expect(Titel).ToBeHiddenAsync();
    }

    public async Task OeffneAnlegenAsync(string titel)
    {
        await Umschalter.ClickAsync(new() { Timeout = 3000 });
        var boardAnlegen = seite.GetByRole(AriaRole.Button, new() { Name = "Board anlegen", Exact = true });
        await Assertions.Expect(seite.GetByRole(AriaRole.Combobox, new() { Name = "Board suchen" })).ToBeFocusedAsync();
        await boardAnlegen.ClickAsync();
        await Assertions.Expect(Titel).ToBeFocusedAsync();
        await Assertions.Expect(seite.GetByRole(AriaRole.Dialog, new() { Name = "Board anlegen" })).ToBeVisibleAsync();
        await Titel.FillAsync(titel);
    }

    public Task TitelIstFokussiertAsync() => Assertions.Expect(Titel).ToBeFocusedAsync();

    public ILocator Titelfeld => Titel;

    public Task TitelIstAsync(string titel) => Assertions.Expect(Titel).ToHaveValueAsync(titel);

    public Task SendeAsync() => Titel.PressAsync("Enter");

    public async Task SendeErfolgreichUndVerlasseMitTabAsync()
    {
        await BeobachteKopfwechselAsync(Kopfselektor(Kopfziel.Board));
        var antwort = await seite.RunAndWaitForResponseAsync(
            () => SendeUndVerlasseDasPopoverAsync(Verlassen.Tab, Anlegeausgang.Angelegt, PruefeTastaturfokusAufBoardAsync),
            antwort => antwort.Request.Method == "POST" && new Uri(antwort.Url).AbsolutePath == "/api/boards");
        Assert.That(antwort.Status, Is.EqualTo((int)System.Net.HttpStatusCode.Created));
    }

    private Task PruefeTastaturfokusAufBoardAsync() => PruefeSichtbarenKopffokusAsync(Kopfselektor(Kopfziel.Board));

    public async Task PruefeFokusNachAnlegenAsync(bool prueftLadephase)
    {
        var messung = await seite.EvaluateAsync<string[]>("""
            () => [window.kopfwechsel.sofort, window.kopfwechsel.imLadebild, window.kopfwechsel.uebergabe]
            """);
        var geladen = await SichtbarerKopffokusAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(messung[0], Is.EqualTo("board-umschalter:sichtbar"), "Sofort nach dem Wechsel durch 201");
            if (prueftLadephase)
            {
                Assert.That(messung[1], Is.EqualTo("laedt:board-umschalter:sichtbar"), "Im verzögerten Ladebild");
            }

            Assert.That(geladen, Is.EqualTo("board-umschalter:sichtbar"), "Nach geladener Sicht");
            Assert.That(messung[2], Is.EqualTo("board-umschalter"), "Direkte Übergabe vor dem Ausblenden");
        }
    }

    public async Task SetzeTastaturfokusImKopfAsync(Kopfziel kopfziel)
    {
        await OeffneBoardsMitDemUmschalterAsync();
        await seite.Keyboard.PressAsync("Escape");
        await Assertions.Expect(Umschalter).ToBeFocusedAsync();
        var tabSchritte = kopfziel switch
        {
            Kopfziel.Board => 1,
            Kopfziel.Mehr => 2,
            Kopfziel.Rechte => 3,
            Kopfziel.Konto => 4,
            Kopfziel.Info => 5,
            _ => throw new ArgumentOutOfRangeException(nameof(kopfziel))
        };
        for (var schritt = 0; schritt < tabSchritte; schritt++)
        {
            await seite.Keyboard.PressAsync("Tab");
        }

        var selektor = Kopfselektor(kopfziel);
        await PruefeSichtbarenKopffokusAsync(selektor);
        await BeobachteKopfwechselAsync(selektor);
    }

    public Task WechsleImVerlaufAsync(bool zurueck)
    {
        if (zurueck)
        {
            return seite.GoBackAsync();
        }

        return seite.GoForwardAsync();
    }

    public async Task PruefeFokusNachVerlaufswechselAsync(Kopfziel kopfziel)
    {
        var ziel = "#board-umschalter";
        if (kopfziel is Kopfziel.Konto or Kopfziel.Mehr)
        {
            ziel = Kopfselektor(kopfziel);
        }

        var sofort = await seite.EvaluateAsync<string>("() => window.kopfwechsel.sofort");
        Assert.That(sofort, Is.EqualTo($"{ziel[1..]}:sichtbar"), "Sofort beim Verlaufswechsel");
        await PruefeSichtbarenKopffokusAsync(ziel);
        if (kopfziel is not (Kopfziel.Konto or Kopfziel.Mehr))
        {
            var uebergabe = await seite.EvaluateAsync<string>("() => window.kopfwechsel.uebergabe");
            Assert.That(uebergabe, Is.EqualTo(ziel[1..]), "Direkte Übergabe vor dem Ausblenden");
        }
    }

    private static string Kopfselektor(Kopfziel ziel) => ziel switch
    {
        Kopfziel.Board => "#zum-board",
        Kopfziel.Mehr => "#mehr",
        Kopfziel.Rechte => "#rechte-link",
        Kopfziel.Konto => "#kontoknopf",
        Kopfziel.Info => "#info-knopf",
        _ => throw new ArgumentOutOfRangeException(nameof(ziel))
    };

    private async Task PruefeSichtbarenKopffokusAsync(string selektor)
    {
        var fokus = await SichtbarerKopffokusAsync();
        Assert.That(fokus, Is.EqualTo($"{selektor[1..]}:sichtbar"));
    }

    private Task<string> SichtbarerKopffokusAsync() => seite.EvaluateAsync<string>(LiesKopffokus);

    private Task BeobachteKopfwechselAsync(string selektor) => seite.EvaluateAsync(
        $$"""
        kopfziel => {
            const liesKopffokus = {{LiesKopffokus}};
            const messung = { sofort: "", imLadebild: "", uebergabe: "" };
            window.kopfwechsel = messung;
            const quelle = document.querySelector(kopfziel);
            const merkeUebergabe = ereignis => {
                if (ereignis.target === quelle) {
                    messung.uebergabe = ereignis.relatedTarget?.id || "kein Ziel";
                    quelle.removeEventListener("focusout", merkeUebergabe);
                }
            };
            quelle.addEventListener("focusout", merkeUebergabe);
            window.addEventListener("hashchange", () => {
                messung.sofort = liesKopffokus();
                quelle.removeEventListener("focusout", merkeUebergabe);
                requestAnimationFrame(() => {
                    const ladezustand = document.getElementById("board-bereich").dataset.zustand;
                    messung.imLadebild = ladezustand + ":" + liesKopffokus();
                });
            }, { once: true });
        }
        """, selektor);

    public async Task AdresseIstAsync(string slug)
    {
        await Assertions.Expect(seite).ToHaveURLAsync(new System.Text.RegularExpressions.Regex($"#/board/{slug}$"));
    }

    public async Task ZeigtFehlerAsync(string text, string titel, bool fokusImFeld)
    {
        await Assertions.Expect(Meldung).ToHaveTextAsync(text);
        await Assertions.Expect(Meldung).ToBeVisibleAsync();
        await Assertions.Expect(Titel).ToHaveValueAsync(titel);
        await Assertions.Expect(Anlegen).ToBeEnabledAsync();
        if (fokusImFeld)
        {
            await Assertions.Expect(Titel).ToBeFocusedAsync();
            return;
        }

        await Assertions.Expect(Meldung).ToBeFocusedAsync();
    }

    public async Task BrichAbAsync(bool mitEscape)
    {
        if (mitEscape)
        {
            await seite.Keyboard.PressAsync("Escape");
        }
        else
        {
            await seite.GetByRole(AriaRole.Button, new() { Name = "Abbrechen" }).ClickAsync();
        }

        await Assertions.Expect(Titel).ToBeHiddenAsync();
        await Assertions.Expect(Umschalter).ToBeFocusedAsync();
    }

    public async Task PruefeTabfolgeAsync()
    {
        await seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(Anlegen).ToBeFocusedAsync();
        await seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(seite.GetByRole(AriaRole.Button, new() { Name = "Abbrechen" })).ToBeFocusedAsync();
        await seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(NaechstesKopfelement()).ToBeFocusedAsync();
        await Assertions.Expect(Titel).ToBeHiddenAsync();
    }

    public Task SetzeBreiteAsync(int breite) => seite.SetViewportSizeAsync(breite, 800);

    public Task SetzeSchmalenViewportAsync() => SetzeBreiteAsync(320);

    // Kopfzeile bei schmaler Breite: jedes Bedienelement liegt mit seinem Mittelpunkt im Fenster, wird dort nicht überdeckt und ist mindestens so breit wie die Zielgröße.
    public async Task<IReadOnlyList<string>> UnerreichbareKopfelementeAsync()
    {
        var unerreichbar = new List<string>();
        var auswahlImKopf = new List<string> { "#board-umschalter", "#kontoknopf" };
        var verwaltungStehtImKopf = await seite.EvaluateAsync<bool>("() => innerWidth >= 600");
        if (verwaltungStehtImKopf)
        {
            auswahlImKopf.AddRange(["#zum-board", "#mehr", "#rechte-link", "#info-knopf"]);
        }
        else
        {
            auswahlImKopf.Add("#mobilmenue");
        }
        foreach (var auswahl in auswahlImKopf)
        {
            await Assertions.Expect(seite.Locator(auswahl)).ToBeVisibleAsync();
            if (!await TrifftMittelpunktAsync(auswahl) || !await IstMindestensZielgrossAsync(auswahl))
            {
                unerreichbar.Add(auswahl);
            }
        }

        return unerreichbar;
    }

    public Task<bool> SeiteScrolltNichtQuerAsync() => seite.EvaluateAsync<bool>(
        "() => document.documentElement.scrollWidth === document.documentElement.clientWidth");

    public Task<string> VermesseKopfzeileAsync() => seite.EvaluateAsync<string>("""
        () => {
            const wurzel = document.documentElement;
            const kopfeintraege = document.querySelectorAll(".kz .z1, #board-umschalter, #hauptnavigation > *, #rechte-link, #info-knopf, #kontoknopf");
            const breiten = [...kopfeintraege].map(element => {
                const breite = element.getBoundingClientRect().width;
                return `${element.id || "Marke"}: ${breite}px`;
            });
            return `Seite: ${wurzel.scrollWidth}px / Fenster: ${wurzel.clientWidth}px; ${breiten.join(", ")}`;
        }
        """);

    public async Task PruefeWegeZurVerwaltungAsync(bool mobil)
    {
        var anker = seite.Locator("#hauptnavigation button:visible");
        var info = seite.GetByRole(AriaRole.Button, new() { Name = "Info", Exact = true });
        if (mobil) await Assertions.Expect(info).ToBeHiddenAsync();
        else await Assertions.Expect(info).ToBeVisibleAsync();
        foreach (var (name, seitenadresse) in new[] { ("Einrichten", "allgemein"), ("Rechte", "rechte") })
        {
            var kopflink = seite.GetByRole(AriaRole.Link, new() { Name = name, Exact = true });
            var adresse = $"#/board/entwicklung/{seitenadresse}";
            await seite.Locator("#kontoknopf").TapAsync();
            await Assertions.Expect(seite.Locator("#kontomenue").GetByText(name)).ToHaveCountAsync(0);
            await seite.Keyboard.PressAsync("Escape");
            if (!mobil && name == "Rechte")
            {
                await Assertions.Expect(kopflink).ToHaveAttributeAsync("href", adresse);
                continue;
            }
            await Assertions.Expect(kopflink).ToHaveCountAsync(0);
            await anker.TapAsync();
            if (mobil) await Assertions.Expect(seite.GetByRole(AriaRole.Menuitem, new() { Name = "Info" })).ToBeVisibleAsync();
            var eintrag = seite.GetByRole(AriaRole.Menuitem, new() { Name = name });
            await Assertions.Expect(eintrag).ToHaveAttributeAsync("href", adresse);
            await eintrag.TapAsync();
            await Assertions.Expect(seite).ToHaveURLAsync(new System.Text.RegularExpressions.Regex(adresse + "$"));
            await Assertions.Expect(anker).ToHaveAttributeAsync("aria-expanded", "false");
            await new Boardsicht(seite).WechsleZurAdresseAsync("#/board/entwicklung");
            await new Boardsicht(seite).ZeigtTitelAsync("Entwicklung");
        }
    }

    public async Task PruefeVerwaltungsseitenAmHandyAsync(bool istVerwaltung)
    {
        var boardsicht = new Boardsicht(seite);
        foreach (var breite in new[] { 320, 360 })
        {
            await SetzeBreiteAsync(breite);
            await boardsicht.WechsleZurAdresseAsync("#/board/entwicklung");
            await boardsicht.ZeigtTitelAsync("Entwicklung");
            await PruefeGestaltDerKopfzieleAsync();
            await PruefeMenueRechteAsync(istVerwaltung);
            foreach (var (adresse, geladen, abgewiesen) in new[]
            {
                ("allgemein", "#allgemein-formular", "#allgemein-zum-board"),
                ("rechte", "#rechte-bereich", "#rechte-sperre")
            })
            {
                await boardsicht.WechsleZurAdresseAsync($"#/board/entwicklung/{adresse}");
                var bereit = geladen;
                if (!istVerwaltung) bereit = abgewiesen;
                await Assertions.Expect(seite.Locator(bereit)).ToBeVisibleAsync();
                await PruefeGestaltDerKopfzieleAsync();
            }
        }
    }

    private async Task PruefeMenueRechteAsync(bool istVerwaltung)
    {
        var anker = seite.Locator("#mobilmenue");
        await anker.TapAsync();
        var menue = seite.Locator("#aktionsmenue");
        await Assertions.Expect(menue).ToBeVisibleAsync();
        var verwaltungslinks = menue.Locator("[href$='/allgemein'],[href$='/rechte']");
        if (istVerwaltung)
        {
            await Assertions.Expect(verwaltungslinks).ToHaveCountAsync(2);
            await seite.Keyboard.PressAsync("ArrowDown");
            await Assertions.Expect(verwaltungslinks.First).ToBeFocusedAsync();
            await seite.Keyboard.PressAsync("End");
            await Assertions.Expect(verwaltungslinks.Last).ToBeFocusedAsync();
        }
        else
        {
            await Assertions.Expect(verwaltungslinks).ToHaveCountAsync(0);
        }
        await seite.Keyboard.PressAsync("Escape");
        await Assertions.Expect(anker).ToBeFocusedAsync();
    }

    private async Task PruefeGestaltDerKopfzieleAsync()
    {
        var fehler = await seite.Locator(".kz").EvaluateAsync<string[]>("""
            kopf => {
                const ziele = [...kopf.querySelectorAll("a[href],button")].filter(ziel => ziel.checkVisibility());
                if (ziele.length === 0) return ["Keine Kopfziele gefunden"];
                return ziele.filter(ziel => {
                    const rect = ziel.getBoundingClientRect();
                    const getroffen = document.elementFromPoint(rect.x + rect.width / 2, rect.y + rect.height / 2);
                    return rect.width < 44 || rect.height < 44 || !ziel.contains(getroffen);
                }).map(ziel => ziel.id || ziel.textContent);
            }
            """);
        Assert.That(fehler, Is.Empty, string.Join("; ", fehler));
        Assert.That(await SeiteScrolltNichtQuerAsync(), Is.True, await VermesseKopfzeileAsync());
    }

    private Task<bool> IstMindestensZielgrossAsync(string auswahl) => seite.Locator(auswahl).EvaluateAsync<bool>("""
        element => element.getBoundingClientRect().width >=
            parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--kd-ziel'))
        """);

    public async Task OeffneBoardsMitDemUmschalterAsync()
    {
        await Umschalter.ClickAsync(new() { Timeout = 3000 });
        await Assertions.Expect(seite.GetByRole(AriaRole.Dialog, new() { Name = "Boards" })).ToBeVisibleAsync();
        await Assertions.Expect(seite.GetByRole(AriaRole.Combobox, new() { Name = "Board suchen" })).ToBeFocusedAsync();
    }

    public async Task ZeigtDenAnmeldenamenAlsKontoknopfNameUndErsteZeileImKontomenueAsync(string anmeldename)
    {
        var knopf = seite.Locator("#kontoknopf");
        await Assertions.Expect(knopf).ToHaveAccessibleNameAsync($"Konto von {anmeldename}");
        await knopf.ClickAsync(new() { Timeout = 3000 });
        await Assertions.Expect(seite.Locator("#kontomenue > :first-child")).ToHaveTextAsync(anmeldename);
        var ersterEintrag = seite.Locator("#kontomenue [role=menuitem]:visible").First;
        await Assertions.Expect(ersterEintrag).ToBeFocusedAsync();
        Assert.That(await TrifftMittelpunktAsync("#kontomenue > :first-child"), Is.True, "Der Anmeldename im Kontomenü ist verdeckt");
        Assert.That(await TrifftMittelpunktAsync("#abmelden"), Is.True, "„Abmelden“ ist verdeckt");
    }

    // Die sichtbare Beschriftung des Kontoknopfs: bei einem Namen über 24 Zeichen genau 24 Zeichen plus „…“, bei höchstens 24 unverändert; zugänglicher Name und erste Menüzeile bleiben vollständig.
    public async Task ZeigtDenNamenGekuerztAufHoechstens24ZeichenAsync(string anmeldename)
    {
        var knopf = seite.Locator("#kontoknopf");
        await Assertions.Expect(knopf).ToHaveAccessibleNameAsync($"Konto von {anmeldename}");
        var beschriftung = await seite.Locator("#kontoname").EvaluateAsync<System.Text.Json.JsonElement>("""
            element => {
                const text = element.firstChild ? element.firstChild.textContent : "";
                const grenze = element.getBoundingClientRect().right + 0.5;
                const zeichen = document.createRange();
                let sichtbar = 0;
                for (let i = 0; i < text.length; i++) {
                    zeichen.setStart(element.firstChild, i);
                    zeichen.setEnd(element.firstChild, i + 1);
                    if (text[i] !== "…" && zeichen.getBoundingClientRect().right <= grenze) { sichtbar++; }
                }
                return { text: text, sichtbar: sichtbar };
            }
            """);
        var text = beschriftung.GetProperty("text").GetString()!;
        var sichtbar = beschriftung.GetProperty("sichtbar").GetInt32();
        var erwartet = anmeldename.Length <= 24 ? anmeldename : anmeldename[..24] + "…";
        Assert.That(text, Is.EqualTo(erwartet), "Beschriftung des Kontoknopfs");
        Assert.That(sichtbar, Is.LessThanOrEqualTo(24), "sichtbare Namenszeichen");
        if (anmeldename.Length <= 24 && anmeldename.All(zeichen => zeichen == 'i'))
        {
            Assert.That(sichtbar, Is.EqualTo(anmeldename.Length), "kurzer Name bleibt vollständig sichtbar");
        }

        await knopf.ClickAsync(new() { Timeout = 3000 });
        await Assertions.Expect(seite.Locator("#kontomenue > :first-child")).ToHaveTextAsync(anmeldename);
        await Assertions.Expect(seite.Locator("#kontomenue")).ToHaveAttributeAsync("aria-label", $"Konto von {anmeldename}");
    }

    public Task<bool> MeldungPasstInViewportAsync() => Meldung.EvaluateAsync<bool>("""
        element => {
            const wurzel = document.documentElement;
            const text = document.createRange();
            text.selectNodeContents(element);
            return wurzel.clientWidth === 320 && wurzel.scrollWidth === wurzel.clientWidth &&
                [...text.getClientRects()].every(rect => rect.left >= 0 && rect.right <= 320);
        }
        """);

    public Task AntworteMitAblehnungAsync() => seite.RouteAsync(Pfad,
        route => route.FulfillAsync(new() { Status = 415, Json = new { fehler = "anfrage.kein-json" } }));

    public Task UnterbrichNetzAsync() => seite.RouteAsync(Pfad, route => route.AbortAsync("connectionfailed"));

    public async Task<int> PruefeFristUndEinmaligesSendenAsync()
    {
        var ersteAnfrage = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var antworte = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var anfragen = 0;
        var beginn = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        await seite.Clock.InstallAsync(new() { TimeDate = beginn });
        await seite.RouteAsync(Pfad, async route =>
        {
            Interlocked.Increment(ref anfragen);
            ersteAnfrage.TrySetResult();
            await antworte.Task;
            await route.FulfillAsync(new() { Status = 201, Json = new { slug = "verspaetet", titel = "Verspätet" } });
        });
        try
        {
            await seite.Clock.PauseAtAsync(beginn.AddMinutes(1));
            await SendeAsync();
            await ersteAnfrage.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await SendeAsync();
            var region = seite.Locator("#board-ansage");
            await Assertions.Expect(region).ToHaveTextAsync("Board wird angelegt …");
            await Assertions.Expect(seite.Locator("#board-anlegen")).ToHaveAttributeAsync("aria-busy", "true");
            await Assertions.Expect(Anlegen).ToBeDisabledAsync();
            await Assertions.Expect(Anlegen).ToHaveTextAsync("Wird angelegt …");
            await Assertions.Expect(seite.GetByRole(AriaRole.Button, new() { Name = "Abbrechen" })).ToBeDisabledAsync();
            await Assertions.Expect(Titel).ToHaveAttributeAsync("readonly", "");
            await seite.Clock.RunForAsync(14999);
            await Assertions.Expect(Anlegen).ToBeDisabledAsync();
            await seite.Clock.RunForAsync(1);
            await Assertions.Expect(Anlegen).ToBeEnabledAsync();
            await Assertions.Expect(region).ToHaveTextAsync("");
            return Volatile.Read(ref anfragen);
        }
        finally
        {
            antworte.TrySetResult();
            await seite.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.Wait });
            await seite.Clock.ResumeAsync();
        }
    }

    public async Task SendeUndVerlasseDasPopoverAsync(Verlassen weg, Anlegeausgang ausgang, Func<Task>? vorFreigabe = null)
    {
        var gestartet = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var beginn = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        if (ausgang == Anlegeausgang.Fristablauf)
        {
            await seite.Clock.InstallAsync(new() { TimeDate = beginn });
        }

        await seite.RouteAsync(Pfad, async route =>
        {
            gestartet.TrySetResult();
            await frei.Task;
            await BeendeAnfrageAsync(route, ausgang);
        });
        try
        {
            if (ausgang == Anlegeausgang.Fristablauf)
            {
                await seite.Clock.PauseAtAsync(beginn.AddMinutes(1));
            }

            await SendeAsync();
            await gestartet.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await VerlasseDasPopoverAsync(weg);
            if (vorFreigabe is not null)
            {
                await vorFreigabe();
            }

            if (ausgang == Anlegeausgang.Fristablauf)
            {
                await seite.Clock.RunForAsync(15000);
            }
            else
            {
                frei.TrySetResult();
            }
        }
        finally
        {
            frei.TrySetResult();
            if (ausgang == Anlegeausgang.Fristablauf)
            {
                await seite.Clock.ResumeAsync();
            }
        }
    }

    private static async Task BeendeAnfrageAsync(IRoute route, Anlegeausgang ausgang)
    {
        try
        {
            switch (ausgang)
            {
                case Anlegeausgang.Netzabbruch or Anlegeausgang.Fristablauf:
                    await route.AbortAsync("connectionfailed");
                    break;
                default:
                    await route.ContinueAsync();
                    break;
            }
        }
        catch (PlaywrightException)
        {
            // Die Anfrage wurde von der Seite schon abgebrochen (Frist); nichts mehr zu beenden.
        }
    }

    private async Task VerlasseDasPopoverAsync(Verlassen weg)
    {
        if (weg == Verlassen.Escape)
        {
            await seite.Keyboard.PressAsync("Escape");
            await Assertions.Expect(Titel).ToBeVisibleAsync();
            return;
        }

        if (weg == Verlassen.Kontoknopf)
        {
            await seite.Locator("#kontoknopf").ClickAsync();
            await PruefeKontofokusAsync("Passwort ändern");
        }
        else if (weg == Verlassen.Tab)
        {
            // Titel, Anlegen und Abbrechen bleiben während der Anfrage in der Tab-Reihenfolge.
            for (var schritt = 0; schritt < 3; schritt++)
            {
                await seite.Keyboard.PressAsync("Tab");
            }
            await Assertions.Expect(NaechstesKopfelement()).ToBeFocusedAsync();
        }
        else
        {
            await seite.Mouse.ClickAsync(900, 600);
        }

        await Assertions.Expect(Titel).ToBeHiddenAsync();
    }

    public async Task BleibtMitTitelOffenAsync(string titel)
    {
        await Assertions.Expect(Titel).ToBeVisibleAsync();
        await Assertions.Expect(Titel).ToHaveValueAsync(titel);
        await Assertions.Expect(Titel).ToBeFocusedAsync();
    }

    public async Task ZeigtAusgangOhneFokusAsync(string text, string titel, bool neutral)
    {
        await Assertions.Expect(Meldung).ToHaveTextAsync(text);
        await Assertions.Expect(Meldung).ToBeVisibleAsync();
        await Assertions.Expect(Meldung).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(neutral ? @"\bneutral\b" : "^(?!.*neutral)"));
        await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync(text);
        await Assertions.Expect(Titel).ToHaveValueAsync(titel);
        await Assertions.Expect(Anlegen).ToBeEnabledAsync();
        await PruefeFokusNichtZurueckgeholtAsync();
    }

    public async Task ZeigtGeladenesBoardMitOffenemKontomenueAsync(string titel)
    {
        var ueberschrift = seite.GetByRole(AriaRole.Heading, new() { Level = 1, Name = titel, Exact = true });
        await Assertions.Expect(ueberschrift).ToBeAttachedAsync(new() { Timeout = BrowserLesefrist.AufgabeUndBoardInMillisekunden });
        // Erst die nachgeladene Anzahl beansprucht die volle Breite im Boardkopf.
        await Assertions.Expect(new Reservierungsansicht(seite).Zugang).ToHaveTextAsync("Reservierungen (0)");
        await Assertions.Expect(ueberschrift).ToBeVisibleAsync();
        await Assertions.Expect(ueberschrift).ToBeInViewportAsync(new() { Ratio = 1 });
        // Beim Boardwechsel verschwinden die Verwaltungslinks während des Ladens (R00082).
        await PruefeOffenesKontomenueAsync("Passwort ändern");
    }

    public async Task ZeigtAusgangUndOffenesKontomenueAsync()
    {
        await PruefeOffenesKontomenueAsync("Passwort ändern");
        Assert.That(await TrifftMittelpunktAsync("#board-fehler"), Is.True, "Der Ausgang ist verdeckt");
    }

    private async Task PruefeOffenesKontomenueAsync(string fokusziel)
    {
        await PruefeKontofokusAsync(fokusziel);
        foreach (var eintrag in new[] { "#passwort-aendern-link", "#keys-link", "#abmelden" })
        {
            await Assertions.Expect(seite.Locator(eintrag)).ToBeVisibleAsync();
            Assert.That(await TrifftMittelpunktAsync(eintrag), Is.True, $"{eintrag} ist verdeckt");
        }
    }

    private Task PruefeKontofokusAsync(string name) =>
        Assertions.Expect(seite.Locator("#kontomenue").GetByRole(AriaRole.Menuitem, new() { Name = name, Exact = true }))
            .ToBeFocusedAsync();

    private Task<bool> TrifftMittelpunktAsync(string auswahl) => seite.Locator(auswahl).EvaluateAsync<bool>("""
        element => {
            const rect = element.getBoundingClientRect();
            const ziel = document.elementFromPoint(rect.left + rect.width / 2, rect.top + rect.height / 2);
            return ziel !== null && element.contains(ziel);
        }
        """);

    public async Task ZeigtAngelegtOhneFokusAsync(string titel)
    {
        await ZeigtAktuellAsync(titel);
        await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync($"Board „{titel}“ angelegt.");
        await Assertions.Expect(Titel).ToBeHiddenAsync();
        await PruefeFokusNichtZurueckgeholtAsync();
    }

    private async Task PruefeFokusNichtZurueckgeholtAsync()
    {
        await Assertions.Expect(Umschalter).Not.ToBeFocusedAsync();
        await Assertions.Expect(Titel).Not.ToBeFocusedAsync();
        await Assertions.Expect(Meldung).Not.ToBeFocusedAsync();
    }

    public Task HebeAbfangenAufAsync() => seite.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.Wait });

    private ILocator NaechstesKopfelement() => seite.Locator("#hauptnavigation :is(a,button):visible").First;
}
