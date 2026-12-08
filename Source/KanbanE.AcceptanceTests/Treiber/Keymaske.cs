using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

/// <summary>
/// Die Seite „Eigene API-Keys“ im Browser. Als einziger Ort kennt dieser Treiber Selektoren, Adressen und Pfade der Seite.
/// </summary>
internal sealed record Wiederherstellung(bool DialogOffen, bool SchluesselImDokument, bool KeysSichtbar);

internal sealed class Keymaske(IPage seite)
{
    public const string Route = "#/konto/keys";
    private const string Keypfad = "/api/wer/keys";

    public ILocator Seite => seite.Locator("#keys");
    public ILocator Zeilen => seite.Locator("#keys-zeilen tr");
    public ILocator Namen => seite.Locator("#keys-zeilen .keys-name");
    public ILocator Zeiten => seite.Locator("#keys-zeilen td:nth-child(2) time");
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
    public ILocator Widerrufsdialog => seite.Locator("#keys-widerruf-dialog");
    public ILocator WiderrufTitel => seite.Locator("#keys-widerruf-titel");
    public ILocator WiderrufName => seite.Locator("#keys-widerruf-name");
    public ILocator WiderrufAngelegt => seite.Locator("#keys-widerruf-angelegt");
    public ILocator WiderrufFolge => seite.Locator("#keys-widerruf-folge");
    public ILocator WiderrufSendestatus => seite.Locator("#keys-widerruf-sendestatus");
    public ILocator WiderrufAbbrechen => seite.Locator("#keys-widerruf-abbrechen");
    public ILocator WiderrufSenden => seite.Locator("#keys-widerruf-senden");
    public ILocator WiderrufErfolg => seite.Locator("#keys-widerruf-erfolg");
    public ILocator WiderrufMeldung => seite.Locator("#keys-widerruf-meldungstext");
    public ILocator WiderrufAktion => seite.Locator("#keys-widerruf-aktion");
    public ILocator Limithinweis => seite.Locator("#keys-limit");
    public ILocator Widerrufsknoepfe => seite.Locator("#keys-zeilen button");
    public ILocator Pflichtseite => seite.Locator("#passwortpflicht");
    public ILocator Kontoeintraege => seite.Locator("#kontomenue [role=menuitem]");

    public string Adresse => seite.Url;

    public ILocator Nutzungszeit(string name) => Nutzungszeile(name).Locator(".keys-nutzungszeit");
    public ILocator NutzendePerson(string name) => Nutzungszeile(name).Locator(".keys-nutzungsperson");
    public ILocator Nutzungszeile(string name) => Zeilen.Filter(new() { Has = seite.GetByText(name, new() { Exact = true }) });

    public Task<Textkontrastmessung[]> MissNutzungskontrasteAsync() =>
        new FeldkontrastImBrowser(seite).MissTextkontrastAsync(".keys-nutzungszeit, .keys-nutzungsperson, .keys-personenart");

    public Task HalteListenantwortAsync(string inhalt, Task freigabe) => seite.RouteAsync(new Regex("/api/wer/keys$"), async route =>
    {
        if (route.Request.Method != "GET")
        {
            await route.ContinueAsync();
            return;
        }

        await freigabe.WaitAsync(TimeSpan.FromSeconds(30));
        await route.FulfillAsync(new RouteFulfillOptions { Status = 200, ContentType = "application/json", Body = inhalt });
    });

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

    public Task StellGroesseEinAsync(int breite, int hoehe) => seite.SetViewportSizeAsync(breite, hoehe);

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

    public async Task<int> SendeAnlageUndLiesAntwortstatusAsync()
    {
        var antwort = await seite.RunAndWaitForResponseAsync(
            () => AnlegenKnopf.ClickAsync(),
            antwort => antwort.Request.Method == "POST" && new Uri(antwort.Url).AbsolutePath == Keypfad);
        return antwort.Status;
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

    // Wie oft irgendein Schlüssel der Form kbe_ + 43 Zeichen im Dokument steht (nicht der Beispiel-Header „kbe_…“).
    public Task<int> SchluesselImDokumentAsync() => seite.EvaluateAsync<int>("""
        () => {
          const form = /kbe_[A-Za-z0-9_-]{43}/g;
          const alle = [document.documentElement.outerHTML, ...Array.from(document.querySelectorAll('input,textarea')).map(feld => feld.value)];
          return alle.reduce((summe, quelle) => summe + (quelle.match(form) || []).length, 0);
        }
        """);

    // Hält in jedem Dokument fest, wie die Seite beim Wiederherstellen aus dem Rückwärts-Cache aussieht, bevor etwas nachlädt:
    // eine Aufgabe nach dem pageshow, also nach allen Zuhörern des Ereignisses. sessionStorage überlebt das Neuladen, das darauf folgt.
    public Task BeobachteWiederherstellungAusDemCacheAsync() => seite.AddInitScriptAsync("""
        addEventListener('pagehide', ereignis => sessionStorage.setItem('__pagehide', String(ereignis.persisted)));
        addEventListener('pageshow', ereignis => {
          sessionStorage.setItem('__pageshow', String(ereignis.persisted));
          if (!ereignis.persisted) { return; }
          setTimeout(() => {
            const dialog = document.getElementById('keys-dialog');
            const html = document.documentElement.outerHTML;
            sessionStorage.setItem('__wiederhergestellt', JSON.stringify({
              dialogOffen: !!dialog && dialog.open,
              schluesselImDokument: /kbe_[A-Za-z0-9_-]{43}/.test(html),
              keysSichtbar: !!document.getElementById('keys') && !document.getElementById('keys').hidden
            }));
          }, 0);
        });
        """);

    // Wartet, bis der Browser die Seite aus dem Rückwärts-Cache geholt hat, und liefert, was beim Wiederherstellen zu sehen war.
    public async Task<Wiederherstellung> WarteAufWiederherstellungAusDemCacheAsync()
    {
        var ende = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < ende)
        {
            try
            {
                var roh = await seite.EvaluateAsync<string?>("() => sessionStorage.getItem('__wiederhergestellt')");
                if (roh is not null)
                {
                    return System.Text.Json.JsonSerializer.Deserialize<Wiederherstellung>(roh, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;
                }
            }
            catch (PlaywrightException)
            {
                // Das Dokument wird gerade durch das Neuladen ersetzt; gleich noch einmal lesen.
            }

            await Task.Delay(50);
        }

        var gesehen = await seite.EvaluateAsync<string>("() => `pagehide persisted=${sessionStorage.getItem('__pagehide')}, pageshow persisted=${sessionStorage.getItem('__pageshow')}`");
        throw new TimeoutException($"Die Seite kam nicht aus dem Rückwärts-Cache zurück: kein pageshow mit persisted=true ({gesehen}).");
    }

    public Task VerlasseZuFremdemDokumentAsync() => seite.GotoAsync("about:blank");

    public Task WarteAsync(int millisekunden) => seite.WaitForTimeoutAsync(millisekunden);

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

    // Wie BeobachteZwischenablageAsync, aber das Schreiben dauert: der Aufruf endet erst nach den Millisekunden und dann mit Erfolg oder Ablehnung.
    public Task BeobachteLangsameZwischenablageAsync(int millisekunden, bool scheitern) => seite.EvaluateAsync("""
        ([millisekunden, scheitern]) => {
          window.__kopiert = [];
          Object.defineProperty(navigator, 'clipboard', { configurable: true, value: {
            writeText: text => new Promise((erfuellt, abgelehnt) => setTimeout(() => {
              if (scheitern) { abgelehnt(new Error('verweigert')); return; }
              window.__kopiert.push(text);
              erfuellt();
            }, millisekunden))
          } });
        }
        """, new object[] { millisekunden, scheitern });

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

    // Knopf der Zeile an Stelle `nummer` (0 = oberste): gleichnamige Keys sind nur über ihre Zeile unterscheidbar.
    public ILocator WiderrufsknopfDerZeile(int nummer) => Zeilen.Nth(nummer).Locator("button");

    public Task<int> ZaehleListenabfragenAsync(Func<Task> handlung) => ZaehleAnfragenAsync("GET", handlung);

    // Die Kennungen aus den Adressen aller DELETE-Anfragen, die während der Handlung rausgehen.
    public async Task<IReadOnlyList<string>> SammleWiderrufeAsync(Func<Task> handlung)
    {
        var kennungen = new List<string>();
        void Merke(object? _, IRequest anfrage)
        {
            if (anfrage.Method == "DELETE" && anfrage.Url.Contains(Keypfad + "/", StringComparison.Ordinal))
            {
                lock (kennungen)
                {
                    kennungen.Add(anfrage.Url[(anfrage.Url.LastIndexOf('/') + 1)..]);
                }
            }
        }

        seite.Request += Merke;
        try
        {
            await handlung();
            await seite.WaitForTimeoutAsync(300);
        }
        finally
        {
            seite.Request -= Merke;
        }

        lock (kennungen)
        {
            return [.. kennungen];
        }
    }

    // Die Statuscodes stehen am Antwortobjekt der Anfrage, nicht im Seitentext (R00079); ein Netzabbruch liefert keine Antwort.
    public async Task<IReadOnlyList<int>> SammleWiderrufstatusAsync(Func<Task> handlung)
    {
        var status = new List<int>();
        void Merke(object? _, IResponse antwort)
        {
            if (antwort.Request.Method == "DELETE" && antwort.Url.Contains(Keypfad + "/", StringComparison.Ordinal))
            {
                lock (status)
                {
                    status.Add(antwort.Status);
                }
            }
        }

        seite.Response += Merke;
        try
        {
            await handlung();
            await seite.WaitForTimeoutAsync(300);
        }
        finally
        {
            seite.Response -= Merke;
        }

        lock (status)
        {
            return [.. status];
        }
    }

    // Scrollt so, dass der Zeilenknopf der Zeile `nummer` unter dem (festen) Bestätigungsknopf des Dialogs liegt; liefert einen Punkt in beiden.
    public async Task<(float X, float Y)> LegeZeilenknopfUnterBestaetigungAsync(int nummer)
    {
        var zeilenknopf = WiderrufsknopfDerZeile(nummer);
        await zeilenknopf.ScrollIntoViewIfNeededAsync();
        await zeilenknopf.ClickAsync();
        await Expect(Widerrufsdialog).ToBeVisibleAsync();
        var bestaetigung = (await WiderrufSenden.BoundingBoxAsync())!;
        await DrueckeAsync("Escape");
        await Expect(Widerrufsdialog).ToBeHiddenAsync();
        var zeile = (await zeilenknopf.BoundingBoxAsync())!;
        var verschiebung = (zeile.Y + zeile.Height / 2) - (bestaetigung.Y + bestaetigung.Height / 2);
        await zeilenknopf.EvaluateAsync(
            @"(knopf, dy) => {
                let bereich = knopf.parentElement;
                while (bereich && !(bereich.scrollHeight > bereich.clientHeight && getComputedStyle(bereich).overflowY !== 'visible')) {
                    bereich = bereich.parentElement;
                }
                (bereich ?? document.scrollingElement).scrollBy({ top: dy, behavior: 'instant' });
            }", (double)verschiebung);
        zeile = (await zeilenknopf.BoundingBoxAsync())!;
        var links = Math.Max(zeile.X, bestaetigung.X);
        var rechts = Math.Min(zeile.X + zeile.Width, bestaetigung.X + bestaetigung.Width);
        var oben = Math.Max(zeile.Y, bestaetigung.Y);
        var unten = Math.Min(zeile.Y + zeile.Height, bestaetigung.Y + bestaetigung.Height);
        Assert.That(rechts, Is.GreaterThan(links), "Zeilen- und Bestätigungsknopf überlappen waagerecht");
        Assert.That(unten, Is.GreaterThan(oben), $"Zeilen- und Bestätigungsknopf überlappen senkrecht (Bestätigung {bestaetigung.Y}/{bestaetigung.Height}, Zeile {zeile.Y}/{zeile.Height}, Verschiebung {verschiebung}, Nr {nummer})");
        return ((links + rechts) / 2, (oben + unten) / 2);
    }

    public Task KlickeAnAsync(float x, float y) => seite.Mouse.ClickAsync(x, y);

    // Zwei Klicks mit clickCount 1 und 2 wie bei einem echten Doppelklick (zweiter Klick trägt detail = 2).
    public Task DoppelklickeAnAsync(float x, float y) => seite.Mouse.DblClickAsync(x, y);

    public Task KlickeNebenDenDialogAsync() => seite.Mouse.ClickAsync(2, 2);

    public Task VerzoegereWiderrufAsync(int millisekunden) => seite.RouteAsync(WiderrufsAdresse, async route =>
    {
        if (route.Request.Method == "DELETE")
        {
            await Task.Delay(millisekunden);
        }

        await route.ContinueAsync();
    });

    public Task BeantworteWiderrufAsync(int status, string inhalt) => seite.RouteAsync(WiderrufsAdresse, route =>
    {
        if (route.Request.Method != "DELETE")
        {
            return route.ContinueAsync();
        }

        return route.FulfillAsync(new RouteFulfillOptions { Status = status, ContentType = "application/json", Body = inhalt });
    });

    public Task BrichWiderrufAbAsync() => seite.RouteAsync(WiderrufsAdresse, route =>
        route.Request.Method == "DELETE" ? route.AbortAsync("connectionreset") : route.ContinueAsync());

    // Der Server liefert die Liste in umgekehrter Reihenfolge: nur die Kennung der Zeile, nie ihre Stelle, darf den Widerruf lenken.
    // Im Dokument umgesetzt, weil der Weg über route.fetch das Stammzertifikat der Testinstanz nicht kennt.
    public Task VertauscheListenreihenfolgeAsync() => seite.EvaluateAsync("""
        () => {
          const original = window.fetch.bind(window);
          window.fetch = async (...argumente) => {
            const antwort = await original(...argumente);
            const methode = ((argumente[1] && argumente[1].method) || 'GET').toUpperCase();
            if (methode !== 'GET' || !String(argumente[0]).endsWith('/api/wer/keys')) { return antwort; }
            const inhalt = await antwort.json();
            inhalt.keys.reverse();
            return new Response(JSON.stringify(inhalt), { status: antwort.status, headers: { 'Content-Type': 'application/json' } });
          };
        }
        """);

    public Task<int> ElementeAusServertextImWiderrufAsync() => seite.EvaluateAsync<int>(
        "() => document.querySelectorAll('#keys img, #keys svg, #keys script, #keys b, #keys-widerruf-dialog img, #keys-widerruf-dialog svg, #keys-widerruf-dialog script, #keys-widerruf-dialog b').length");

    public Task VerzoegereListeAsync(int millisekunden) => VerzoegereAsync("GET", millisekunden);

    public Task VerzoegereAnlegenAsync(int millisekunden) => VerzoegereAsync("POST", millisekunden);

    public Task BeantworteListeAsync(int status, string inhalt) => BeantworteAsync("GET", status, inhalt);

    public Task BeantworteAnlegenAsync(int status, string inhalt) => BeantworteAsync("POST", status, inhalt);

    public Task BrichListeAbAsync() => seite.RouteAsync(new Regex("/api/wer/keys$"), route =>
        route.Request.Method == "GET" ? route.AbortAsync("connectionreset") : route.ContinueAsync());

    public Task BrichAnlegenAbAsync() => seite.RouteAsync(new Regex("/api/wer/keys$"), route =>
        route.Request.Method == "POST" ? route.AbortAsync("connectionreset") : route.ContinueAsync());

    public Task HebeAbfangenAufAsync() => seite.UnrouteAllAsync();

    private static readonly Regex WiderrufsAdresse = new("/api/wer/keys/[0-9a-fA-F-]+$");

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
