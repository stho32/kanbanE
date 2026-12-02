using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

/// <summary>
/// Die Seite „Eigene API-Keys“ im Browser. Als einziger Ort kennt dieser Treiber Selektoren, Adressen und Pfade der Seite.
/// </summary>
internal sealed class Keymaske(IPage seite)
{
    public const string Route = "#/konto/keys";
    private const string Keypfad = "/api/wer/keys";

    public ILocator Seite => seite.Locator("#keys");
    public ILocator Zeilen => seite.Locator("#keys-zeilen tr");
    public ILocator Namen => seite.Locator("#keys-zeilen .keys-name");
    public ILocator Zeiten => seite.Locator("#keys-zeilen time");
    public ILocator Liste => seite.Locator("#keys-liste");
    public ILocator Laedt => seite.Locator("#keys-laedt");
    public ILocator Leer => seite.Locator("#keys-leer");
    public ILocator Ladefehler => seite.Locator("#keys-ladefehler");
    public ILocator Zugangsmeldung => seite.Locator("#keys-zugang");
    public ILocator Anmeldeseite => seite.Locator("#anmelden");
    public ILocator NeuKnopf => Seite.GetByRole(AriaRole.Button, new() { Name = "Key anlegen", Exact = true });
    public ILocator ErneutLaden => seite.Locator("#keys-erneut");
    public ILocator Dialog => seite.Locator("#keys-dialog");
    public ILocator Dialogtitel => seite.Locator("#keys-dialogtitel");
    public ILocator Namensfeld => seite.Locator("#keys-name");
    public ILocator Feldfehler => seite.Locator("#keys-name-fehler");
    public ILocator Dialogmeldung => seite.Locator("#keys-dialogmeldung");
    public ILocator Sendestatus => seite.Locator("#keys-sendestatus");
    public ILocator AnlegenKnopf => seite.Locator("#keys-anlegen");
    public ILocator AbbrechenKnopf => seite.Locator("#keys-abbrechen");
    public ILocator ListeNeuLadenKnopf => seite.Locator("#keys-liste-neu");
    public ILocator ZurAnmeldungKnopf => seite.Locator("#keys-zur-anmeldung");
    public ILocator Klartext => seite.Locator("#keys-klartext");
    public ILocator Hinweis => seite.Locator("#keys-klartext-hinweis");
    public ILocator Schluessel => seite.Locator("#keys-klartext-wert");
    public ILocator SchluesselName => seite.Locator("#keys-klartext-name");
    public ILocator KopierenKnopf => seite.Locator("#keys-kopieren");
    public ILocator Kopierstatus => seite.Locator("#keys-kopierstatus");
    public ILocator SchliessenKnopf => seite.Locator("#keys-schliessen");
    public ILocator Beispiel => seite.Locator("#keys-klartext .keys-beispiel");
    public ILocator Kontoeintraege => seite.Locator("#kontomenue [role=menuitem]");

    public string Adresse => seite.Url;

    public async Task OeffneUeberKontomenueAsync()
    {
        await seite.Locator("#kontoknopf").ClickAsync();
        var eintrag = seite.GetByRole(AriaRole.Menuitem, new() { Name = "Eigene API-Keys", Exact = true });
        await Expect(eintrag).ToHaveAttributeAsync("href", Route);
        await eintrag.ClickAsync();
        await Expect(Seite).ToBeVisibleAsync();
    }

    public Task OeffneKontomenueAsync() => seite.Locator("#kontoknopf").ClickAsync();

    public Task OeffneAdresseAsync(string hash) => seite.EvaluateAsync("hash => location.hash = hash", hash);

    public Task StellBreiteEinAsync(int breite) => seite.SetViewportSizeAsync(breite, 800);

    public async Task OeffneDialogAsync()
    {
        await NeuKnopf.ClickAsync();
        await Expect(Dialog).ToBeVisibleAsync();
    }

    public async Task LegeAnAsync(string name)
    {
        await OeffneDialogAsync();
        await Namensfeld.FillAsync(name);
        await AnlegenKnopf.ClickAsync();
    }

    public Task DrueckeAsync(string taste) => seite.Keyboard.PressAsync(taste);

    public Task<string> FokusIdAsync() => seite.EvaluateAsync<string>("() => document.activeElement ? document.activeElement.id : ''");

    public Task<bool> FokusLiegtImDialogAsync() =>
        seite.EvaluateAsync<bool>("() => document.getElementById('keys-dialog').contains(document.activeElement)");

    public Task<bool> ScrolltWaagerechtAsync() =>
        seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");

    // Wie oft der Text irgendwo im Dokument steht: Markup samt Attributen, auch von versteckten Elementen, und Eingabewerte.
    public Task<int> VorkommenImDokumentAsync(string text) => seite.EvaluateAsync<int>("""
        text => {
          const alle = [document.documentElement.outerHTML, ...Array.from(document.querySelectorAll('input,textarea')).map(feld => feld.value)];
          return alle.reduce((summe, quelle) => summe + quelle.split(text).length - 1, 0);
        }
        """, text);

    public Task<string> ComputedStilAsync(string selektor, string eigenschaft) =>
        seite.EvaluateAsync<string>("([selektor, eigenschaft]) => getComputedStyle(document.querySelector(selektor))[eigenschaft]",
            new[] { selektor, eigenschaft });

    public Task<string> SpeicherUndVerlaufAsync() => seite.EvaluateAsync<string>("""
        () => JSON.stringify({ local: Object.entries(localStorage), session: Object.entries(sessionStorage), zustand: history.state,
          cookie: document.cookie, adresse: location.href, titel: document.title })
        """);

    public Task<int> VerlaufslaengeAsync() => seite.EvaluateAsync<int>("() => history.length");

    public Task<int> ElementeAusServertextAsync() => seite.EvaluateAsync<int>(
        "() => document.querySelectorAll('#keys img, #keys svg, #keys script, #keys b, #keys-dialog img, #keys-dialog b').length");

    public Task<bool> MarkeGesetztAsync() => seite.EvaluateAsync<bool>("() => window.__x !== undefined");

    public Task<string> AttributeMitMarkeAsync(string marke) => seite.EvaluateAsync<string>("""
        marke => Array.from(document.querySelectorAll('#keys *, #keys-dialog *'))
          .flatMap(element => Array.from(element.attributes).filter(attribut => attribut.value.includes(marke) && attribut.name !== 'value')
          .map(attribut => element.tagName + '@' + attribut.name)).join(',')
        """, marke);

    // Die Zwischenablage der Seite fängt der Treiber ab: er merkt sich den geschriebenen Text oder lässt das Schreiben scheitern.
    public Task BeobachteZwischenablageAsync(bool scheitern) => seite.EvaluateAsync("""
        scheitern => {
          window.__kopiert = [];
          Object.defineProperty(navigator, 'clipboard', { configurable: true, value: {
            writeText: text => scheitern ? Promise.reject(new Error('verweigert')) : (window.__kopiert.push(text), Promise.resolve())
          } });
        }
        """, scheitern);

    public Task<string[]> KopierteTexteAsync() => seite.EvaluateAsync<string[]>("() => window.__kopiert || []");

    public async Task<int> ZaehleAnfragenAsync(string methode, Func<Task> handlung)
    {
        var anzahl = 0;
        void Zaehle(object? _, IRequest anfrage)
        {
            if (anfrage.Method == methode && anfrage.Url.EndsWith(Keypfad, StringComparison.Ordinal))
            {
                Interlocked.Increment(ref anzahl);
            }
        }

        seite.Request += Zaehle;
        try
        {
            await handlung();
            await seite.WaitForTimeoutAsync(300);
        }
        finally
        {
            seite.Request -= Zaehle;
        }

        return anzahl;
    }

    public Task VerzoegereListeAsync(int millisekunden) => VerzoegereAsync("GET", millisekunden);

    public Task VerzoegereAnlegenAsync(int millisekunden) => VerzoegereAsync("POST", millisekunden);

    public Task BeantworteListeAsync(int status, string inhalt) => BeantworteAsync("GET", status, inhalt);

    public Task BeantworteAnlegenAsync(int status, string inhalt) => BeantworteAsync("POST", status, inhalt);

    public Task BrichListeAbAsync() => seite.RouteAsync(new Regex("/api/wer/keys$"), route =>
        route.Request.Method == "GET" ? route.AbortAsync("connectionreset") : route.ContinueAsync());

    public Task BrichAnlegenAbAsync() => seite.RouteAsync(new Regex("/api/wer/keys$"), route =>
        route.Request.Method == "POST" ? route.AbortAsync("connectionreset") : route.ContinueAsync());

    public Task HebeAbfangenAufAsync() => seite.UnrouteAllAsync();

    private Task VerzoegereAsync(string methode, int millisekunden) => seite.RouteAsync(new Regex("/api/wer/keys$"), async route =>
    {
        if (route.Request.Method == methode)
        {
            await Task.Delay(millisekunden);
        }

        await route.ContinueAsync();
    });

    private Task BeantworteAsync(string methode, int status, string inhalt) => seite.RouteAsync(new Regex("/api/wer/keys$"), route =>
    {
        if (route.Request.Method != methode)
        {
            return route.ContinueAsync();
        }

        return route.FulfillAsync(new RouteFulfillOptions { Status = status, ContentType = "application/json", Body = inhalt });
    });
}
