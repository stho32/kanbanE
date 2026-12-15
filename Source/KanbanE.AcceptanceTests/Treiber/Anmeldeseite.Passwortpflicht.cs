using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Browser-Treiber der Pflichtseite „Neues Passwort festlegen“ (R00039, Artboard D0003 Abschnitt „Passwortpflicht“).
internal sealed partial class Anmeldeseite
{
    private const string Pflichtformular = "#passwortpflicht-formular";
    private static string[] EndzustaendeDerPflicht =>
    [
        "passwortpflicht-eingabe", "passwortpflicht-passwort-bisheriges-falsch", "passwortpflicht-passwort-zu-kurz",
        "passwortpflicht-passwort-zu-lang", "passwortpflicht-passwort-ungleich", "passwortpflicht-passwort-unveraendert",
        "passwortpflicht-nicht-geklappt", "angemeldet", "passwort-geaendert", "anmelden-nicht-geklappt", "anmelden"
    ];

    private readonly ConcurrentQueue<string> _apiAnfragen = new();
    private int _pflichtwechsel;

    public int Pflichtwechsel => Volatile.Read(ref _pflichtwechsel);

    public IReadOnlyList<string> ApiAnfragen => _apiAnfragen.ToArray();

    public void VergissApiAnfragen() => _apiAnfragen.Clear();

    // Baustein „meldet sich an und ersetzt das vergebene Passwort“ (B0439) für Browser-Fälle mit neu angelegten Benutzern.
    public async Task MeldeAnUndErsetzeDasVergebenePasswortAsync(string anmeldename, string vergebenes, string eigenes)
    {
        await MeldeAnAsync(anmeldename, vergebenes);
        await PruefePflichtseiteAsync(anmeldename);
        await TippePflichtAsync(vergebenes, eigenes, eigenes);
        await SendePflichtAsync();
        await WarteAufEinenDerZustaendeAsync(["angemeldet", "passwort-geaendert"]);
    }

    public async Task PruefePflichtseiteAsync(string anmeldename)
    {
        await WarteAufEinenDerZustaendeAsync(["passwortpflicht-eingabe"]);
        await Assertions.Expect(_seite.GetByRole(AriaRole.Heading, new() { Name = "Neues Passwort festlegen" })).ToBeVisibleAsync();
        await Assertions.Expect(_seite.GetByText("Dein Passwort hat der Superadmin vergeben. Ändere es jetzt.")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#pflichtname")).ToHaveTextAsync(anmeldename);
        await Assertions.Expect(_seite.Locator("#pflicht-abmelden")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#konto")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator("#board-wahl")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator("#hauptnavigation")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.GetByRole(AriaRole.Menuitem, new() { Name = "Passwort ändern" })).ToHaveCountAsync(0);
        await Assertions.Expect(_seite.Locator("#anmelden")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator("#board-bereich")).ToBeHiddenAsync();
    }

    public async Task TippePflichtAsync(string bisheriges, string neues, string wiederholung)
    {
        await _seite.Locator("#pflicht-bisheriges").FillAsync(bisheriges);
        await _seite.Locator("#pflicht-neues").FillAsync(neues);
        await _seite.Locator("#pflicht-wiederholung").FillAsync(wiederholung);
    }

    public async Task SendePflichtAsync()
    {
        await _seite.Locator($"{Pflichtformular} button[type=submit]").ClickAsync();
        await WarteAufEinenDerZustaendeAsync(EndzustaendeDerPflicht);
    }

    // Absenden per Tastatur: die Felder werden getippt, der Fokus wandert per Tab, Enter in der Passwortwiederholung sendet.
    public async Task SendePflichtPerEnterAsync(string bisheriges, string neues, string wiederholung)
    {
        await _seite.Locator("#pflicht-bisheriges").FocusAsync();
        await _seite.Keyboard.TypeAsync(bisheriges);
        await _seite.Keyboard.PressAsync("Tab");
        await _seite.Keyboard.PressAsync("Tab");
        await _seite.Keyboard.TypeAsync(neues);
        await _seite.Keyboard.PressAsync("Tab");
        await _seite.Keyboard.PressAsync("Tab");
        await _seite.Keyboard.TypeAsync(wiederholung);
        await Assertions.Expect(_seite.Locator("#pflicht-wiederholung")).ToBeFocusedAsync();
        await _seite.Keyboard.PressAsync("Enter");
        await WarteAufEinenDerZustaendeAsync(EndzustaendeDerPflicht);
    }

    public async Task SendePflichtDoppeltAsync()
    {
        await _seite.Locator($"{Pflichtformular} button[type=submit]").DblClickAsync();
        await _seite.Locator("#pflicht-wiederholung").PressAsync("Enter");
        await _seite.Locator("#pflicht-wiederholung").PressAsync("Enter");
    }

    public Task WarteAufPflichtendeAsync() => WarteAufEinenDerZustaendeAsync(EndzustaendeDerPflicht);

    public async Task PruefePflichteingabenAsync(string bisheriges, string neues, string wiederholung)
    {
        await Assertions.Expect(_seite.Locator("#pflicht-bisheriges")).ToHaveValueAsync(bisheriges);
        await Assertions.Expect(_seite.Locator("#pflicht-neues")).ToHaveValueAsync(neues);
        await Assertions.Expect(_seite.Locator("#pflicht-wiederholung")).ToHaveValueAsync(wiederholung);
        await Assertions.Expect(_seite.Locator("#passwortpflicht")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#anmelden")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator("#board-bereich")).ToBeHiddenAsync();
    }

    public async Task PruefePflichtfehlerAsync(string feld, string meldung)
    {
        var eingabe = _seite.Locator($"#pflicht-{feld}");
        await Assertions.Expect(eingabe).ToBeFocusedAsync();
        await Assertions.Expect(eingabe).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(eingabe).ToHaveAccessibleDescriptionAsync(new Regex(Regex.Escape(meldung)));
        // Leere Live-Regionen sind keine Ansagen. Eine zweite Meldung zählt auch außerhalb des Formulars.
        var meldungen = _seite.GetByRole(AriaRole.Alert).Filter(new() { HasTextRegex = new Regex(@"\S") });
        await Assertions.Expect(meldungen).ToHaveCountAsync(1);
        await Assertions.Expect(meldungen).ToHaveAttributeAsync("id", $"pflicht-{feld}-fehler");
        await Assertions.Expect(meldungen).ToContainTextAsync(meldung);
    }

    // Pflichtkopf in den drei Breiten: nur Marke, Anmeldename und „Abmelden“, nie die Instanzadresse.
    public async Task PruefePflichtkopfAsync(string anmeldename, params int[] breiten)
    {
        foreach (var breite in breiten)
        {
            await _seite.SetViewportSizeAsync(breite, 800);
            await Assertions.Expect(_seite.Locator("#kopfzusatz")).ToBeHiddenAsync();
            await Assertions.Expect(_seite.Locator("header.kz")).ToHaveTextAsync($"kanbanE {anmeldename} Abmelden", new() { UseInnerText = true });
        }

        await _seite.SetViewportSizeAsync(Seitenbreite.Breit.Breite, Seitenbreite.Breit.Hoehe);
    }

    public Task PruefeInstanzadresseImKopfAsync() => Assertions.Expect(_seite.Locator("#kopfzusatz")).ToBeVisibleAsync();

    public async Task PruefePflichtausfallAsync()
    {
        await WarteAufEinenDerZustaendeAsync(["passwortpflicht-nicht-geklappt"]);
        await Assertions.Expect(_seite.Locator("#pflicht-ausfall")).ToContainTextAsync("Die Passwortänderung hat nicht geklappt.");
        await Assertions.Expect(_seite.Locator("#pflicht-ausfall")).ToContainTextAsync("Bitte erneut versuchen.");
        await Assertions.Expect(_seite.Locator("#pflicht-ausfall")).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator($"{Pflichtformular} button[type=submit]")).ToBeEnabledAsync();
    }

    public async Task PruefePflichtSendetAsync()
    {
        await WarteAufEinenDerZustaendeAsync(["passwortpflicht-sendet"]);
        await Assertions.Expect(_seite.Locator($"{Pflichtformular} button[type=submit]")).ToBeDisabledAsync();
        await Assertions.Expect(_seite.Locator("#pflicht-bisheriges")).Not.ToBeEditableAsync();
    }

    // Antworten des Wechselwegs festlegen: Status mit Fehlercode, Abbruch oder durchreichen; optional erst nach einer Freigabe.
    public Task LassePflichtwechselAntwortenAsync(Task freigabe, int? status = null, string? fehler = null, bool abbruch = false) =>
        _seite.RouteAsync($"**{PasswortaenderungApi.Pfad}", async route =>
        {
            Interlocked.Increment(ref _pflichtwechsel);
            await freigabe;
            if (abbruch)
            {
                await route.AbortAsync();
                return;
            }

            if (status is int code)
            {
                var koerper = fehler is null ? "" : $$"""{"fehler":"{{fehler}}"}""";
                var koepfe = new Dictionary<string, string>();
                if (code == 429 || code == 503)
                {
                    koepfe["Retry-After"] = "5";
                }
                await route.FulfillAsync(new() { Status = code, ContentType = "application/json", Body = koerper, Headers = koepfe });
                return;
            }

            await route.ContinueAsync();
        });

    // Firefox und Safari räumen den Fokus eines ausgeblendeten Elements nicht von selbst: `document.activeElement` bleibt das
    // unsichtbare Feld, bis etwas anderes den Fokus nimmt oder `blur()` ihn löst. Chromium räumt ihn beim nächsten Stilneuaufbau.
    // Diese Browserart ist hier nicht installiert; der Init-Skript bildet ihr Verhalten nach, vor jeder Navigation der Seite.
    public Task EmuliereBrowserDerDenFokusEinesAusgeblendetenElementsBehaeltAsync() =>
        _seite.AddInitScriptAsync("""
            (() => {
              const echt = Object.getOwnPropertyDescriptor(Document.prototype, "activeElement").get;
              const blurEcht = HTMLElement.prototype.blur;
              let letzter = null;
              document.addEventListener("focusin", ereignis => { letzter = ereignis.target; }, true);
              HTMLElement.prototype.blur = function () { if (letzter === this) { letzter = null; } return blurEcht.call(this); };
              Object.defineProperty(Document.prototype, "activeElement", {
                configurable: true,
                get() {
                  const aktiv = echt.call(this);
                  const istAmEnde = aktiv === this.body && letzter !== null && letzter.closest("#passwortpflicht") !== null;
                  return istAmEnde ? letzter : aktiv;
                }
              });
            })();
            """);

    // Veralteter Zustand der Oberfläche: sie glaubt, es gebe keine Pflicht, der Server sperrt weiter.
    public Task LasseWerOhnePflichtAntwortenAsync(string anmeldename) =>
        _seite.RouteAsync("**/api/wer", route => route.FulfillAsync(new()
        {
            Status = 200,
            ContentType = "application/json",
            Body = $$"""{"anmeldename":"{{anmeldename}}","kuerzel":"{{anmeldename}}","darfSignalePflegen":false,"darfKuerzelAendern":false,"zugang":"sitzung","mussPasswortAendern":false}"""
        }));

    public Task HebeAbfangenDesWechselsAufAsync() => _seite.UnrouteAsync($"**{PasswortaenderungApi.Pfad}");

    public async Task KlickePflichtAbmeldenAsync()
    {
        await _seite.Locator("#pflicht-abmelden").ClickAsync();
        await WarteAufAbgemeldetAsync();
    }

    public async Task PruefeNachDemWechselAsync(string hash)
    {
        await WarteAufEinenDerZustaendeAsync(["angemeldet", "passwort-geaendert"]);
        Assert.That(new Uri(_seite.Url).Fragment, Is.EqualTo(hash));
        await Assertions.Expect(_seite.Locator("#ansage")).ToHaveTextAsync("Passwort geändert.");
        await Assertions.Expect(_seite.Locator("#passwortpflicht")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator("#konto")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#pflichtkopf")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator("#passwort-aendern-link")).ToHaveCountAsync(1);
        await Assertions.Expect(_seite.Locator("#pflicht-bisheriges")).ToHaveValueAsync("");
    }

    // Ohne Wiederholung und Wartezeit: der Fokus gehört beim Eintreffen des Zielzustands schon der Hauptfläche.
    public async Task PruefeFokusSofortAufBoardflaecheAsync()
    {
        var aktiv = await _seite.EvaluateAsync<string>("() => document.activeElement.id || document.activeElement.tagName");
        Assert.That(aktiv, Is.EqualTo("board-bereich"), "Der Fokus liegt gleich nach dem Wechsel auf der Hauptfläche, nicht auf BODY.");
    }

    public Task PruefeFokusAufBoardflaecheAsync() => Assertions.Expect(_seite.Locator("#board-bereich")).ToBeFocusedAsync();

    public async Task PruefeErfolgDerPasswortseiteAsync()
    {
        await WarteAufEinenDerZustaendeAsync(["passwort-geaendert"]);
        await Assertions.Expect(_seite.Locator("#passwort-erfolg")).ToBeVisibleAsync();
    }

    public async Task PruefeKeinHinweisAufVergebenesPasswortAsync()
    {
        await Assertions.Expect(_seite.GetByText("Dein Passwort hat der Superadmin vergeben.")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator("#passwortpflicht")).ToBeHiddenAsync();
    }

    public Task OeffneAdresseOhneLadenAsync(string hash) =>
        _seite.EvaluateAsync("hash => { window.location.hash = hash; }", hash);

    public async Task<string> SpeicherinhaltAsync() =>
        await _seite.EvaluateAsync<string>("() => JSON.stringify(Object.entries(localStorage)) + JSON.stringify(Object.entries(sessionStorage)) + location.href + history.length");

    public async Task<IPage> OeffneZweitenTabAsync(string pfad)
    {
        var zweite = await _kontext.NewPageAsync();
        await zweite.GotoAsync($"{_adresse}{pfad}", new PageGotoOptions { WaitUntil = WaitUntilState.Load });
        return zweite;
    }

    private void MerkeApiAnfrage(IRequest anfrage)
    {
        var pfad = new Uri(anfrage.Url).AbsolutePath;
        if (pfad == "/api" || pfad.StartsWith("/api/", StringComparison.Ordinal))
        {
            _apiAnfragen.Enqueue($"{anfrage.Method} {pfad}");
        }
    }
}
