using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Browser-Treiber des Bausteins „Kürzel ändern“ (B0621, B0625): Selektoren, Wege und Anfragezähler nur hier.
internal sealed partial class Kuerzeldialog(IPage seite)
{
    private int _pruefanfragen;
    private int _wechselanfragen;
    private string? _standDerLetztenBestaetigung;

    public ILocator Dialog => seite.GetByRole(AriaRole.Dialog, new() { Name = "Kürzel ändern" });
    public ILocator NeuesKuerzel => Dialog.GetByLabel("Neues Kürzel", new() { Exact = true });
    public ILocator FolgenPruefen => Dialog.GetByRole(AriaRole.Button, new() { Name = "Folgen prüfen", Exact = true });
    public ILocator KuerzelAendern => Dialog.GetByRole(AriaRole.Button, new() { Name = "Kürzel ändern", Exact = true });
    public ILocator Abbrechen => Dialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen", Exact = true });
    public ILocator ListeNeuLaden => Dialog.GetByRole(AriaRole.Button, new() { Name = "Liste neu laden", Exact = true });
    public ILocator Bestaetigung => Dialog.GetByLabel("Ich habe die Folgen gelesen und will das Kürzel ändern.", new() { Exact = true });
    public ILocator Folgenueberschrift => seite.Locator("#kuerzel-folgen-titel");
    public ILocator Folgensaetze => seite.Locator("#kuerzel-folgen-liste li");
    public ILocator Sperre => seite.Locator("#kuerzel-sperre");
    public ILocator Feldfehler => seite.Locator("#kuerzel-neu-fehler");
    public ILocator Dialogmeldung => seite.Locator("#kuerzel-dialogmeldung");
    public ILocator Personenzeile => seite.Locator("#kuerzel-person");

    public int Pruefanfragen => Volatile.Read(ref _pruefanfragen);

    public int Wechselanfragen => Volatile.Read(ref _wechselanfragen);

    public string? StandDerLetztenBestaetigung => Volatile.Read(ref _standDerLetztenBestaetigung);

    public ILocator Folgen => seite.Locator("#kuerzel-folgen");

    public ILocator Zeilenaktion(string name) => seite.GetByRole(AriaRole.Button, new() { Name = $"Kürzel ändern · {name}", Exact = true });

    public ILocator ZeilenaktionDerPerson(string kuerzel) => seite.Locator($"#personen-zeilen button[data-kuerzel='{kuerzel}'][data-aktion=kuerzel]");

    public ILocator AlleZeilenaktionen => seite.Locator("#personen-zeilen button[data-kuerzel][data-aktion=kuerzel]");

    public ILocator Aktionsspaltenkopf => seite.Locator("#personen-aktionen-kopf");

    public ILocator HinweisBeimAnlegenEinerPerson => seite.Locator("#personen-kuerzel-hilfe");

    public ILocator HinweisBeimAnlegenEinesBenutzers => seite.Locator("#personen-kuerzel-hilfe");

    public Task PruefeWechselwegDerAnwendungAsync(string name, string alt, string neu) =>
        PruefeWechselwegAsync(Zeilenaktion(name), "anwendungen", alt, neu);

    public Task PruefeWechselwegDerPersonAsync(string name, string alt, string neu) =>
        PruefeWechselwegAsync(Zeilenaktion(name), "personen", alt, neu);

    public Task PruefeWechselwegDesBenutzersAsync(string alt, string neu)
    {
        var zeile = new Benutzermaske(seite).ZeileVon(alt);
        return PruefeWechselwegAsync(zeile.Locator("button[data-aktion=kuerzel]"), "personen", alt, neu);
    }

    private async Task PruefeWechselwegAsync(ILocator aktion, string namensraum, string alt, string neu)
    {
        var anfragen = new System.Collections.Concurrent.ConcurrentQueue<string>();
        void MerkeAnfrage(object? _, IRequest anfrage)
        {
            var ziel = new Uri(anfrage.Url).PathAndQuery;
            if (ziel.EndsWith("/kuerzel", StringComparison.Ordinal) || ziel.Contains("/kuerzel-folgen?", StringComparison.Ordinal))
            {
                anfragen.Enqueue($"{anfrage.Method} {ziel}");
            }
        }

        seite.Request += MerkeAnfrage;
        try
        {
            await aktion.ClickAsync();
            await PruefeFolgenAsync(neu);
            await Bestaetigung.CheckAsync();
            await KuerzelAendern.ClickAsync();
            await Assertions.Expect(Dialog).ToBeHiddenAsync();
            var zielpfad = $"/api/{namensraum}/{alt}";
            Assert.That(anfragen, Is.EqualTo(new[] { $"GET {zielpfad}/kuerzel-folgen?neu={neu}", $"PUT {zielpfad}/kuerzel" }));
        }
        finally
        {
            seite.Request -= MerkeAnfrage;
        }
    }

    public void ZaehleAnfragen()
    {
        seite.Request += (_, anfrage) =>
        {
            var istPruefung = anfrage.Method == "GET" && anfrage.Url.Contains("/kuerzel-folgen?", StringComparison.Ordinal);
            var istWechsel = anfrage.Method == "PUT" && Wechselweg().IsMatch(anfrage.Url);
            if (istPruefung)
            {
                Interlocked.Increment(ref _pruefanfragen);
            }

            if (istWechsel)
            {
                anfrage.Headers.TryGetValue("if-match", out var stand);
                Volatile.Write(ref _standDerLetztenBestaetigung, stand);
                Interlocked.Increment(ref _wechselanfragen);
            }
        };
    }

    // Hält jede Antwort des Wechsels um die genannte Zeit zurück (verzögerter Server für Doppelklick und späte Antworten).
    public Task VerzoegereWechselAsync(int millisekunden) =>
        seite.RouteAsync(Wechselweg(), async route =>
        {
            await Task.Delay(millisekunden);
            await route.ContinueAsync();
        });

    // Hält jede Listenantwort (Personen und Benutzer, Suche eingeschlossen) um die genannte Zeit zurück; nach dem ersten Laden setzen.
    public Task VerzoegereListenAsync(int millisekunden) =>
        seite.RouteAsync(Listenweg(), async route =>
        {
            await Task.Delay(millisekunden);
            await route.ContinueAsync();
        });

    // Nur Tastatur: Folgen mit Enter im Feld prüfen, Haken mit Leertaste, „Kürzel ändern“ mit Enter.
    public async Task WechsleMitTastaturAsync(string neu)
    {
        await NeuesKuerzel.FillAsync(neu);
        await seite.Keyboard.PressAsync("Enter");
        await Folgenueberschrift.WaitForAsync();
        await Bestaetigung.FocusAsync();
        await seite.Keyboard.PressAsync("Space");
        await KuerzelAendern.FocusAsync();
        await seite.Keyboard.PressAsync("Enter");
    }

    // Beschreibt das fokussierte Element alle 50 ms für die Dauer; „BODY“ heißt: der Fokus liegt auf keinem Ziel.
    public async Task<IReadOnlyList<string>> BeobachteFokusAsync(int millisekunden)
    {
        var beobachtet = new List<string>();
        var ende = DateTime.UtcNow.AddMilliseconds(millisekunden);
        while (DateTime.UtcNow < ende)
        {
            beobachtet.Add(await seite.EvaluateAsync<string>("() => document.activeElement === null ? 'null' : document.activeElement.tagName"));
            await seite.WaitForTimeoutAsync(50);
        }

        return beobachtet;
    }

    public Task BrichWechselAbAsync() => seite.RouteAsync(Wechselweg(), route => route.AbortAsync());

    // Die Antwort auf die Warnung bleibt die echte, nur ihr Stand (ETag) gehört danach einer anderen Person: der Server weist den Wechsel selbst ab.
    // Im Browser statt über route.FetchAsync: der Abruf des Treibers kennt die lokale Zertifizierungsstelle der Testinstanz nicht.
    public Task SchreibeStandDerWarnungUmAsync(string stand) => seite.EvaluateAsync("""
        stand => {
          const abrufen = window.fetch;
          window.kanbanEEchtesFetch = window.kanbanEEchtesFetch ?? abrufen;
          window.fetch = async (...teile) => {
            const antwort = await abrufen(...teile);
            const pfad = new URL(typeof teile[0] === "string" ? teile[0] : teile[0].url, location.href).pathname;
            if (!/^\/api\/(personen|anwendungen)\/[^/]+\/kuerzel-folgen$/.test(pfad) || antwort.status !== 200) {
              return antwort;
            }
            const koepfe = new Headers(antwort.headers);
            koepfe.set("ETag", stand);
            return new Response(await antwort.blob(), { status: 200, headers: koepfe });
          };
        }
        """, stand);

    public Task LasseStandDerWarnungUnveraendertAsync() => seite.EvaluateAsync("() => { window.fetch = window.kanbanEEchtesFetch ?? window.fetch; }");

    // Der Server antwortet auf den Wechsel mit 412 und dem genannten Code (auch mit dem eines fremden Namensraums).
    public Task MeldeAusgetauschtesZielAsync(string code) =>
        seite.RouteAsync(Wechselweg(), route => route.FulfillAsync(new()
        {
            Status = 412,
            ContentType = "application/json",
            Body = System.Text.Json.JsonSerializer.Serialize(new { fehler = code })
        }));

    public async Task PruefeFolgenAsync(string neu)
    {
        await NeuesKuerzel.FillAsync(neu);
        await FolgenPruefen.ClickAsync();
    }

    // Zwei Klicks in derselben Aufgabe des Browsers: ein Doppelklick der Maus trifft nach der Layoutverschiebung durch die
    // Statuszeile oft nicht mehr denselben Knopf und beweist darum keine Sendesperre.
    public Task KlickeKuerzelAendernZweimalSofortAsync() =>
        KuerzelAendern.EvaluateAsync("knopf => { knopf.click(); knopf.click(); }");

    public Task<string?> FokussiertesElementAsync() =>
        seite.EvaluateAsync<string?>("() => document.activeElement === null ? null : (document.activeElement.id || document.activeElement.getAttribute('aria-label') || document.activeElement.tagName)");

    public Task<bool> IstFokusSichtbarAsync() => seite.EvaluateAsync<bool>("() => document.activeElement !== document.body && document.activeElement.matches(':focus-visible')");

    public Task<object?> FremdtextAusgefuehrtAsync() => seite.EvaluateAsync<object?>("() => window.__x");

    [GeneratedRegex(@"/api/(personen|anwendungen)/[^/?]+/kuerzel$")]
    private static partial Regex Wechselweg();

    [GeneratedRegex(@"/api/(personen|benutzer)\?")]
    private static partial Regex Listenweg();
}
