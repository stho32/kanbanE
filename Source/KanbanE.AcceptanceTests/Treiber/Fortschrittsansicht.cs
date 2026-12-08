using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Fortschrittsansicht(IPage seite)
{
    private ILocator Fenster => seite.Locator("[data-abschnitt='fortschritt']");

    public Task KarteTraegtKeinenFortschrittAsync(Guid aufgabe) =>
        Assertions.Expect(Karte(aufgabe).Locator(".fortschritt-karte")).ToHaveCountAsync(0);

    public async Task KarteZeigtFortschrittAsync(Guid aufgabe, int? prozent, string text)
    {
        var karte = Karte(aufgabe);
        var balken = karte.GetByRole(AriaRole.Progressbar, new() { Name = "Fortschritt" });
        await Assertions.Expect(karte.Locator(".fortschritt-kurz")).ToHaveTextAsync(text);
        await Assertions.Expect(karte.Locator("time.fortschritt-alter")).ToContainTextAsync("vor ");
        if (prozent is int wert)
        {
            await Assertions.Expect(balken).ToHaveAttributeAsync("aria-valuenow", wert.ToString());
            await Assertions.Expect(balken).ToHaveAttributeAsync("aria-valuemin", "0");
            await Assertions.Expect(balken).ToHaveAttributeAsync("aria-valuemax", "100");
            await Assertions.Expect(karte.GetByText($"{wert} %", new() { Exact = true })).ToBeVisibleAsync();
        }
        else
        {
            await Assertions.Expect(balken).ToHaveCountAsync(0);
        }
    }

    public Task FensterZeigtKeinenFortschrittAsync() =>
        Assertions.Expect(Fenster.GetByText("Noch kein Fortschritt.", new() { Exact = true })).ToBeVisibleAsync();

    public Task FensterZeigtProzentAsync(int prozent) => Assertions.Expect(
        Fenster.GetByRole(AriaRole.Progressbar, new() { Name = "Fortschritt" })).ToHaveAttributeAsync("aria-valuenow", prozent.ToString());

    public Task KarteZeigtProzentAsync(Guid aufgabe, int prozent) => Assertions.Expect(
        Karte(aufgabe).GetByRole(AriaRole.Progressbar, new() { Name = "Fortschritt" })).ToHaveAttributeAsync("aria-valuenow", prozent.ToString());

    public Task KarteUnterDemFensterZeigtProzentAsync(Guid aufgabe, int prozent) => Assertions.Expect(
        Karte(aufgabe).Locator("[role='progressbar']")).ToHaveAttributeAsync("aria-valuenow", prozent.ToString());

    public Task FensterNenntSetzendeAsync(string person) => Assertions.Expect(Fenster).ToContainTextAsync($"Gesetzt von {person}");

    public async Task FensterZeigtKurzstatusAsync(string kurzstatus)
    {
        await Assertions.Expect(Fenster.Locator(".fortschritt-kurz")).ToHaveTextAsync(kurzstatus);
        await Assertions.Expect(Fenster.Locator("time[datetime]")).ToContainTextAsync(" Uhr");
    }

    public async Task FensterZeigtNurDenKurzstatusOhneUeberlaufAsync(string kurzstatus)
    {
        await FensterZeigtKurzstatusAsync(kurzstatus);
        await Assertions.Expect(Fenster.GetByRole(AriaRole.Progressbar)).ToHaveCountAsync(0);
        await Assertions.Expect(Fenster.Locator(".fortschritt-kurz *")).ToHaveCountAsync(0);
        var passt = await Fenster.EvaluateAsync<bool>("""
            abschnitt => {
              const rolle = abschnitt.closest('.aufgabe-rolle');
              return rolle.scrollWidth <= rolle.clientWidth &&
                document.documentElement.scrollWidth <= document.documentElement.clientWidth;
            }
            """);
        Assert.That(passt, Is.True, "das Fenster und das Dokument wachsen nicht in die Breite");
    }

    public async Task StelleDieUhrVorAsync(TimeSpan versatz)
    {
        await seite.Clock.SetFixedTimeAsync(DateTime.UtcNow.Add(versatz));
    }

    public Task KarteZeigtAlterAsync(Guid aufgabe, string alter) =>
        Assertions.Expect(Karte(aufgabe).Locator("time.fortschritt-alter")).ToHaveTextAsync(alter);

    public Task BeginneZuSetzenAsync() => Knopf("Fortschritt setzen").ClickAsync();

    public Task BearbeiteAsync() => Knopf("Fortschritt bearbeiten").ClickAsync();

    public Task SpeichereAsync() => Knopf("Speichern").ClickAsync();

    public Task DoppelklickeSpeichernAsync() => Knopf("Speichern").DblClickAsync(new() { Force = true });

    public async Task DrueckeZweimalEnterAsync()
    {
        await Knopf("Speichern").FocusAsync();
        await seite.Keyboard.PressAsync("Enter");
        await seite.Keyboard.PressAsync("Enter");
    }

    public Task SpeichernIstGesperrtAsync() => Assertions.Expect(Knopf("Speichern")).ToHaveAttributeAsync("aria-disabled", "true");

    public Task StandErneutLadenAsync() => Knopf("Stand erneut laden").ClickAsync();

    public Task FensterZeigtUnbestaetigtenStandAsync() =>
        Assertions.Expect(Fenster.GetByText("Die Änderung konnte nicht bestätigt werden. Sie kann trotzdem wirksam sein.",
            new() { Exact = true })).ToBeVisibleAsync();

    public async Task NachlesenWarErfolgreichAsync()
    {
        await Assertions.Expect(Knopf("Speichern")).ToHaveAttributeAsync("aria-disabled", "false");
        await Assertions.Expect(Fenster.GetByText("Letzter gelesener Stand", new() { Exact = true })).ToBeHiddenAsync();
    }

    public Task NachlesenKannWiederholtWerdenAsync() => Assertions.Expect(Knopf("Stand erneut laden")).ToBeFocusedAsync();

    public Task SetzenHatFokusAsync() => Assertions.Expect(Knopf("Fortschritt setzen")).ToBeFocusedAsync();

    public Task BearbeitenHatFokusAsync() => Assertions.Expect(Knopf("Fortschritt bearbeiten")).ToBeFocusedAsync();

    public Task<string> AktiverFokusAsync() => seite.EvaluateAsync<string>("""
        () => {
          const element = document.activeElement;
          return element.tagName + " " + element.id + " " + (element.getAttribute("aria-label") || "");
        }
        """);

    public Task FehlendesRechtIstFokussiertAsync() => Assertions.Expect(Fenster.GetByRole(AriaRole.Alert)
        .Filter(new() { HasText = "Du darfst den Fortschritt dieser Aufgabe nicht ändern." })).ToBeFocusedAsync();

    public Task KeinHinweisAufFremdeAenderungAsync() => Assertions.Expect(seite.GetByText(
        "Die Aufgabe wurde inzwischen geändert. Dein Entwurf bleibt erhalten.", new() { Exact = true })).ToBeHiddenAsync();

    public Func<int> BeobachteBrowserdialoge()
    {
        var dialoge = 0;
        seite.Dialog += async (_, dialog) =>
        {
            Interlocked.Increment(ref dialoge);
            await dialog.DismissAsync();
        };
        return () => Volatile.Read(ref dialoge);
    }

    public Task LasseSchreibenFehlschlagenAsync(Guid aufgabe, int status, string inhalt = "{}") =>
        seite.RouteAsync($"**{Fortschrittsweg(aufgabe)}", route =>
    {
        if (status == 0)
        {
            return route.AbortAsync();
        }

        return route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = inhalt });
    });

    public Task EntferneAsync() => Knopf("Entfernen").ClickAsync();

    public async Task GibEinAsync(string prozent, string kurzstatus)
    {
        await Fenster.GetByLabel("Fortschritt (%)", new() { Exact = true }).FillAsync(prozent);
        await Fenster.GetByLabel("Kurzstatus", new() { Exact = true }).FillAsync(kurzstatus);
    }

    public Task<bool> FuegeKurzstatusEinAsync(string wortlaut) =>
        Fenster.GetByLabel("Kurzstatus", new() { Exact = true }).EvaluateAsync<bool>("""
            (ziel, wortlaut) => {
              const zwischenablage = new DataTransfer();
              zwischenablage.setData("text/plain", wortlaut);
              return ziel.dispatchEvent(new ClipboardEvent("paste", {
                bubbles: true, cancelable: true, clipboardData: zwischenablage
              }));
            }
            """, wortlaut);

    public Task ZeigtEingabefehlerAsync(string wortlaut) =>
        Assertions.Expect(Fenster.GetByRole(AriaRole.Alert).Filter(new() { HasText = wortlaut })).ToBeVisibleAsync();

    public async Task FensterZeigtEntwurfAsync(string prozent, string kurzstatus)
    {
        await Assertions.Expect(Fenster.GetByLabel("Fortschritt (%)", new() { Exact = true })).ToHaveValueAsync(prozent);
        await Assertions.Expect(Fenster.GetByLabel("Kurzstatus", new() { Exact = true })).ToHaveValueAsync(kurzstatus);
    }

    public Func<string[]> ZaehleSchreibanfragen()
    {
        var anfragen = new BrowserEreignisse<string>();
        seite.Request += (_, anfrage) =>
        {
            if (new Uri(anfrage.Url).AbsolutePath.EndsWith("/fortschritt", StringComparison.Ordinal))
            {
                anfragen.Erfasse(anfrage.Method);
            }
        };
        return () => anfragen.Momentaufnahme().ToArray();
    }

    public Task<Lesehalter> HalteFensterlesungenAnAsync(Guid aufgabe) => Lesehalter.StarteAsync(seite, aufgabe: aufgabe);

    public Task SendeFortschrittswelleAsync(Guid aufgabe, int anzahl) => seite.EvaluateAsync("""
        ([aufgabe, anzahl]) => {
          for (let nummer = 0; nummer < anzahl; nummer++) {
            window.stromprobe.at(-1).dispatchEvent(new MessageEvent("aufgabe.fortschritt", { data: JSON.stringify({ aufgabe }) }));
          }
        }
        """, new object[] { aufgabe.ToString("D"), anzahl });

    public Task HalteSchreibantwortAsync(Guid aufgabe, Task weiter, int status = 200) =>
        seite.RouteAsync($"**/api/aufgaben/{aufgabe:D}/fortschritt", async route =>
    {
        await weiter.WaitAsync(TimeSpan.FromSeconds(20));
        if (status == 200)
        {
            await route.FallbackAsync();
            return;
        }

        await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = "{}" });
    });

    public Task<IResponse> WarteAufSchreibantwortAsync(Guid aufgabe) => seite.WaitForResponseAsync(
        antwort => new Uri(antwort.Url).AbsolutePath == Fortschrittsweg(aufgabe), new() { Timeout = 15000 });

    public Task KarteRendertKurzstatusNurAlsTextAsync(Guid aufgabe, string wortlaut) =>
        Assertions.Expect(Karte(aufgabe).Locator(".fortschritt-kurz")).ToHaveTextAsync(wortlaut);

    public async Task KarteHaeltZweiZeilenEinAsync(Guid aufgabe)
    {
        var kurzstatus = Karte(aufgabe).Locator(".fortschritt-kurz");
        var passt = await kurzstatus.EvaluateAsync<bool>("ziel => ziel.clientHeight <= 2 * parseFloat(getComputedStyle(ziel).lineHeight) && ziel.scrollWidth <= ziel.clientWidth");
        Assert.That(passt, Is.True, "der Kurzstatus steht in höchstens zwei sichtbaren Zeilen und überläuft nicht horizontal");
        await Assertions.Expect(kurzstatus.Locator("*")).ToHaveCountAsync(0);
        var dokumentPasst = await seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= document.documentElement.clientWidth");
        Assert.That(dokumentPasst, Is.True, "das Dokument wächst nicht breiter als der Bildschirm");
    }

    public async Task FensterIstNurLesbarAsync()
    {
        await Assertions.Expect(Fenster).ToBeVisibleAsync();
        await Assertions.Expect(Fenster.GetByRole(AriaRole.Button)).ToHaveCountAsync(0);
    }

    private ILocator Karte(Guid aufgabe) => seite.Locator($".ka[data-aufgabe='{aufgabe:D}']");

    private ILocator Knopf(string name) => Fenster.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    private static string Fortschrittsweg(Guid aufgabe) => $"/api/aufgaben/{aufgabe:D}/fortschritt";
}
