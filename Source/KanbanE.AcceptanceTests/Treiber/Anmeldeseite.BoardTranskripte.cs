using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Einrichten · Transkripte (R00135 F0100, Artboard D0008 #transkripte): Treiber der Seite — Selektoren stehen nur hier.
internal sealed partial class Anmeldeseite
{
    private ILocator Transkriptwahl(string wert) => _seite.Locator($"#btr-formular input[name=btr-wahl][value={wert}]");

    private ILocator Transkriptmarke(string wert) => _seite.Locator($"#btr-formular label:has(input[value={wert}])");

    public async Task OeffneTranskripteUeberEinrichtenAsync()
    {
        await OeffneAllgemeinUeberEinrichtenAsync();
        await _seite.Locator("#allgemein-navigation").GetByRole(AriaRole.Link, new() { Name = "Transkripte", Exact = true }).ClickAsync();
        await Assertions.Expect(_seite.Locator("#btr-inhalt")).ToBeVisibleAsync();
    }

    public async Task OeffneTranskriptePerAdresseAsync(string slug) =>
        await _seite.EvaluateAsync($"() => {{ window.location.hash = '#/board/{slug}/transkripte'; }}");

    // „wahl|quelle|vorgabe“: die gewählte Option, der Quellsatz, die Beschriftung der dritten Option.
    public async Task SiehtDieTranskriptwahlAsync(string wahl, string quelle, string vorgabeText)
    {
        await Assertions.Expect(_seite.Locator("#btr-inhalt")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#btr-formular input[name=btr-wahl]:checked")).ToHaveValueAsync(wahl);
        await Assertions.Expect(_seite.Locator("#btr-formular input[name=btr-wahl]:checked")).ToHaveCountAsync(1);
        await Assertions.Expect(_seite.Locator("#btr-vorgabe-text")).ToHaveTextAsync(vorgabeText);
        var sichtbar = quelle == "folgt" ? "Dieses Board folgt der Vorgabe der Instanz." : "Dieses Board hat einen eigenen Wert.";
        await Assertions.Expect(_seite.Locator(".btr-quelle:visible")).ToHaveTextAsync(sichtbar);
    }

    public async Task SiehtDieDreiOptionenAsync()
    {
        await Assertions.Expect(_seite.Locator("#btr-formular label")).ToHaveCountAsync(3);
        await Assertions.Expect(_seite.Locator("#btr-formular label").Nth(0)).ToHaveTextAsync("an");
        await Assertions.Expect(_seite.Locator("#btr-formular label").Nth(1)).ToHaveTextAsync("aus");
        await Assertions.Expect(_seite.Locator("#btr-formular label").Nth(2)).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("^Vorgabe \\(derzeit (an|aus)\\)$"));
    }

    public async Task WaehltTranskriptAsync(string wert) => await Transkriptmarke(wert).ClickAsync();

    // Während des Sendens ist die Gruppe gesperrt; der Versuch trotzdem ist der Test, kein Bedienweg.
    public async Task VersuchtTrotzSperreTranskriptZuWaehlenAsync(string wert) => await Transkriptmarke(wert).ClickAsync(new() { Force = true });

    public async Task WaehltTranskriptMitDerTastaturAsync(string taste)
    {
        await _seite.Locator("#btr-formular input[name=btr-wahl]:checked").FocusAsync();
        await _seite.Keyboard.PressAsync(taste);
    }

    public async Task SiehtDenTranskripthinweisAsync(string text) => await Assertions.Expect(_seite.Locator("#btr-status")).ToHaveTextAsync(text);

    public async Task SiehtKeinRechtBeiDenTranskriptenAsync()
    {
        await Assertions.Expect(_seite.Locator("#btr-ueberschrift")).ToHaveTextAsync("Kein Recht");
        await Assertions.Expect(_seite.Locator("#btr-ueberschrift")).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator("#btr-sperrtext")).ToHaveTextAsync("Du hast kein Recht, die Transkripterfassung für dieses Board einzurichten.");
        await Assertions.Expect(_seite.Locator("#btr-zum-board")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#btr-inhalt")).ToBeHiddenAsync();
    }

    public async Task SiehtDasBoardNichtBeiDenTranskriptenAsync()
    {
        await Assertions.Expect(_seite.Locator("#btr-ueberschrift")).ToHaveTextAsync("Board nicht gefunden");
        await Assertions.Expect(_seite.Locator("#btr-sperrtext")).ToHaveTextAsync("Unter dieser Adresse gibt es kein Board, das du sehen kannst.");
        await Assertions.Expect(_seite.Locator("#btr-zur-auswahl")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#btr-inhalt")).ToBeHiddenAsync();
    }

    public async Task SiehtDenTranskriptfehlerAsync(string text)
    {
        await Assertions.Expect(_seite.Locator("#btr-fehler")).ToHaveTextAsync(text);
        await Assertions.Expect(_seite.Locator("#btr-fehler")).ToBeFocusedAsync();
    }

    public async Task SiehtDieWarnungKeineBestaetigungBeiDenTranskriptenAsync(bool sichtbar)
    {
        if (sichtbar)
        {
            await Assertions.Expect(_seite.Locator("#btr-unbestaetigt")).ToBeVisibleAsync();
            await Assertions.Expect(_seite.Locator("#btr-unbestaetigt-text")).ToHaveTextAsync("Keine Bestätigung erhalten. Die Einstellung kann trotzdem gespeichert worden sein.");
        }
        else
        {
            await Assertions.Expect(_seite.Locator("#btr-unbestaetigt")).ToBeHiddenAsync();
        }
    }

    public async Task LaedtDenNeuenTranskriptstandAsync() => await _seite.Locator("#btr-neuer-stand").ClickAsync();

    // Die Abnahme-Proben der Nacharbeit: nach ausgebliebener Bestätigung, nach dem Verlassen des Reiters, nach gescheitertem und erfolgreichem Lesen.
    public async Task WechseltInDenReiterBerichteAsync(string slug)
    {
        await _seite.EvaluateAsync($"() => {{ window.location.hash = '#/board/{slug}/berichte'; }}");
        await Assertions.Expect(_seite.Locator("#board-transkripte")).ToBeHiddenAsync();
    }

    // Frei heißt: nichts im Formular ist gesperrt oder belegt, keine Warnung steht mehr da.
    public async Task DieTranskriptwahlIstFreiAsync()
    {
        await Assertions.Expect(_seite.Locator("#btr-formular")).ToHaveAttributeAsync("aria-busy", "false");
        await Assertions.Expect(_seite.Locator("#btr-formular [aria-disabled=true]")).ToHaveCountAsync(0);
        await Assertions.Expect(_seite.Locator("#btr-unbestaetigt")).ToBeHiddenAsync();
    }

    public async Task DieTranskriptwahlIstNachAusgebliebenerBestaetigungGesperrtAsync()
    {
        await Assertions.Expect(_seite.Locator("#btr-formular")).ToHaveAttributeAsync("aria-busy", "true");
        await Assertions.Expect(_seite.Locator("#btr-formular input[name=btr-wahl][aria-disabled=true]")).ToHaveCountAsync(3);
    }

    public async Task KlicktErneutLadenAsync() => await _seite.Locator("#btr-neu-laden").ClickAsync();

    public async Task SiehtDenLadefehlerDerTranskripteAsync() => await Assertions.Expect(_seite.Locator("#btr-ladefehler")).ToBeVisibleAsync();

    // Tastatur: der Fokus liegt auf dem Ausweg; Enter bzw. Leertaste lösen ihn aus.
    public async Task NeuenTranskriptstandIstFokussiertAsync() => await Assertions.Expect(_seite.Locator("#btr-neuer-stand")).ToBeFocusedAsync();

    public async Task DrueckeTasteAsync(string taste) => await _seite.Keyboard.PressAsync(taste);

    public async Task FokussiertNeuenTranskriptstandAsync() => await _seite.Locator("#btr-neuer-stand").FocusAsync();

    public async Task DieGewaehlteTranskriptoptionIstFokussiertAsync() =>
        await Assertions.Expect(_seite.Locator("#btr-formular input[name=btr-wahl]:checked")).ToBeFocusedAsync();

    // Die gesperrte Gruppe hält den Fokus nicht fest (WCAG 2.1.2): Tab geht zum Ausweg, Umschalt+Tab hinaus aus dem Formular.
    public async Task TabUndUmschaltTabFuehrenAusDerTranskriptgruppeAsync()
    {
        var gewaehlt = _seite.Locator("#btr-formular input[name=btr-wahl]:checked");
        await gewaehlt.FocusAsync();
        await _seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(_seite.Locator("#btr-neuer-stand")).ToBeFocusedAsync();
        await gewaehlt.FocusAsync();
        await _seite.Keyboard.PressAsync("Shift+Tab");
        Assert.That(await _seite.EvaluateAsync<bool>("() => document.activeElement.closest('#btr-formular') === null"), Is.True, "Umschalt+Tab führt aus der gesperrten Gruppe hinaus");
    }

    public async Task TabVomUeberschriftZumErneutLadenAsync()
    {
        await Assertions.Expect(_seite.Locator("#btr-ueberschrift")).ToBeFocusedAsync();
        await _seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(_seite.Locator("#btr-neu-laden")).ToBeFocusedAsync();
    }

    // Rückkehr zum Fenster: der Browser meldet es der Seite als „focus“ des Fensters.
    public async Task KehrtZumFensterZurueckAsync() => await _seite.EvaluateAsync("() => window.dispatchEvent(new Event('focus'))");

    public async Task DieTranskripteHabenKeinWaagrechtesScrollenAsync()
    {
        var breiter = await _seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");
        Assert.That(breiter, Is.False, "kein waagrechtes Scrollen auf der Seite „Transkripte“");
    }

    // Beobachtet die Aufrufe des Wegs: Methode und Körper je Schreibaufruf; hält sie auf Wunsch an oder lässt die Antwort verloren gehen (Netz).
    public async Task<Transkriptsteuerung> BeobachtetDieTranskriptwahlAsync()
    {
        var steuerung = new Transkriptsteuerung();
        await _seite.RouteAsync("**/api/boards/*/transkripte", async route =>
        {
            if (route.Request.Method == "GET")
            {
                steuerung.ZaehleLesung();
                if (steuerung.LesenScheitert)
                {
                    await route.AbortAsync();
                    return;
                }

                await route.ContinueAsync();
                return;
            }

            steuerung.Aufrufe.Enqueue($"{route.Request.Method} {route.Request.PostData}".TrimEnd());
            if (steuerung.Anhalten)
            {
                await steuerung.WarteAsync();
            }

            if (steuerung.AntwortVerloren)
            {
                await using var anfragen = await _playwright.APIRequest.NewContextAsync(new() { IgnoreHTTPSErrors = true, StorageState = await _kontext.StorageStateAsync() });
                await anfragen.FetchAsync(route.Request.Url, new() { Method = route.Request.Method, Headers = route.Request.Headers.Where(zeile => !new[] { "host", "content-length", "cookie", "accept-encoding" }.Contains(zeile.Key, StringComparer.OrdinalIgnoreCase)), DataByte = route.Request.PostDataBuffer });
                await route.AbortAsync();
                return;
            }

            await route.ContinueAsync();
        });
        return steuerung;
    }

    public async Task DieTastaturFuehrtDurchDieTranskriptwahlMitSichtbaremFokusAsync()
    {
        await _seite.Locator("#btr-navigation a").Last.FocusAsync();
        await _seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(_seite.Locator("#btr-formular input[name=btr-wahl]:checked")).ToBeFocusedAsync();
        var ring = await Feldkontrast.MissFokusringAsync();
        Assert.That(ring.Breite == 2 && Math.Abs(ring.Abstand) == 2, Is.True, $"Ring {ring.Breite} px, Abstand {ring.Abstand}");
        Assert.That(ring.Kontrast >= 4.5 && ring.IstSichtbar, Is.True, $"Fokusring der gewählten Option: {ring.Kontrast:0.00}:1");
        await _seite.Keyboard.PressAsync("Shift+Tab");
        Assert.That(await _seite.EvaluateAsync<string>("() => document.activeElement.name ?? ''"), Is.Not.EqualTo("btr-wahl"), "die Gruppe ist eine Tab-Station, Umschalt+Tab verlässt sie");
    }

    public async Task JederTextDerTranskripteHaelt45ZuEinInAllenThemenBei360PixelAsync()
    {
        var befunde = new List<string>();
        var gefunden = new HashSet<string>();
        foreach (var thema in Enum.GetValues<Feldthema>())
        {
            await Feldkontrast.StelleDarstellungEinAsync(thema, 360);
            var knoten = await Feldkontrast.MissAlleTextknotenAsync();
            gefunden.UnionWith(knoten.Select(k => k.Text));
            befunde.AddRange(knoten.Where(k => k.Kontrast < 4.5).Select(k => $"{thema}: „{k.Text}“ ({k.Ort}) {k.Kontrast:0.00}:1"));
        }

        foreach (var anfang in new[] { "Gilt für Transkripte, die danach", "Dieses Board folgt der Vorgabe der I", "Die Wahl gilt nur für dieses Boar" })
        {
            Assert.That(gefunden.Any(text => text.StartsWith(anfang, StringComparison.Ordinal)), Is.True, $"Positivkontrolle: die Abtastung hat „{anfang}“ gefunden");
        }

        Assert.That(befunde, Is.Empty, string.Join(Environment.NewLine, befunde));
    }

    // Die gewählte Option erkennt, wer nicht nur Farben sieht: Kreis und Fettdruck.
    public async Task DieGewaehlteOptionIstNichtNurDurchFarbeErkennbarAsync(string wert)
    {
        var gewicht = await Transkriptmarke(wert).EvaluateAsync<string>("el => getComputedStyle(el).fontWeight");
        Assert.That(int.Parse(gewicht), Is.GreaterThanOrEqualTo(600), "Fettdruck an der gewählten Option");
        Assert.That(await Transkriptwahl(wert).IsCheckedAsync(), Is.True, "der Kreis ist markiert");
    }

    internal sealed class Transkriptsteuerung
    {
        private readonly TaskCompletionSource _frei = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public System.Collections.Concurrent.ConcurrentQueue<string> Aufrufe { get; } = new();

        public volatile bool Anhalten;

        public volatile bool AntwortVerloren;

        public volatile bool LesenScheitert;

        private int _lesungen;

        public int Lesungen => Volatile.Read(ref _lesungen);

        public void ZaehleLesung() => Interlocked.Increment(ref _lesungen);

        public Task WarteAsync() => _frei.Task;

        public void Gib() => _frei.TrySetResult();
    }
}
