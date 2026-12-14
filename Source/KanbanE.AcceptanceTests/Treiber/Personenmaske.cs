using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Personenmaske(IPage seite)
{
    public const string Route = "#/benutzer";

    public ILocator Seite => seite.Locator("#personen");
    public ILocator Zeilen => seite.Locator("#personen-zeilen [role=row]");
    public ILocator Namen => seite.Locator("#personen-zeilen .personen-name");
    public ILocator KuerzelDerZeilen => seite.Locator("#personen-zeilen .personen-kuerzel bdi");
    public ILocator Chips => seite.Locator("#personen-zeilen .personen-chip");
    public ILocator Dialog => seite.GetByRole(AriaRole.Dialog, new() { Name = "Benutzer anlegen", Exact = true });
    public ILocator NeuKnopf => seite.GetByRole(AriaRole.Button, new() { Name = "+ Benutzer", Exact = true });
    public ILocator Suchfeld => seite.GetByRole(AriaRole.Searchbox, new() { Name = "Benutzer suchen", Exact = true });
    public ILocator Liste => seite.Locator("#personen-liste");
    public ILocator Anmeldeseite => seite.Locator("#anmelden");
    public ILocator Laedt => seite.Locator("#personen-laedt");
    public ILocator Leer => seite.Locator("#personen-leer");
    public ILocator Ausserhalb => seite.Locator("#personen-ausserhalb-text");
    public ILocator ZurLetztenSeite => seite.GetByRole(AriaRole.Button, new() { Name = "Zur letzten Seite", Exact = true });
    public ILocator Ansage => seite.Locator("#personen-ansage");
    public ILocator Ladefehler => seite.Locator("#personen-ladefehler");
    public ILocator Status => seite.Locator("#personen-status");
    public ILocator Dialogmeldung => seite.Locator("#personen-dialogmeldung");
    public ILocator Sendestatus => seite.Locator("#personen-sendestatus");
    public ILocator Seitenangabe => seite.Locator("#personen-seiten .hin");
    public ILocator Kontoeintraege => seite.Locator("#kontomenue [role=menuitem]");
    public ILocator Artauswahl => Dialog.Locator("input[name=art]:checked");
    public ILocator Artgruppe => Dialog.GetByRole(AriaRole.Group, new() { Name = "Art", Exact = true });
    public ILocator Art(string text) => Dialog.GetByRole(AriaRole.Radio, new() { Name = text, Exact = true });

    public string Adresse => seite.Url;

    public async Task<(int Seite, string Suchtext)> LiesAdresswerteAsync(string abfrageteil)
    {
        var gelesen = await seite.EvaluateAsync<JsonElement>(
            "abfrage => { const werte = window.kanbanE.maskenbausteine.liesAdresswerte(abfrage); return { seite: werte.seite, suchtext: werte.suchtext }; }",
            abfrageteil);
        return (gelesen.GetProperty("seite").GetInt32(), gelesen.GetProperty("suchtext").GetString()!);
    }

    public ILocator Filter(string text) =>
        seite.GetByRole(AriaRole.Group, new() { Name = "Filter" }).GetByRole(AriaRole.Button, new() { Name = text, Exact = true });

    public ILocator ZeileMitName(string name) =>
        Zeilen.Filter(new() { Has = seite.Locator(".personen-name", new() { HasTextRegex = new Regex("^" + Regex.Escape(name) + "$") }) });

    public async Task<(string? Avatar, string? Name, string? Kuerzel, string? Chip, string? AriaHidden)> LiesPersonAsync(string kuerzel)
    {
        var kuerzelzelle = seite.Locator(".personen-kuerzel").GetByText(kuerzel, new() { Exact = true });
        var zeile = Zeilen.Filter(new() { Has = kuerzelzelle });
        await Expect(zeile).ToBeVisibleAsync();
        var avatar = zeile.Locator(".personen-avatar");
        return (await avatar.TextContentAsync(),
            await zeile.Locator(".personen-name").TextContentAsync(),
            await zeile.Locator(".personen-kuerzel bdi").TextContentAsync(),
            await zeile.Locator(".personen-chip").TextContentAsync(),
            await avatar.GetAttributeAsync("aria-hidden"));
    }
    public ILocator Spaltenkoepfe => seite.Locator("#personen-liste [role=columnheader]:not([hidden])");

    // Die Spaltenköpfe, wie sie ein Hilfsmittel sieht: GetByRole lässt alles aus, was aus dem Barrierefreiheitsbaum fällt (display:none).
    public ILocator SpaltenkoepfeImBaum => seite.Locator("#personen-liste").GetByRole(AriaRole.Columnheader);

    // Die Spalten der Anmeldung (R00093 K8): der Kopf und die Zellen entstehen nur, wenn die Antwort `anmeldung` trägt — das Zählen beweist „nicht erzeugt“, nicht „versteckt“.
    public ILocator Anmeldespaltenkoepfe => seite.Locator("#personen-spaltenkopf [data-anmeldespalte]");

    public ILocator Anmeldezellen => seite.Locator("#personen-zeilen .personen-anmeldedaten");

    // R00095: die Sätze zu Boards ohne Administrator in der Zeile der gelöschten Person (Artboard D0015) — nirgends sonst auf der Seite.
    public ILocator Boardfolgen => seite.Locator("#personen-zeilen .personen-folge");

    public Task ZeigtBoardfolgenDerZeileAsync(string kuerzel, string[] titel, string[] adressen) =>
        ZeigtBoardfolgenAsync(BoardfolgenDerZeile(kuerzel), titel, adressen);

    internal static async Task ZeigtBoardfolgenAsync(ILocator saetze, string[] titel, string[] adressen)
    {
        await Expect(saetze).ToHaveCountAsync(titel.Length);
        await Expect(saetze.Locator("bdi")).ToHaveTextAsync(titel);
        var nebenzeilen = saetze.Locator(".board-adresse");
        await Expect(nebenzeilen).ToHaveTextAsync(adressen.Select(adresse => "Adresse " + adresse));
        for (var index = 0; index < titel.Length; index++)
        {
            var satz = saetze.Nth(index);
            await Expect(satz).ToContainTextAsync($"Board „{titel[index]}“ verwaltest du, bis ein Admin benannt ist.");
            var istGleichnamig = index < adressen.Length;
            await Expect(satz.Locator(".board-adresse")).ToHaveCountAsync(Convert.ToInt32(istGleichnamig));
        }
    }

    public ILocator BoardfolgenDerZeile(string kuerzel) => ZeileMitKuerzel(kuerzel).Locator(".personen-folge");

    public ILocator AnmeldezellenDerZeile(string kuerzel) => ZeileMitKuerzel(kuerzel).Locator(".personen-anmeldedaten");

    public Task<string> SeitenquelltextAsync() => seite.EvaluateAsync<string>("() => document.getElementById('personen').innerHTML");

    // Auch versteckte Inhalte und Attribute prüfen. Nur die Fingerabdrücke der Startseite und der
    // zufällige Testport können etwa das Archivjahr enthalten, ohne etwas über ein Board zu verraten.
    public Task<string> BehaltenesAsync() => seite.EvaluateAsync<string>("""
        () => {
          const kopie = document.documentElement.cloneNode(true);
          for (const element of kopie.querySelectorAll('link[href], script[src]')) {
            const attribut = element.getAttributeNode('src') ?? element.getAttributeNode('href');
            attribut.value = attribut.value.replace(/(\.(?:css|js))\?v=[0-9a-f]{12}$/, '$1');
          }
          const adresse = location.pathname + location.search + location.hash;
          return kopie.outerHTML + JSON.stringify([Object.entries(localStorage), Object.entries(sessionStorage), adresse, history.state]);
        }
        """);

    public ILocator Kopfzeile => seite.Locator("#personen-liste .personen-spalten");

    public ILocator ZellenMitText(string kuerzel, string text) =>
        ZeileMitKuerzel(kuerzel).GetByRole(AriaRole.Cell).Filter(new() { HasText = text });

    public ILocator Ueberschrift => seite.Locator("#personen-titel");

    public ILocator Erneutladen => seite.GetByRole(AriaRole.Button, new() { Name = "Erneut laden", Exact = true });

    public ILocator ZeileMitKuerzel(string kuerzel) =>
        Zeilen.Filter(new() { Has = seite.Locator(".personen-kuerzel bdi", new() { HasTextRegex = new Regex("^" + Regex.Escape(kuerzel) + "$") }) });

    // Die Zeilenaktionen der Verwaltung (R00094 I0234): jeder Knopf trägt `data-aktion`; gezählt wird, was im Dokument steht, nicht was sichtbar ist.
    public ILocator Aktionsknopf(string kuerzel, string aktion) => ZeileMitKuerzel(kuerzel).Locator($"button[data-aktion={aktion}]");

    public ILocator VerwaltungsknoepfeImDokument => seite.Locator("button[data-aktion=passwort], button[data-aktion=verlauf], button[data-aktion=loeschen]");

    public async Task<IReadOnlyList<string>> AktionenDerZeileAsync(string kuerzel) =>
        await ZeileMitKuerzel(kuerzel).Locator("button[data-aktion]").EvaluateAllAsync<string[]>("knoepfe => knoepfe.map(knopf => knopf.dataset.aktion)");

    // Ein Aufruf aus der Konsole der Seite (`fetch` mit ihrem Cookie): so umgeht ein Mensch die Oberfläche; gemeldet wird nur der Status.
    public Task<int> RufeAusDerKonsoleAsync(string methode, string pfad, string? koerper = null) => seite.EvaluateAsync<int>(
        """
        async ([methode, pfad, koerper]) => {
          const antwort = await fetch(pfad, { method: methode, headers: koerper === null ? {} : { 'Content-Type': 'application/json' }, body: koerper });
          return antwort.status;
        }
        """, new object?[] { methode, pfad, koerper });

    // Die Pfade der Anfragen einer Methode an die Wege der Verwaltung (`/api/benutzer/<kuerzel>…`), die während der Handlung den Browser verlassen.
    public async Task<List<string>> SammleVerwaltungsanfragenAsync(string methode, Func<Task> handlung)
    {
        var pfade = new List<string>();
        void Merke(object? _, IRequest anfrage)
        {
            if (anfrage.Method == methode && anfrage.Url.Contains("/api/benutzer/", StringComparison.Ordinal))
            {
                lock (pfade)
                {
                    pfade.Add(new Uri(anfrage.Url).AbsolutePath);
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

        return pfade;
    }

    // Attribute im ganzen Dokument (Dialoge stehen außerhalb der Seite), die den Marker tragen — ein Name darf nie in ein Attribut geraten.
    public Task<string> AttributeMitMarkeImDokumentAsync(string marke) => seite.EvaluateAsync<string>("""
        marke => Array.from(document.querySelectorAll('body *'))
          .flatMap(element => Array.from(element.attributes).filter(attribut => attribut.value.includes(marke) && attribut.name !== 'value')
          .map(attribut => element.tagName + '@' + attribut.name)).join(',')
        """, marke);

    public Task<int> BilderUndSkripteInSeiteUndDialogenAsync() => seite.EvaluateAsync<int>(
        "() => document.querySelectorAll('#personen img, #personen svg, #personen script, dialog img, dialog svg, dialog script').length");

    public Task<string> FokusbeschreibungAsync() => seite.EvaluateAsync<string>(
        "() => { const f = document.activeElement; if (!f) { return ''; } return f.tagName + ':' + (f.dataset.aktion || f.id || ''); }");

    public ILocator ArtDerZeile(string kuerzel) => ZeileMitKuerzel(kuerzel).Locator(".personen-merkmale .personen-chip");

    public ILocator AnmeldungDerZeile(string kuerzel) => ZeileMitKuerzel(kuerzel).Locator(".personen-anmeldung");

    public ILocator Feldfehler(string feld) => seite.Locator($"#personen-{feld}-fehler");

    public ILocator Feld(string feld) => seite.Locator($"#personen-{feld}");

    public async Task PruefeEinzigenBenutzereintragAsync()
    {
        await Expect(Kontoeintraege.Filter(new() { HasText = "Benutzer" })).ToHaveCountAsync(0);
        await seite.Locator("#hauptnavigation button:visible").ClickAsync();
        await Expect(seite.Locator("#aktionsmenue [href='#/benutzer']")).ToHaveCountAsync(1);
        await seite.Keyboard.PressAsync("Escape");
    }

    public async Task OeffneUeberHauptmenueAsync()
    {
        await seite.Locator("#hauptnavigation button:visible").ClickAsync();
        var eintrag = seite.GetByRole(AriaRole.Menuitem, new() { Name = "Benutzer, Kürzel g dann p", Exact = true });
        await Expect(eintrag).ToHaveAttributeAsync("href", Route);
        await eintrag.ClickAsync();
        await Expect(Liste).ToBeVisibleAsync();
    }

    public Task ErwarteFenstertitelAsync(string titel) => Expect(seite).ToHaveTitleAsync(titel);

    // Zeichnet jeden nicht leeren Text auf, den die Ansageregion annimmt — in der Reihenfolge, in der eine Hilfstechnik ihn sähe.
    public Task BeobachteAnsagenAsync() => seite.EvaluateAsync("""
        () => {
          window.__ansagen = [];
          const region = document.getElementById('personen-ansage');
          new MutationObserver(() => { if (region.textContent !== '') { window.__ansagen.push(region.textContent); } })
            .observe(region, { childList: true, characterData: true, subtree: true });
        }
        """);

    public Task<string[]> AnsagenAsync() => seite.EvaluateAsync<string[]>("() => window.__ansagen");

    public async Task<float> BreiteDerKopfzeileAsync() => (await Kopfzeile.BoundingBoxAsync())?.Width ?? 0;


    public Task OeffneAdresseAsync(string hash) => seite.EvaluateAsync("hash => location.hash = hash", hash);

    public Task StellBreiteEinAsync(int breite) => seite.SetViewportSizeAsync(breite, 800);

    public Task BlaettereWeiterAsync() =>
        seite.Locator("#personen-seiten").GetByRole(AriaRole.Button, new() { Name = "Weiter", Exact = true }).ClickAsync();

    public Task ZurueckImVerlaufAsync() => seite.GoBackAsync();

    public Task LadeNeuAsync() => seite.ReloadAsync();

    // Adresse und Verlaufszustand des jetzigen Eintrags und der `schritte` Einträge davor — so liest der nächste Mensch am selben Gerät den Verlauf.
    public async Task<string> VerlaufsspurenAsync(int schritte)
    {
        var spuren = new List<string>();
        for (var schritt = 0; schritt <= schritte; schritt++)
        {
            spuren.Add(await seite.EvaluateAsync<string>("() => location.href + ' ' + JSON.stringify(history.state)"));
            if (schritt < schritte)
            {
                await seite.EvaluateAsync("() => new Promise(fertig => { addEventListener('popstate', fertig, { once: true }); setTimeout(fertig, 1500); history.back(); })");
            }
        }

        return string.Join("\n", spuren);
    }

    // Jeder Verlaufseintrag des Tabs — Adresse nach dem Browserprotokoll, Zustand durch Zurück bis zum ersten und Vor bis zum letzten Eintrag gelesen;
    // der Tab steht danach wieder auf dem Eintrag, auf dem er stand.
    public async Task<string> AlleVerlaufseintraegeAsync()
    {
        var protokoll = await seite.Context.NewCDPSessionAsync(seite);
        var verlauf = (await protokoll.SendAsync("Page.getNavigationHistory"))!.Value;
        var eintraege = verlauf.GetProperty("entries");
        var jetzt = verlauf.GetProperty("currentIndex").GetInt32();
        var anzahl = eintraege.GetArrayLength();
        var spuren = new List<string> { eintraege.GetRawText() };
        for (var zurueck = jetzt; zurueck > 0; zurueck--)
        {
            await seite.GoBackAsync();
        }

        for (var eintrag = 0; eintrag < anzahl; eintrag++)
        {
            spuren.Add(await LiesVerlaufszustandAsync());
            if (eintrag < anzahl - 1)
            {
                await seite.GoForwardAsync();
            }
        }

        for (var zurueck = anzahl - 1; zurueck > jetzt; zurueck--)
        {
            await seite.GoBackAsync();
        }

        return string.Join("\n", spuren);
    }

    private Task<string> LiesVerlaufszustandAsync() => seite.EvaluateAsync<string>("() => location.href + ' ' + JSON.stringify(history.state)");

    public Task WarteAsync(int millisekunden) => seite.WaitForTimeoutAsync(millisekunden);

    public Task SucheAsync(string text) => Suchfeld.FillAsync(text);

    public async Task OeffneAnlegenAsync()
    {
        await NeuKnopf.ClickAsync();
        await Expect(Dialog).ToBeVisibleAsync();
    }

    public async Task FuelleAusAsync(string kuerzel, string name, string art)
    {
        await Dialog.GetByLabel("Kürzel", new() { Exact = true }).FillAsync(kuerzel);
        await Dialog.GetByLabel("Name", new() { Exact = true }).FillAsync(name);
        await Artgruppe.Locator($"input[value='{art}']").CheckAsync();
    }

    public Task KlickeAnlegenAsync() => AnlegenKnopf.ClickAsync();

    public ILocator AnlegenKnopf => Dialog.GetByRole(AriaRole.Button, new() { Name = "Anlegen", Exact = true });

    public Task DrueckeAsync(string taste) => seite.Keyboard.PressAsync(taste);

    public Task VerlasseDokumentAsync() => seite.EvaluateAsync("() => dispatchEvent(new PageTransitionEvent('pagehide'))");

    public async Task HalteAnlegeantwortBisAsync(Task freigabe, Action angekommen)
    {
        await seite.RouteAsync("**/api/benutzer", async route =>
        {
            angekommen();
            await freigabe;
            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = 201, ContentType = "application/json",
                Body = """{"kuerzel":"alt","name":"Alter Versuch"}"""
            });
        });
    }

    public async Task NachAnlegeantwortAsync(Func<Task> handlung)
    {
        var antwort = await seite.RunAndWaitForResponseAsync(handlung, antwort =>
            antwort.Request.Method == "POST" && antwort.Url.EndsWith("/api/benutzer", StringComparison.Ordinal));
        await antwort.BodyAsync();
        await seite.EvaluateAsync("() => new Promise(weiter => requestAnimationFrame(() => requestAnimationFrame(weiter)))");
    }

    public Task ErwarteAdresseMitEndeAsync(string ende) => Expect(seite).ToHaveURLAsync(new Regex(Regex.Escape(ende) + "$"));

    public Task<string> SichtbarerSeitentextAsync() => seite.EvaluateAsync<string>("() => document.getElementById('personen').innerText");

    public Task<string> FokusIdAsync() => seite.EvaluateAsync<string>("() => document.activeElement ? document.activeElement.id : ''");

    public Task<bool> FokusLiegtImDialogAsync() =>
        seite.EvaluateAsync<bool>("() => document.getElementById('personen-anlegen-dialog').contains(document.activeElement)");

    public Task<int> ElementeAusServertextAsync() => seite.EvaluateAsync<int>(
        "() => document.querySelectorAll('#personen img, #personen svg, #personen script, #personen b, #personen-anlegen-dialog img').length");

    public Task<string> AttributeMitMarkeAsync(string marke) => seite.EvaluateAsync<string>("""
        marke => Array.from(document.querySelectorAll('#personen *, #personen-anlegen-dialog *'))
          .flatMap(element => Array.from(element.attributes).filter(attribut => attribut.value.includes(marke) && attribut.name !== 'value')
          .map(attribut => element.tagName + '@' + attribut.name)).join(',')
        """, marke);

    public Task<bool> MarkeGesetztAsync() => seite.EvaluateAsync<bool>("() => window.__x !== undefined");

    public Task<bool> ScrolltWaagerechtAsync() =>
        seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");

    public Task<string> SpeicherUndVerlaufAsync() => seite.EvaluateAsync<string>("""
        () => JSON.stringify({ local: Object.entries(localStorage), session: Object.entries(sessionStorage), zustand: history.state,
          cookie: document.cookie, adresse: location.href })
        """);

    public Task<int> VerlaufslaengeAsync() => seite.EvaluateAsync<int>("() => history.length");

    public async Task<int> ZaehleAnfragenAsync(string pfadteil, Func<Task> handlung)
    {
        var anzahl = 0;
        void Zaehle(object? _, IRequest anfrage)
        {
            if (anfrage.Url.Contains(pfadteil, StringComparison.Ordinal))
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

    public async Task<List<string>> SammleListenabrufeAsync(Func<Task> handlung)
    {
        var abrufe = new List<string>();
        void Merke(object? _, IRequest anfrage)
        {
            if (anfrage.Method == "GET" && anfrage.Url.Contains("/api/personen?", StringComparison.Ordinal))
            {
                lock (abrufe)
                {
                    abrufe.Add(anfrage.Url);
                }
            }
        }

        seite.Request += Merke;
        try
        {
            await handlung();
        }
        finally
        {
            seite.Request -= Merke;
        }

        return abrufe;
    }

    public async Task<List<string>> SammleGesendeteKoerperAsync(Func<Task> handlung)
    {
        var koerper = new List<string>();
        void Merke(object? _, IRequest anfrage)
        {
            if (anfrage.Method == "POST" && anfrage.Url.EndsWith("/api/personen", StringComparison.Ordinal))
            {
                lock (koerper)
                {
                    koerper.Add(anfrage.PostData ?? "");
                }
            }
        }

        seite.Request += Merke;
        try
        {
            await handlung();
        }
        finally
        {
            seite.Request -= Merke;
        }

        return koerper;
    }

    public Task VerzoegereListeAsync(int millisekunden) =>
        seite.RouteAsync(new Regex("/api/personen\\?"), async route =>
        {
            await Task.Delay(millisekunden);
            await route.ContinueAsync();
        });

    // Verzögert nur die Listenabrufe mit genau diesem Suchtext; alle anderen Abrufe laufen sofort.
    public Task VerzoegereListeMitSuchtextAsync(string suchtext, int millisekunden) =>
        seite.RouteAsync(new Regex("/api/personen\\?"), async route =>
        {
            var gesucht = System.Web.HttpUtility.ParseQueryString(new Uri(route.Request.Url).Query)["q"];
            if (gesucht == suchtext)
            {
                await Task.Delay(millisekunden);
            }

            await route.ContinueAsync();
        });

    public Task BeantworteListeAsync(int status, string inhalt) =>
        seite.RouteAsync(new Regex("/api/personen\\?"), route =>
            route.FulfillAsync(new RouteFulfillOptions { Status = status, ContentType = "application/json", Body = inhalt }));

    public Task BeantworteAnlegenAsync(int status, string inhalt, string inhaltstyp = "application/json") =>
        seite.RouteAsync(new Regex("/api/personen$"), route =>
            route.FulfillAsync(new RouteFulfillOptions { Status = status, ContentType = inhaltstyp, Body = inhalt }));

    public Task BeantworteAnlegenMitAnmeldungAsync(int status, string code) =>
        seite.RouteAsync(new Regex("/api/benutzer$"), route =>
            route.FulfillAsync(new RouteFulfillOptions
            {
                Status = status, ContentType = "application/json",
                Body = System.Text.Json.JsonSerializer.Serialize(new { fehler = code })
            }));

    public Task VerzoegereAnlegenAsync(int millisekunden) =>
        seite.RouteAsync(new Regex("/api/personen$"), async route =>
        {
            await Task.Delay(millisekunden);
            await route.ContinueAsync();
        });

    public Task VerzoegereBeideAnlegewegeAsync(int millisekunden) =>
        seite.RouteAsync(new Regex("/api/(personen|benutzer)$"), async route =>
        {
            if (route.Request.Method == "POST")
            {
                await Task.Delay(millisekunden);
            }

            await route.ContinueAsync();
        });

    public async Task<Anlegeanfrage[]> SammleAnlegewegeAsync(Func<Task> handlung)
    {
        var wege = new System.Collections.Concurrent.ConcurrentQueue<Anlegeanfrage>();
        void Merke(object? _, IRequest anfrage)
        {
            var pfad = new Uri(anfrage.Url).AbsolutePath;
            if (anfrage.Method == "POST" && pfad is "/api/personen" or "/api/benutzer")
            {
                using var json = System.Text.Json.JsonDocument.Parse(anfrage.PostData!);
                var felder = json.RootElement.EnumerateObject().Select(feld => feld.Name).ToArray();
                wege.Enqueue(new Anlegeanfrage(pfad, felder));
            }
        }

        seite.Request += Merke;
        try
        {
            await handlung();
        }
        finally
        {
            seite.Request -= Merke;
        }

        return wege.ToArray();
    }

    internal sealed record Anlegeanfrage(string Pfad, string[] Felder);

    public Task BrichAnlegenAbAsync() =>
        seite.RouteAsync(new Regex("/api/personen$"), route => route.AbortAsync("connectionreset"));

    public Task HebeAbfangenAufAsync() => seite.UnrouteAllAsync();
}
