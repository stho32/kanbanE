using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Browser-Treiber des Abschnitts „Beschreibung“ im Aufgabenfenster (R00043, Artboard D0011 #beschreibung-*): kennt als einziger
// Selektoren, Rollen, Wortlaute der Knöpfe und den Pfad des Änderungswegs.
internal sealed class Beschreibungsabschnitt(IPage seite)
{
    private const string Aenderungsweg = "**/api/aufgaben/*";
    private readonly List<string> _dialoge = [];
    private bool _hoertAufDialoge;

    private ILocator Abschnitt => seite.Locator("#aufgabe-fenster section[data-abschnitt='beschreibung']");
    private ILocator Lesetext => Abschnitt.Locator(".beschr-lesetext");
    private ILocator Stift => Abschnitt.GetByRole(AriaRole.Button, new() { Name = "Beschreibung bearbeiten", Exact = true });
    private ILocator Feld => Abschnitt.GetByRole(AriaRole.Textbox, new() { Name = "Beschreibung (Markdown)", Exact = true });
    private ILocator Speichern => Abschnitt.Locator("#aufgabe-beschreibung-speichern");
    private ILocator Verwerfen => Abschnitt.Locator("#aufgabe-beschreibung-verwerfen");

    public async Task ZeigtStandAsync(int version) =>
        await Assertions.Expect(Abschnitt).ToHaveAttributeAsync("data-version",
            version.ToString(System.Globalization.CultureInfo.InvariantCulture),
            new() { Timeout = BrowserLesefrist.AufgabeUndBoardInMillisekunden });

    public async Task ZeigtLeerzustandAsync(bool mitStift)
    {
        await Assertions.Expect(Abschnitt.Locator(".beschr-leer")).ToHaveTextAsync("Noch keine Beschreibung.");
        var stifte = 0;
        if (mitStift)
        {
            stifte = 1;
        }

        await Assertions.Expect(Stift).ToHaveCountAsync(stifte);
    }

    public async Task<int> ElementeAsync(string selektor) => await Lesetext.Locator(selektor).CountAsync();

    public async Task<string> TextVonAsync(string selektor) => await Lesetext.Locator(selektor).First.EvaluateAsync<string>("element => element.textContent");

    public async Task<string> LesetextAsync() => await Lesetext.EvaluateAsync<string>("ziel => ziel.textContent");

    public async Task<string[]> LinksAsync() => await Lesetext.EvaluateAsync<string[]>(
        "ziel => Array.from(ziel.querySelectorAll('a')).map(a => [a.href, a.target, a.rel].join('|'))");

    // Elemente und Attribute des Abschnitts gegen die feste Liste aus A00083; gezählt werden Fehler und Elemente.
    public async Task<string[]> FremdeElementeUndAttributeAsync() => await Lesetext.EvaluateAsync<string[]>("""
        ziel => {
            const erlaubt = new Set("P BR H4 H5 H6 UL OL LI BLOCKQUOTE PRE CODE STRONG EM DEL HR A TABLE THEAD TBODY TR TH TD DIV SPAN".split(" "));
            const fehler = [];
            for (const element of ziel.querySelectorAll("*")) {
                if (!erlaubt.has(element.tagName)) fehler.push(element.tagName);
                const attribute = element.getAttributeNames().sort().join(",");
                const istLink = element.tagName === "A";
                const istHuelle = element.tagName === "DIV" && element.className === "md-tab";
                const istCodehuelle = element.tagName === "PRE";
                const istZusatz = element.tagName === "SPAN" && element.className === "nur-ansage" && element.parentElement.tagName === "A";
                const huelle = element.getAttribute("role") === "region" && element.getAttribute("tabindex") === "0"
                    && element.getAttribute("aria-label") === (istHuelle ? "Tabelle" : "Codeblock");
                const erwartet = istLink ? "href,rel,target" : istHuelle ? "aria-label,class,role,tabindex" : istCodehuelle ? "aria-label,role,tabindex"
                    : istZusatz ? "class" : "";
                if ((istHuelle || istCodehuelle) && !huelle) fehler.push(element.tagName + ":Hülle");
                if (attribute !== erwartet) fehler.push(element.tagName + ":" + attribute);
                if (!istLink) continue;
                const adresse = new URL(element.getAttribute("href"));
                const istSicher = ["http:", "https:"].includes(adresse.protocol) && adresse.hostname && !adresse.username
                    && element.target === "_blank" && element.relList.contains("noopener");
                if (!istSicher) fehler.push("Link:" + element.getAttribute("href"));
            }
            return fehler;
        }
        """);

    public async Task<int> AlleElementeAsync() => await Lesetext.EvaluateAsync<int>("ziel => ziel.querySelectorAll('*').length");

    public async Task<string> AuswahlUeberDenTextAsync() => await Lesetext.EvaluateAsync<string>("""
        ziel => {
            const bereich = document.createRange();
            bereich.selectNodeContents(ziel);
            const auswahl = window.getSelection();
            auswahl.removeAllRanges();
            auswahl.addRange(bereich);
            return auswahl.toString();
        }
        """);

    public async Task ZeigtMeldungAsync(string text) =>
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Alert)).ToHaveTextAsync(text);

    public async Task ZeigtStatusAsync(string text) =>
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Status).Filter(new() { HasText = text }))
            .ToHaveCountAsync(1, new() { Timeout = BrowserLesefrist.AufgabeUndBoardInMillisekunden });

    public async Task ZeigtAbschnittsfehlerAsync(string abschnitt) =>
        await Assertions.Expect(seite.Locator($"#aufgabe-fenster section[data-abschnitt='{abschnitt}'] [role=alert]"))
            .ToHaveTextAsync("Dieser Abschnitt konnte nicht angezeigt werden.");

    public async Task MeldeWerfendenAbschnittAnAsync() => await seite.EvaluateAsync("""
        () => window.kanbanE.aufgabenfenster.abschnitt({ name: "probe", reihenfolge: 5, zeige: () => { throw new Error("Probe"); } })
        """);

    public async Task LasseDenRendererWerfenAsync() => await seite.EvaluateAsync("() => { window.markdownHtml = () => { throw new Error('Probe'); }; }");

    // Der Info-Bereich liest seinen Stand erst, wenn der Ereignisstrom des Boards offen ist: danach kommt jede Meldung an.
    public async Task WarteBisDerStromOffenIstAsync() => await seite.WaitForFunctionAsync("""
        () => performance.getEntriesByType("resource").some(eintrag => /^\/api\/boards\/[^/]+\/info$/.test(new URL(eintrag.name).pathname))
        """);

    public Task WaehleDenStiftAsync() => Stift.ClickAsync();

    public async Task FokusLiegtAufDemStiftAsync() => await Assertions.Expect(Stift).ToBeFocusedAsync();

    public async Task FokusLiegtImFeldAsync() => await Assertions.Expect(Feld).ToBeFocusedAsync();

    public async Task FokusLiegtAufAsync(string knopf) =>
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Button, new() { Name = knopf, Exact = true })).ToBeFocusedAsync();

    public async Task<string> FeldwertAsync() => await Feld.InputValueAsync();

    public Task FokussiereDenStiftAsync() => Stift.FocusAsync();

    public async Task TabbtZumZweitenDokuLinkUeberBeideHuellenAsync()
    {
        await FokussiereDenStiftAsync();
        foreach (var fokus in new[] { "a:Limits (öffnet in einem neuen Tab)", "region:Tabelle",
            "a:Doku (öffnet in einem neuen Tab)", "region:Codeblock", "a:Doku (öffnet in einem neuen Tab)" })
        {
            await DrueckeAsync("Tab");
            Assert.That(await FokusAsync(), Is.EqualTo(fokus));
        }
        await ZeigtFokusAufZweitemDokuLinkAsync();
    }

    public Task ZeigtFokusAufZweitemDokuLinkAsync() => Assertions.Expect(
        Abschnitt.GetByRole(AriaRole.Link, new() { Name = "Doku (öffnet in einem neuen Tab)", Exact = true }).Nth(1))
        .ToBeFocusedAsync();

    // Rolle bzw. Element und Name des fokussierten Elements; „(unsichtbar)“, wenn kein Fokusrahmen gezeichnet ist, „(außerhalb)“ außerhalb des Fensters.
    public async Task<string> FokusAsync() => await seite.EvaluateAsync<string>("""
        () => {
            const element = document.activeElement;
            const art = element.getAttribute("role") || element.tagName.toLowerCase();
            const name = (element.getAttribute("aria-label") || element.textContent || "").trim().slice(0, 60);
            const istSichtbar = element.matches(":focus-visible") && getComputedStyle(element).outlineStyle !== "none";
            const istImFenster = document.getElementById("aufgabe-fenster").contains(element);
            return art + ":" + name + (istSichtbar ? "" : " (unsichtbar)") + (istImFenster ? "" : " (außerhalb)");
        }
        """);

    // Pfeiltasten scrollen weich: gewartet wird auf das Ergebnis (bis 2 s), nie eine feste Zeit.
    public async Task<int> WaagerechtGescrolltAsync()
    {
        try
        {
            await seite.WaitForFunctionAsync("() => document.activeElement.scrollLeft > 0", null, new() { Timeout = 2000 });
        }
        catch (TimeoutException)
        {
        }

        return await seite.EvaluateAsync<int>("() => Math.round(document.activeElement.scrollLeft)");
    }

    // Der Link öffnet einen neuen Tab; das Ziel beantwortet die Seite selbst, damit kein Netz nötig ist.
    public async Task<string> EnterOeffnetAsync()
    {
        await seite.Context.RouteAsync("https://example.org/**", route => route.FulfillAsync(new() { Body = "ok", ContentType = "text/plain" }));
        var neuerTab = await seite.Context.RunAndWaitForPageAsync(() => seite.Keyboard.PressAsync("Enter"));
        await neuerTab.WaitForLoadStateAsync();
        var adresse = neuerTab.Url;
        await neuerTab.CloseAsync();
        return adresse;
    }

    public async Task HaengeAnAsync(string text)
    {
        await Feld.FocusAsync();
        await seite.Keyboard.PressAsync("Control+End");
        await seite.Keyboard.InsertTextAsync(text);
    }

    public async Task FuegeEinAsync(string text)
    {
        await Feld.FocusAsync();
        await seite.Keyboard.PressAsync("Control+A");
        await seite.Keyboard.InsertTextAsync(text);
    }

    public Task DrueckeAsync(string taste) => seite.Keyboard.PressAsync(taste);

    public Task KlickeAsync(string knopf) => Abschnitt.GetByRole(AriaRole.Button, new() { Name = knopf, Exact = true }).ClickAsync();

    public Task DoppelklickeSpeichernAsync(bool force = false) => Speichern.DblClickAsync(new() { Force = force });

    public async Task ZaehlerZeigtAsync(string text) => await Assertions.Expect(Abschnitt.Locator("#aufgabe-beschreibung-zaehler")).ToHaveTextAsync(text);

    public async Task SpeichernIstGesperrtAsync(bool gesperrt)
    {
        if (gesperrt)
        {
            await Assertions.Expect(Speichern).ToBeDisabledAsync();
            return;
        }

        await Assertions.Expect(Speichern).ToBeEnabledAsync();
    }

    public async Task FeldIstGesperrtAsync() => await Assertions.Expect(Feld).ToHaveAttributeAsync("readonly", "");

    public async Task FeldIstOffenAsync() => await Assertions.Expect(Feld).Not.ToHaveAttributeAsync("readonly", "");

    public async Task VerwerfenIstGesperrtAsync(bool gesperrt)
    {
        if (gesperrt)
        {
            await Assertions.Expect(Verwerfen).ToBeDisabledAsync();
            return;
        }

        await Assertions.Expect(Verwerfen).ToBeEnabledAsync();
    }

    public Task KlickeSpeichernTrotzSperreAsync() => Speichern.ClickAsync(new() { Force = true });

    public Task KlickeVerwerfenTrotzSperreAsync() => Verwerfen.ClickAsync(new() { Force = true });

    public async Task KnoepfeHeissenAsync(string links, string rechts)
    {
        await Assertions.Expect(Verwerfen).ToHaveTextAsync(links);
        await Assertions.Expect(Speichern).ToHaveTextAsync(rechts);
    }

    public async Task ZeigtRueckfrageAsync() =>
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Group, new() { Name = "Entwurf verwerfen?" })).ToBeVisibleAsync();

    public async Task KeineRueckfrageAsync() =>
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Group, new() { Name = "Entwurf verwerfen?" })).ToHaveCountAsync(0);

    // Antworten des Änderungswegs um `millisekunden` verzögern oder durch einen Status bzw. Abbruch ersetzen; Lesen bleibt echt.
    public async Task VerzoegereDasSpeichernAsync(int millisekunden) => await seite.RouteAsync(Aenderungsweg, async route =>
    {
        if (route.Request.Method != "PATCH")
        {
            await route.FallbackAsync();
            return;
        }

        await Task.Delay(millisekunden);
        await route.ContinueAsync();
    });

    public async Task BeantworteDasSpeichernMitAsync(int status, string koerper) => await seite.RouteAsync(Aenderungsweg, async route =>
    {
        if (route.Request.Method != "PATCH")
        {
            await route.FallbackAsync();
            return;
        }

        if (status == 0)
        {
            await route.AbortAsync();
            return;
        }

        await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = koerper });
    });

    // Das Lesen der Aufgabe (Nachlesen nach 409) mit einem Status beantworten oder abbrechen (0); Speichern bleibt unberührt.
    public async Task BeantworteDasNachlesenMitAsync(int status) => await seite.RouteAsync(Aenderungsweg, async route =>
    {
        if (route.Request.Method != "GET")
        {
            await route.FallbackAsync();
            return;
        }

        if (status == 0)
        {
            await route.AbortAsync();
            return;
        }

        await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = "{}" });
    });

    public Task HebeUmleitungenAufAsync() => seite.UnrouteAllAsync();

    public void HoereAufDialoge()
    {
        if (_hoertAufDialoge)
        {
            return;
        }

        _hoertAufDialoge = true;
        seite.Dialog += async (_, dialog) =>
        {
            _dialoge.Add(dialog.Type);
            await dialog.AcceptAsync();
        };
    }

    public IReadOnlyList<string> Dialoge => _dialoge.ToArray();

    private readonly List<string> _fremdeAnfragen = [];

    public void BeobachteFremdeAnfragen(string ursprung)
    {
        seite.Request += (_, anfrage) =>
        {
            if (!anfrage.Url.StartsWith(ursprung, StringComparison.Ordinal))
            {
                _fremdeAnfragen.Add(anfrage.Url);
            }
        };
    }

    public IReadOnlyList<string> FremdeAnfragen => _fremdeAnfragen.ToArray();

    public async Task<string> BrowserspeicherUndAdresseAsync() =>
        await seite.EvaluateAsync<string>("() => JSON.stringify(localStorage) + JSON.stringify(sessionStorage) + document.title + location.href");

    // Auf genau diese Antwort warten, samt Körper, nie eine feste Zeit (Lehre aus I0099).
    public async Task WarteAufDieAntwortDesSpeichernsAsync()
    {
        var antwort = await seite.WaitForResponseAsync(antwort => antwort.Request.Method == "PATCH", new() { Timeout = 10_000 });
        await antwort.FinishedAsync();
    }

    public async Task<bool> ScrolltDasFensterWaagerechtAsync() => await seite.EvaluateAsync<bool>("""
        () => {
            const rolle = document.querySelector("#aufgabe-fenster .aufgabe-rolle");
            const fenster = document.getElementById("aufgabe-fenster");
            return rolle.scrollWidth > rolle.clientWidth + 1 || fenster.scrollWidth > fenster.clientWidth + 1;
        }
        """);

    public static bool IstPatch(string anfrage) => Regex.IsMatch(anfrage, "^PATCH /api/aufgaben/");
}
