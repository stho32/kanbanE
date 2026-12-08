using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

// Der Abschnitt „Transkripte erfassen“ in den Einstellungen der Instanz (R00098 K6): Rollen, Beschriftungen und Selektoren stehen nur hier.
internal sealed class Transkriptansicht(IPage seite)
{
    public const string Hinweis = "Diese Vorgabe gilt nur für Boards ohne eigenen Wert. Eine Änderung wirkt sofort. Bereits abgelegte Transkripte bleiben erhalten.";
    public const string KeineBerechtigung = "Du hast keine Berechtigung, die Vorgabe zu ändern.";
    public const string Abgewiesen = "Die Änderung wurde abgewiesen. Die Vorgabe wurde nicht geändert.";
    public const string Unbestaetigt = "Die Änderung konnte nicht bestätigt werden. Sie kann trotzdem wirksam sein.";
    public const string Ladefehler = "Die Vorgabe konnte nicht geladen werden.";
    private const string Vorgabeweg = "**/api/transkripte/vorgabe";

    public ILocator Abschnitt => seite.Locator("#transkripte-inhalt");
    public ILocator HinweisAbsatz => seite.Locator("#transkripte-hinweis");
    public ILocator Gruppe => seite.GetByRole(AriaRole.Group, new() { Name = "Vorgabe wählen", Exact = true });
    public ILocator Stand => seite.Locator("#transkripte-wahl > p");
    public ILocator Metadaten => seite.Locator("#transkripte-metadaten");
    public ILocator Meldung => seite.Locator("#transkripte-meldung");
    public ILocator Sendestatus => seite.Locator("#transkripte-sendestatus");
    // Auch ein verstecktes Element: die Rollensuche überspringt es, die Prüfung „versteckt“ braucht es.
    public ILocator WiederholenElement => seite.Locator("#transkripte-wiederholen");
    public ILocator Eintrag => seite.GetByRole(AriaRole.Link, new() { Name = "Transkripte erfassen", Exact = true });
    public ILocator Laedt => seite.Locator("#transkripte-laedt");

    public ILocator Wahl(string wert) => Gruppe.GetByRole(AriaRole.Button, new() { Name = wert, Exact = true });

    public ILocator Wiederholen => seite.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("erneut (versuchen|laden)$", RegexOptions.IgnoreCase) });

    public async Task OeffneUeberKontoAsync()
    {
        await seite.Locator("#kontoknopf").ClickAsync();
        await seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einstellungen der Instanz" }).ClickAsync();
        await Expect(seite.GetByRole(AriaRole.Heading, new() { Name = "Signale", Exact = true })).ToBeVisibleAsync();
        var auswahl = seite.Locator("#signale-bereich");
        if (await auswahl.IsVisibleAsync())
        {
            await auswahl.SelectOptionAsync("#/instanz/transkripte", new() { Timeout = 4000 });
        }
        else
        {
            await seite.GetByRole(AriaRole.Link, new() { Name = "Transkripte erfassen", Exact = true }).ClickAsync(new() { Timeout = 4000 });
        }

        await Expect(Abschnitt).ToBeVisibleAsync();
    }

    // Kein waagerechtes Scrollen und die Wahl liegt ganz im Sichtbereich (320 px bis Desktop, Querschnitt A0001).
    public async Task<bool> PasstInDieBreiteAsync() => await seite.EvaluateAsync<bool>("""
        () => {
          const wurzel = document.documentElement;
          const gruppe = document.querySelector("#transkripte-wahl .transkript-seg").getBoundingClientRect();
          return wurzel.scrollWidth <= wurzel.clientWidth && gruppe.left >= 0 && gruppe.right <= window.innerWidth;
        }
        """);

    public Task ErwarteStandAsync(string wert, string beschriftung = "Aktuelle Vorgabe") =>
        Expect(Stand).ToHaveTextAsync($"{beschriftung}: {wert}");

    public async Task ErwarteGewaehltAsync(string wert)
    {
        var anderer = wert == "an" ? "aus" : "an";
        await Expect(Wahl(wert)).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Wahl(anderer)).ToHaveAttributeAsync("aria-pressed", "false");
    }

    public async Task ErwarteGesperrtAsync(bool gesperrt)
    {
        foreach (var wert in new[] { "an", "aus" })
        {
            await Expect(Wahl(wert)).ToHaveAttributeAsync("aria-disabled", gesperrt ? "true" : "false");
        }

        await Expect(seite.Locator("#transkripte-wahl")).ToHaveAttributeAsync("aria-busy", gesperrt ? "true" : "false");
    }

    public Task ErwarteMetadatenAsync(string setzer) =>
        Expect(Metadaten).ToHaveTextAsync(new Regex($"^Zuletzt gesetzt von {Regex.Escape(setzer)} am \\d{{2}}\\.\\d{{2}}\\.\\d{{4}} um \\d{{2}}:\\d{{2}} Uhr$"));

    public async Task WaehleMitTastaturAsync(string wert, string taste)
    {
        await Wahl(wert).FocusAsync();
        await seite.Keyboard.PressAsync(taste);
    }

    // Löst den Klick sofort aus, ohne auf Bedienbarkeit zu warten: so trifft er die Sendewache mitten im Senden, nicht erst danach.
    public Task KlickeSofortAsync(string wert) => Wahl(wert).DispatchEventAsync("click");

    public Task DrueckeTasteAsync(string taste) => seite.Keyboard.PressAsync(taste);

    // Zählt jede Schreibanfrage an die Vorgabe: Doppelklick, Enter während des Sendens und die Wahl des gewählten Werts senden nichts.
    public Func<int> ZaehleSchreibanfragen()
    {
        var anzahl = 0;
        seite.Request += (_, anfrage) =>
        {
            var ziel = anfrage.Url.EndsWith("/api/transkripte/vorgabe", StringComparison.Ordinal);
            if (ziel && anfrage.Method == "PUT")
            {
                Interlocked.Increment(ref anzahl);
            }
        };
        return () => Volatile.Read(ref anzahl);
    }

    // Hält jede Schreibanfrage um die Frist zurück: das Senden bleibt lange genug offen, um es zu bedrängen.
    public Task VerzoegereSchreibanfragenAsync(int millisekunden) =>
        seite.RouteAsync(Vorgabeweg, async route =>
        {
            if (route.Request.Method == "PUT")
            {
                await Task.Delay(millisekunden);
            }

            await route.ContinueAsync();
        });

    // Beantwortet jede Schreibanfrage mit dem Status und hält fest, welchen Körper der Browser sendete.
    public Task AntworteSchreibanfragenMitAsync(int status, List<string> gesendet) =>
        seite.RouteAsync(Vorgabeweg, async route =>
        {
            if (route.Request.Method != "PUT")
            {
                await route.ContinueAsync();
                return;
            }

            gesendet.Add(route.Request.PostData ?? "");
            await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = """{"fehler":"markeServertext"}""" });
        });

    // Hält die Schreibanfrage zurück und beantwortet sie danach mit dem Status: die späte Antwort trifft eine Seite, die der Nutzer schon verlassen hat.
    public Task AntworteSchreibanfragenSpaetMitAsync(int status, int millisekunden) =>
        seite.RouteAsync(Vorgabeweg, async route =>
        {
            if (route.Request.Method != "PUT")
            {
                await route.ContinueAsync();
                return;
            }

            await Task.Delay(millisekunden);
            await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = """{"fehler":"markeServertext"}""" });
        });

    public Task BrichSchreibanfragenAbAsync(List<string> gesendet) =>
        seite.RouteAsync(Vorgabeweg, async route =>
        {
            if (route.Request.Method != "PUT")
            {
                await route.ContinueAsync();
                return;
            }

            gesendet.Add(route.Request.PostData ?? "");
            await route.AbortAsync();
        });

    public Task AntworteLesenMitAsync(int status, string koerper) =>
        seite.RouteAsync(Vorgabeweg, async route =>
        {
            if (route.Request.Method != "GET")
            {
                await route.ContinueAsync();
                return;
            }

            await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = koerper });
        });

    public Task EntferneAlleUmleitungenAsync() => seite.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.IgnoreErrors });
}
