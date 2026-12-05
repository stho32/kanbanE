using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class LiveKarte(IPage seite)
{
    public async Task ZeigtKlasseWieImFensterAsync(Guid aufgabe, string? bezeichnung)
    {
        await ZeigtKartenklasseAsync(aufgabe, bezeichnung);
        if (bezeichnung is null)
        {
            return;
        }

        var linieImFenster = await seite.Locator(".klassenkopf-farbfeld:not([hidden])").EvaluateAsync<string>(
            "feld => getComputedStyle(feld).backgroundColor");
        await Expect(Karte(aufgabe).Locator(".karte-klassenfarbe")).ToHaveCSSAsync("background-color", linieImFenster);
    }

    public async Task ZeigtKartenklasseAsync(Guid aufgabe, string? bezeichnung)
    {
        var karte = Karte(aufgabe);
        await Expect(karte).ToHaveCountAsync(1);
        var chip = karte.Locator(".karte-klasse");
        if (bezeichnung is null)
        {
            await Expect(chip).ToHaveCountAsync(0);
            await Expect(karte).ToHaveCSSAsync("border-inline-start-width", "1px");
            return;
        }

        await Expect(chip).ToHaveTextAsync(bezeichnung);
    }

    public Task IstFokussiertAsync(Guid aufgabe) => Expect(Kartenlink(aufgabe)).ToBeFocusedAsync();

    public Task LadeNeuAsync() => seite.ReloadAsync();

    public Task FokussiereAsync(Guid aufgabe) => Kartenlink(aufgabe).FocusAsync();

    public Task<string> AnsageAsync() => seite.Locator("#board-ansage").InnerTextAsync();

    public Task ZeigtMetadatumAsync(Guid aufgabe, string text) =>
        Expect(Kartenlink(aufgabe).Locator("..").GetByText(text, new() { Exact = true })).ToBeVisibleAsync();

    public Task ZeigtSignalAsync(Guid aufgabe, string text) =>
        Expect(Karte(aufgabe).GetByRole(AriaRole.Img, new() { Name = $"Signal: {text}", Exact = true })).ToBeVisibleAsync();

    public Task KartenlinkHeisstAsync(Guid aufgabe, string name) =>
        Expect(Kartenlink(aufgabe)).ToHaveAccessibleNameAsync(name);

    public Task KarteWirdNichtAngezeigtAsync(Guid aufgabe) => Expect(Kartenlink(aufgabe)).ToHaveCountAsync(0);

    public async Task GreifeKarteAsync(Guid aufgabe)
    {
        var karte = Karte(aufgabe);
        var rect = await karte.BoundingBoxAsync() ?? throw new InvalidOperationException("Die Karte fehlt.");
        await seite.Mouse.MoveAsync(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
        await seite.Mouse.DownAsync();
        await seite.Mouse.MoveAsync(rect.X + rect.Width / 2 + 20, rect.Y + rect.Height / 2);
        await KarteWirdGehaltenAsync();
    }

    public Task KarteWirdGehaltenAsync() => Expect(seite.Locator(".zieh-karte")).ToHaveCountAsync(1);

    public async Task BrichZugAbAsync()
    {
        await seite.Keyboard.PressAsync("Escape");
        await seite.Mouse.UpAsync();
    }

    public async Task ZieheInSpalteAsync(Guid aufgabe, int ziel)
    {
        await GreifeKarteAsync(aufgabe);
        await LasseAufSpalteFallenAsync(ziel);
    }

    // Die gehaltene Karte oben in die Zielspalte legen und loslassen.
    public async Task LasseAufSpalteFallenAsync(int ziel)
    {
        var liste = seite.Locator($".bahn[data-spalte='{ziel}'] .karten");
        var rect = await liste.BoundingBoxAsync() ?? throw new InvalidOperationException("Die Zielspalte fehlt.");
        await seite.Mouse.MoveAsync(rect.X + rect.Width / 2, rect.Y + 12, new() { Steps = 8 });
        await Expect(liste.Locator(".zieh-einfuegemarke")).ToBeVisibleAsync();
        await seite.Mouse.UpAsync();
    }

    public async Task<(Task Angefragt, Action Freigeben)> HalteDenNaechstenZugAnAsync()
    {
        var angefragt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await seite.RouteAsync("**/bewegen", async route =>
        {
            angefragt.TrySetResult();
            await freigabe.Task;
            await route.FallbackAsync();
        }, new() { Times = 1 });
        return (angefragt.Task, () => freigabe.TrySetResult());
    }

    public async Task BeobachteStroemeNachNeuladenAsync()
    {
        await seite.AddInitScriptAsync("""
            window.stromprobe = [];
            window.weckrufe = [];
            const BrowserEventSource = window.EventSource;
            window.EventSource = class extends BrowserEventSource {
              constructor(...parameter) {
                super(...parameter);
                window.stromprobe.push(this);
                this.addEventListener("aufgabe.geaendert", ereignis => window.weckrufe.push(ereignis.data));
              }
            };
            """);
        await LadeNeuAsync();
    }

    public Task WarteAufWeckrufeAsync(int erwartet) =>
        seite.WaitForFunctionAsync("anzahl => window.weckrufe.length >= anzahl", erwartet, new() { Timeout = 10_000 });

    public Task<int> AnzahlStroemeAsync() => seite.EvaluateAsync<int>("() => window.stromprobe.length");

    public Task LasseStromUnerreichbarAsync() =>
        seite.RouteAsync("**/api/ereignisse?board=*", route => route.FulfillAsync(new() { Status = 204 }));

    public Task WarteAufStromzahlAsync(int erwartet) =>
        seite.WaitForFunctionAsync("anzahl => window.stromprobe.length === anzahl", erwartet, new() { Timeout = 10_000 });

    public Task SendeWeckrufAsync(int strom, string daten) =>
        seite.EvaluateAsync("([strom, data]) => window.stromprobe[strom].dispatchEvent(new MessageEvent('aufgabe.geaendert', { data }))",
            new object[] { strom, daten });

    // Ein gestellter Rahmen der Art `art` am n-ten Strom der Seite: der Server baut nur gültige Rahmen, feindliche gibt es nur so (Matrix I0070 N3).
    public Task SendeRahmenAsync(int strom, string art, string daten) =>
        seite.EvaluateAsync("([strom, art, data]) => window.stromprobe[strom].dispatchEvent(new MessageEvent(art, { data }))",
            new object[] { strom, art, daten });

    public Task<int> OffeneStroemeAsync() =>
        seite.EvaluateAsync<int>("() => window.stromprobe.filter(strom => strom.readyState !== EventSource.CLOSED).length");

    // Beendet die gehaltene Geste auf einem der Wege, die der Browser kennt (Matrix I0070 O6).
    public Task BeendeDenZugAsync(string weg) => weg switch
    {
        "Escape" => seite.Keyboard.PressAsync("Escape"),
        "blur" => seite.EvaluateAsync("() => window.dispatchEvent(new Event('blur'))"),
        "visibilitychange" => seite.EvaluateAsync("""
            () => {
              Object.defineProperty(document, 'visibilityState', { configurable: true, get: () => 'hidden' });
              document.dispatchEvent(new Event('visibilitychange'));
            }
            """),
        "pointercancel" => seite.EvaluateAsync("() => window.dispatchEvent(new PointerEvent('pointercancel', { pointerId: 1 }))"),
        "pointerup" => seite.Mouse.UpAsync(),
        _ => throw new ArgumentOutOfRangeException(nameof(weg), weg, "unbekannter Weg")
    };

    // Genau eine Kopie der Karte steht im Board, und sie hat den Fokus (nach einem fremden Zug sind zwischendurch zwei Kopien oder keine zulässig).
    public async Task IstGenauEinmalVorhandenUndFokussiertAsync(Guid aufgabe)
    {
        await Expect(Kartenlink(aufgabe)).ToHaveCountAsync(1);
        await Expect(Kartenlink(aufgabe)).ToBeFocusedAsync();
    }

    // Der Fokus steht nie auf `body`: ein Mensch mit Tastatur verlöre sonst seinen Platz (WCAG 2.4.3).
    public async Task FokusStehtNichtAufBodyAsync()
    {
        var ziel = await seite.EvaluateAsync<string>("() => document.activeElement?.tagName ?? 'keiner'");
        Assert.That(ziel, Is.Not.EqualTo("BODY").And.Not.EqualTo("keiner"), "der Fokus ging verloren");
    }

    public Task KartenlisteIstFokussiertAsync(int spalte) =>
        Expect(seite.Locator($".bahn[data-spalte='{spalte}'] .karten")).ToBeFocusedAsync();

    // Der Kartenlink liegt ganz in den Ausschnitten von Bahnen, Kartenliste und Fenster: sein Fokusring ist zu sehen (WCAG 2.4.7, 2.4.11).
    // Die Antwort nennt bei Misserfolg die Lage (Link, Bahnen, Liste, Fenster), damit der Test sie im Befund zeigt.
    public async Task<string> KartenlinkLageAsync(Guid aufgabe)
    {
        var lage = await seite.EvaluateAsync<string>("""
            kennung => {
              const link = document.querySelector(`a.karte-link[data-aufgabe-link='${kennung}']`);
              if (link === null) return "fehlt";
              const runde = a => ({ links: Math.round(a.left), oben: Math.round(a.top), rechts: Math.round(a.right), unten: Math.round(a.bottom) });
              const r = link.getBoundingClientRect();
              const ausschnitte = { bahnen: document.getElementById("bahnen").getBoundingClientRect(), liste: link.closest(".karten").getBoundingClientRect(),
                fenster: { left: 0, top: 0, right: window.innerWidth, bottom: window.innerHeight } };
              const innen = Object.values(ausschnitte).every(a => r.left >= a.left && r.right <= a.right && r.top >= a.top && r.bottom <= a.bottom);
              return (innen ? "sichtbar" : "verdeckt") + " " + JSON.stringify({ link: runde(r), bahnen: runde(ausschnitte.bahnen),
                liste: runde(ausschnitte.liste), fenster: runde(ausschnitte.fenster) });
            }
            """, aufgabe.ToString());
        return lage;
    }

    public Task<double[]> SeitenscrollAsync() => seite.EvaluateAsync<double[]>("() => [window.scrollX, window.scrollY]");

    public Task<int> AnzahlKartenImBoardAsync() => seite.Locator("a.karte-link").CountAsync();

    public Task<bool> SeitentextUndMarkupEnthaeltAsync(string text) =>
        seite.EvaluateAsync<bool>("text => document.documentElement.outerHTML.includes(text)", text);

    public Task<int> AnzahlElementeAsync(string selektor) => seite.Locator("#board-bereich").Locator(selektor).CountAsync();

    public Task<bool> MarkenCodeLiefAsync() => seite.EvaluateAsync<bool>("() => window.__x !== undefined");

    public Task MeldeAufgabeAsync(int strom, Guid aufgabe) => SendeWeckrufAsync(strom, $$"""{"aufgabe":"{{aufgabe}}"}""");

    public async Task<IResponse> WarteAufSpaltenantwortAsync(string board, int? spalte = null)
    {
        var spaltenmuster = spalte?.ToString() ?? @"\d+";
        var pfad = new Regex($@"/api/boards/{Regex.Escape(board)}/spalten/{spaltenmuster}/karten\?");
        var antwort = await seite.WaitForResponseAsync(
            antwort => antwort.Request.Method == "GET" && pfad.IsMatch(antwort.Url), new() { Timeout = 10_000 });
        await antwort.FinishedAsync();
        return antwort;
    }

    public async Task<IResponse> WarteAufSignalantwortAsync()
    {
        var antwort = await seite.WaitForResponseAsync(
            antwort => antwort.Request.Method == "GET" && new Uri(antwort.Url).AbsolutePath == "/api/signale", new() { Timeout = 10_000 });
        await antwort.FinishedAsync();
        return antwort;
    }

    public Func<int> ZaehleAufgabenlesungen(Guid aufgabe)
    {
        var anzahl = 0;
        seite.Request += (_, anfrage) =>
        {
            if (anfrage.Method == "GET" && new Uri(anfrage.Url).AbsolutePath == $"/api/aufgaben/{aufgabe}")
            {
                Interlocked.Increment(ref anzahl);
            }
        };
        return () => Volatile.Read(ref anzahl);
    }

    public Func<string[]> ZaehleLesungen()
    {
        var lesungen = new ConcurrentQueue<string>();
        seite.Request += (_, anfrage) =>
        {
            var pfad = new Uri(anfrage.Url).AbsolutePath;
            if (anfrage.Method == "GET" && Regex.IsMatch(pfad, @"^/api/boards/[^/]+/spalten/\d+/karten$")
                && !anfrage.Headers.ContainsKey("x-spaltenprobe"))
            {
                lesungen.Enqueue(pfad);
            }
        };
        return lesungen.ToArray;
    }

    // Zählt, wie oft der Knoten einer Bahn ersetzt wurde: dasselbe Neuzeichnen zweimal ist an der Zahl ablesbar, nicht am Endstand.
    public Task BeobachteBahnersetzungenAsync() => seite.EvaluateAsync("""
        () => {
          window.bahnersetzungen = {};
          const zaehle = eintraege => eintraege.forEach(eintrag => eintrag.removedNodes.forEach(knoten => {
            if (knoten.classList?.contains("bahn")) {
              window.bahnersetzungen[knoten.dataset.spalte] = (window.bahnersetzungen[knoten.dataset.spalte] || 0) + 1;
            }
          }));
          window.bahnbeobachter?.disconnect();
          window.bahnbeobachter = new MutationObserver(zaehle);
          window.bahnbeobachter.observe(document.getElementById("bahnen"), { childList: true });
          window.zaehleBahnersetzungen = () => zaehle(window.bahnbeobachter.takeRecords());
        }
        """);

    public async Task<int> BahnersetzungenAsync(int spalte) => await seite.EvaluateAsync<int>(
        "spalte => { window.zaehleBahnersetzungen(); return window.bahnersetzungen[spalte] || 0; }", spalte);

    // Die Antwort auf die nächste Änderung einer Aufgabe kommt erst nach der Freigabe: der Server hat sie dann längst gespeichert.
    // Die Seite sendet selbst (mit Sitzung und dem Schlüssel-Pin des Browsers) und hält, was der Server antwortet.
    public async Task<(Task Angefragt, Action Freigeben)> HalteDieAntwortDerNaechstenAenderungAnAsync()
    {
        var angefragt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await seite.RouteAsync(new Regex("/api/aufgaben/[0-9a-f-]{36}$"), async route =>
        {
            if (route.Request.Method != "PATCH" || route.Request.Headers.ContainsKey("x-aenderungsprobe") || angefragt.Task.IsCompleted)
            {
                await route.ContinueAsync();
                return;
            }

            var antwort = await seite.EvaluateAsync<System.Text.Json.JsonElement>(
                """
                async ([url, body]) => {
                  const r = await fetch(url, { method: 'PATCH', headers: { Accept: 'application/json', 'Content-Type': 'application/json', 'x-aenderungsprobe': '1' }, body });
                  return { status: r.status, body: await r.text() };
                }
                """, new object?[] { route.Request.Url, route.Request.PostData });
            angefragt.TrySetResult();
            await freigabe.Task;
            await route.FulfillAsync(new() { Status = antwort.GetProperty("status").GetInt32(), ContentType = "application/json",
                Body = antwort.GetProperty("body").GetString() });
        });
        return (angefragt.Task, () => freigabe.TrySetResult());
    }

    public Task WarteAufBestaetigtenZugAsync() =>
        Expect(seite.Locator("#board-ansage")).ToContainTextAsync("liegt jetzt in", new() { Timeout = 10_000 });

    public Task SetzeFenstergroesseAsync(int breite, int hoehe) => seite.SetViewportSizeAsync(breite, hoehe);

    public async Task<(string Name, string? Linie, bool Farbig)> SignalzeichenAsync(Guid aufgabe)
    {
        var zeichen = Karte(aufgabe).Locator(".signal-zeichen");
        await Expect(zeichen).ToHaveCountAsync(1);
        return (await zeichen.GetAttributeAsync("aria-label") ?? "",
            await zeichen.EvaluateAsync<string?>("zeichen => zeichen.style.getPropertyValue('--signal-linie') || null"),
            await zeichen.EvaluateAsync<bool>("zeichen => zeichen.classList.contains('signal-farbig')"));
    }

    public Task WarteAufSignalnamenAsync(Guid aufgabe, string name) =>
        Expect(Karte(aufgabe).Locator(".signal-zeichen")).ToHaveAttributeAsync("aria-label", $"Signal: {name}");

    public Task ZeigtSpaltenfehlerOhneAnlagebehauptungAsync(string spaltenname)
    {
        var meldung = seite.Locator("#board-spalte-fehler");
        return Task.WhenAll(
            Expect(meldung).ToBeVisibleAsync(),
            Expect(meldung).ToContainTextAsync($"Die Spalte „{spaltenname}“ konnte nicht neu geladen werden."),
            Expect(meldung).Not.ToContainTextAsync("angelegt"));
    }

    public Task ZeigtKeinenSpaltenfehlerAsync() => Expect(seite.Locator("#board-spalte-fehler")).ToBeHiddenAsync();

    public Task LadeDieSpalteNeuAsync() => seite.Locator("#board-spalte-neu").ClickAsync();

    public async Task<Guid[]> KartenDerSpalteAsync(int spalte) =>
        (await seite.Locator($".bahn[data-spalte='{spalte}'] a.karte-link").EvaluateAllAsync<string[]>(
            "links => links.map(link => link.dataset.aufgabeLink)")).Select(Guid.Parse).ToArray();

    // Setzt die Spalte auf eine Scrollhöhe und meldet, was danach noch gilt; der Zeichenschritt davor lässt eine Verschiebung sichtbar werden.
    public async Task ScrolleDieSpalteAsync(int spalte, int scrollTop)
    {
        await seite.Locator($".bahn[data-spalte='{spalte}'] .karten").EvaluateAsync("(liste, oben) => { liste.scrollTop = oben; }", scrollTop);
        await seite.EvaluateAsync("() => new Promise(fertig => requestAnimationFrame(() => requestAnimationFrame(fertig)))");
    }

    public Task<double> ScrollhoeheAsync(int spalte) =>
        seite.Locator($".bahn[data-spalte='{spalte}'] .karten").EvaluateAsync<double>("liste => liste.scrollHeight");

    // Scrollt die Bahnen waagerecht ganz nach rechts und meldet die Karte als „außerhalb“, wenn sie dann nicht mehr im Sichtbereich liegt.
    public async Task<double> ScrolleDieBahnenNachRechtsAsync(Guid verlassene)
    {
        await seite.Locator("#bahnen").EvaluateAsync("bahnen => { bahnen.scrollLeft = bahnen.scrollWidth; }");
        await seite.EvaluateAsync("() => new Promise(fertig => requestAnimationFrame(() => requestAnimationFrame(fertig)))");
        var liegtAusserhalb = await seite.EvaluateAsync<bool>("""
            kennung => {
              const bahnen = document.getElementById("bahnen").getBoundingClientRect();
              const karte = document.querySelector(`a.karte-link[data-aufgabe-link='${kennung}']`).getBoundingClientRect();
              return karte.right <= bahnen.left || karte.left >= bahnen.right;
            }
            """, verlassene);
        Assert.That(liegtAusserhalb, Is.True, "die fokussierte Karte liegt waagerecht außerhalb des Sichtbereichs");
        return await seite.Locator("#bahnen").EvaluateAsync<double>("bahnen => bahnen.scrollLeft");
    }

    // Die Bahnen so scrollen, dass die Karte ganz am linken Rand zu sehen ist (der Browser holt eine fokussierte Karte nicht immer von selbst ins Bild).
    public async Task ScrolleDieBahnenZurKarteAsync(Guid aufgabe)
    {
        await seite.EvaluateAsync("""
            kennung => {
              const bahnen = document.getElementById("bahnen");
              const link = document.querySelector(`a.karte-link[data-aufgabe-link='${kennung}']`);
              bahnen.scrollLeft += link.getBoundingClientRect().left - bahnen.getBoundingClientRect().left - 8;
            }
            """, aufgabe.ToString());
        await seite.EvaluateAsync("() => new Promise(fertig => requestAnimationFrame(() => requestAnimationFrame(fertig)))");
    }

    public Task<double> ScrollLinksAsync() => seite.Locator("#bahnen").EvaluateAsync<double>("bahnen => bahnen.scrollLeft");

    public Task<double> ScrollTopAsync(int spalte) =>
        seite.Locator($".bahn[data-spalte='{spalte}'] .karten").EvaluateAsync<double>("liste => liste.scrollTop");

    // Abstand der Karte zur Oberkante der Liste: bleibt er gleich, bleibt die Karte für das Auge am Platz.
    public Task<double> AbstandZurListeAsync(int spalte, Guid aufgabe) =>
        seite.EvaluateAsync<double>("""
            ([spalte, aufgabe]) => {
              const liste = document.querySelector(`.bahn[data-spalte='${spalte}'] .karten`);
              const karte = liste.querySelector(`a.karte-link[data-aufgabe-link='${aufgabe}']`).closest("li");
              return karte.getBoundingClientRect().top - liste.getBoundingClientRect().top;
            }
            """, new object[] { spalte, aufgabe });

    // Die erste Karte, die in der Liste (teilweise) sichtbar ist, von oben gezählt.
    public async Task<Guid> ErsteSichtbareKarteAsync(int spalte) =>
        Guid.Parse(await seite.EvaluateAsync<string>("""
            spalte => {
              const liste = document.querySelector(`.bahn[data-spalte='${spalte}'] .karten`);
              const oben = liste.getBoundingClientRect().top;
              const link = Array.from(liste.querySelectorAll("a.karte-link")).find(eintrag => eintrag.closest("li").getBoundingClientRect().bottom > oben + 1);
              return link.dataset.aufgabeLink;
            }
            """, spalte));

    public Task WarteAufKartentitelAsync(Guid aufgabe, string titel) =>
        Expect(Karte(aufgabe).Locator(".titel")).ToHaveTextAsync(titel);

    private ILocator Kartenlink(Guid aufgabe) => seite.Locator($"a.karte-link[data-aufgabe-link='{aufgabe}']");

    private ILocator Karte(Guid aufgabe) => Kartenlink(aufgabe).Locator("..");
}
