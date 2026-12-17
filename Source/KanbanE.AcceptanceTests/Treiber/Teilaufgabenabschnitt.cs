using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Was die Messung sah: alle Anfragen des Browsers (Transport), alle Aufrufe der Seite (fetch, XHR, sendBeacon), Strommeldungen und noch offene Lesungen.
public sealed class Messung(IReadOnlyList<string> anfragen, IReadOnlyList<string> aufrufe, int strommeldungen, int offeneLesungen)
{
    public IReadOnlyList<string> Anfragen { get; } = anfragen;

    public IReadOnlyList<string> Aufrufe { get; } = aufrufe;

    public int Strommeldungen { get; } = strommeldungen;

    public int OffeneLesungen { get; } = offeneLesungen;

    public int Lesen => Anfragen.Count(anfrage => anfrage.StartsWith("GET /api/aufgaben/", StringComparison.Ordinal));

    public IReadOnlyList<string> Schreibanfragen =>
        Anfragen.Where(anfrage => !anfrage.StartsWith("GET ", StringComparison.Ordinal) && anfrage.Contains("/teilaufgaben", StringComparison.Ordinal)).ToArray();
}

// Wie der Server auf eine Aktion an Teilaufgaben antwortet (R00051 K6): je Ausgang eine Antwort, die der Treiber stellt.
public enum Teilaufgabenausgang
{
    Serverfehler,
    Konflikt,
    Abbruch,
    ZuViele,
    RechtFehlt,
    AufgabeWeg,
    TeilaufgabeWeg,
    BoardWeg,
    BereitsAusgegliedert
}

// Browser-Treiber des Abschnitts „Teilaufgaben“ im Aufgabenfenster (R00051, Artboard D0011 #teilaufgaben-*): kennt als einziger Selektoren,
// Rollen, Wortlaute der Knöpfe und den Pfad der Teilaufgabenwege.
internal sealed partial class Teilaufgabenabschnitt(IPage seite)
{
    private const string Teilaufgabenweg = "**/api/aufgaben/*/teilaufgaben**";
    private readonly ConcurrentQueue<(string Methode, string Pfad, string? Koerper)> _anfragen = new();
    private readonly ConcurrentQueue<string> _adressen = new();
    private int _gleichzeitig;
    private int _hoechstensGleichzeitig;
    private int _beantwortet;
    private readonly ConcurrentQueue<string> _antworten = new();
    private readonly ConcurrentQueue<string> _browseranfragen = new();

    private ILocator Abschnitt => seite.Locator("#aufgabe-fenster section[data-abschnitt='teilaufgaben']");
    private ILocator Eingabe => Abschnitt.Locator("#aufgabe-teilaufgaben-eingabe");
    private ILocator Zeilen => Abschnitt.Locator("li.teilaufgaben-zeile");
    private ILocator Ausblendschalter => Abschnitt.GetByRole(AriaRole.Switch, new() { Name = "Erledigte ausblenden", Exact = true });
    private ILocator Einblenden => Abschnitt.GetByRole(AriaRole.Button, new() { Name = "Einblenden", Exact = true });

    public async Task SchalteAusblendenAsync()
    {
        await Assertions.Expect(Ausblendschalter).ToBeVisibleAsync();
        await Ausblendschalter.ClickAsync();
    }

    public async Task SchalteAusblendenPerLeertasteAsync()
    {
        await Assertions.Expect(Ausblendschalter).ToBeVisibleAsync();
        await Ausblendschalter.PressAsync("Space");
    }

    public async Task TippeAusblendschalterAsync()
    {
        var ziel = await Ausblendschalter.BoundingBoxAsync();
        Assert.That(ziel, Is.Not.Null);
        Assert.That(ziel!.Width, Is.GreaterThanOrEqualTo(44));
        Assert.That(ziel.Height, Is.GreaterThanOrEqualTo(44));
        await Ausblendschalter.TapAsync();
    }

    public Task BlendeEinAsync() => Einblenden.ClickAsync();

    public async Task AusblendschalterHatFokusAsync() => await Assertions.Expect(Ausblendschalter).ToBeFocusedAsync();

    public async Task AusblendenIstAsync(bool an) =>
        await Assertions.Expect(Ausblendschalter).ToHaveAttributeAsync("aria-checked", an.ToString().ToLowerInvariant());

    public async Task ZeigtAusgeblendetAsync(int anzahl)
    {
        if (anzahl == 0)
        {
            await Assertions.Expect(Einblenden).ToHaveCountAsync(0);
            await Assertions.Expect(Abschnitt.GetByText(new Regex(@"^\d+ erledigte ausgeblendet$"))).ToHaveCountAsync(0);
            return;
        }

        await ZeigtTextAsync($"{anzahl} erledigte ausgeblendet");
        await Assertions.Expect(Einblenden).ToBeVisibleAsync();
    }

    public async Task ZeigtZeilenAsync(params string[] texte) =>
        await Assertions.Expect(Zeilen.Locator(".teilaufgaben-text")).ToHaveTextAsync(texte);

    // Scrollt den Bereich des Fensters so, dass das Kästchen der Zeile bündig am Rand liegt, an dem es nach dem Tab-Sprung dorthin läge:
    // am unteren bei Tab vorwärts, am oberen (unter der Reiterleiste) bei Umschalt+Tab rückwärts.
    public Task RueckeKaestchenAnDenRandAsync(string text, bool anDenOberenRand)
    {
        var ausrichtung = "end";
        if (anDenOberenRand)
        {
            ausrichtung = "start";
        }

        return ZeileMit(text).Locator("input[type=checkbox]").EvaluateAsync("(kaestchen, block) => kaestchen.scrollIntoView({ block })", ausrichtung);
    }

    public Task FokussiereKaestchenOhneScrollenAsync(string text) =>
        ZeileMit(text).Locator("input[type=checkbox]").EvaluateAsync("kaestchen => kaestchen.focus({ preventScroll: true })");

    // Das fokussierte Element liegt im scrollenden Bereich des Fensters unterhalb der haftenden Reiterleiste und ist an seinem Mittelpunkt
    // das oberste Element (nichts verdeckt es); seine Ränder liegen im Bereich (WCAG 2.4.7 und 2.4.11).
    public async Task FokusZielIstSichtbarAsync(string wann)
    {
        var lage = await seite.EvaluateAsync<JsonElement>("""
            () => {
              const ziel = document.activeElement;
              const bereich = ziel.closest(".aufgabe-rolle").getBoundingClientRect();
              const band = document.querySelector(".ansichten-band");
              const obergrenze = Math.max(0, bereich.top, band === null ? 0 : band.getBoundingClientRect().bottom);
              const rechteck = ziel.getBoundingClientRect();
              const oben = document.elementFromPoint(rechteck.left + rechteck.width / 2, rechteck.top + rechteck.height / 2);
              return {
                kennung: ziel.id || ziel.tagName,
                band: band === null ? null : [band.getBoundingClientRect().top, band.getBoundingClientRect().bottom],
                bereich: [bereich.top, bereich.bottom],
                oben: rechteck.top, unten: rechteck.bottom, obergrenze: obergrenze, untergrenze: Math.min(bereich.bottom, window.innerHeight),
                zuoberst: oben === ziel
              };
            }
            """);
        var oben = lage.GetProperty("oben").GetDouble();
        var unten = lage.GetProperty("unten").GetDouble();
        var obergrenze = lage.GetProperty("obergrenze").GetDouble();
        var untergrenze = lage.GetProperty("untergrenze").GetDouble();
        var beschreibung = $"{wann}: Ziel {oben:F0}…{unten:F0}, sichtbarer Bereich {obergrenze:F0}…{untergrenze:F0} (Fenster {lage.GetProperty("bereich")}, Leiste {lage.GetProperty("band")})";
        Assert.That(oben, Is.GreaterThanOrEqualTo(obergrenze), beschreibung + " (Ziel liegt unter der Reiterleiste)");
        Assert.That(unten, Is.LessThanOrEqualTo(untergrenze), beschreibung + " (Ziel liegt unter dem Fensterrand)");
        Assert.That(lage.GetProperty("zuoberst").GetBoolean(), Is.True, beschreibung + " (Mittelpunkt verdeckt)");
    }

    public Task FokussiereKaestchenAsync(string text) => ZeileMit(text).Locator("input[type=checkbox]").FocusAsync();

    public async Task KaestchenIstFokussiertAsync(string text) =>
        await Assertions.Expect(ZeileMit(text).Locator("input[type=checkbox]")).ToBeFocusedAsync();

    public Task SetzeAusblendlageRohAsync(string roh) =>
        seite.EvaluateAsync("(roh) => localStorage.setItem('kanbanE.teilaufgaben.ausgeblendet', roh)", roh);

    public Task<Guid[]> GespeicherteAusblendlageAsync() =>
        seite.EvaluateAsync<Guid[]>("() => JSON.parse(localStorage.getItem('kanbanE.teilaufgaben.ausgeblendet'))");

    public Task VerweigereAusblendspeicherAsync() =>
        seite.EvaluateAsync("""
            () => {
              const speichere = Storage.prototype.setItem;
              Storage.prototype.setItem = function (schluessel, wert) {
                if (schluessel === 'kanbanE.teilaufgaben.ausgeblendet') throw new DOMException('Kein Speicher');
                return speichere.call(this, schluessel, wert);
              };
            }
            """);

    // Die Messung zählt zweifach: am Transport des Browsers jede Anfrage (auch Bilder, Strom, Navigation) und in der Seite jeden Aufruf von fetch, XHR und sendBeacon
    // (sofort, ohne auf das Netz zu warten). Sie muss vor dem Laden der Seite stehen.
    public async Task InstalliereMessungAsync()
    {
        seite.Request += (_, anfrage) => _browseranfragen.Enqueue($"{anfrage.Method} {new Uri(anfrage.Url).AbsolutePath}");
        await seite.AddInitScriptAsync("""
            (() => {
              const messung = { aufrufe: [], strommeldungen: 0, offeneLesungen: 0 };
              window.teilaufgabenMessung = messung;
              const merke = (methode, url) => messung.aufrufe.push(String(methode || "GET").toUpperCase() + " " + new URL(url, location.href).pathname);
              const holen = window.fetch;
              window.fetch = function (eingabe, optionen) {
                const url = typeof eingabe === "string" ? eingabe : eingabe.url;
                const methode = (optionen && optionen.method) || (typeof eingabe === "string" ? "GET" : eingabe.method);
                merke(methode, url);
                const istLesen = String(methode || "GET").toUpperCase() === "GET";
                const ergebnis = holen.apply(this, arguments);
                if (istLesen) {
                  messung.offeneLesungen += 1;
                  const fertig = () => { messung.offeneLesungen -= 1; };
                  ergebnis.then(fertig, fertig);
                }
                return ergebnis;
              };
              const oeffnen = XMLHttpRequest.prototype.open;
              XMLHttpRequest.prototype.open = function (methode, url) { merke(methode, url); return oeffnen.apply(this, arguments); };
              const senden = navigator.sendBeacon.bind(navigator);
              navigator.sendBeacon = function (url) { merke("POST", url); return senden.apply(null, arguments); };
              const Strom = window.EventSource;
              window.EventSource = class extends Strom {
                constructor(...argumente) {
                  super(...argumente);
                  this.addEventListener("aufgabe.geaendert", () => { messung.strommeldungen += 1; });
                }
              };
            })();
            """);
    }

    public async Task<Messung> MessungAsync()
    {
        var roh = await seite.EvaluateAsync<JsonElement>("() => window.teilaufgabenMessung");
        var aufrufe = roh.GetProperty("aufrufe").EnumerateArray().Select(aufruf => aufruf.GetString()!).ToArray();
        return new Messung(_browseranfragen.ToArray(), aufrufe, roh.GetProperty("strommeldungen").GetInt32(), roh.GetProperty("offeneLesungen").GetInt32());
    }

    public async Task WarteAufMessungAsync(int strommeldungen) =>
        await Assert.ThatAsync(async () => (await MessungAsync()).Strommeldungen, Is.GreaterThanOrEqualTo(strommeldungen).After(10000, 50));

    // Der Stand einer fremden Änderung ist angekommen: ihre Meldung kam im Strom, und keine Lesung der Aufgabe läuft mehr.
    public async Task WarteBisDieFremdeAenderungGelesenIstAsync(int strommeldungen)
    {
        await WarteAufMessungAsync(strommeldungen);
        await LasseDieSeiteLeerlaufenAsync();
        await Assert.ThatAsync(async () => (await MessungAsync()).OffeneLesungen, Is.Zero.After(10000, 50));
    }

    // Die Uhr der Seite wird erst in der stabilen Ansicht virtuell: danach feuert kein neuer Zeitgeber, bis `LasseDieUhrLaufenAsync` sie weiterstellt (auch ineinander verschachtelte).
    public Task InstalliereUhrAsync() => seite.Clock.InstallAsync();

    public Task HalteDieUhrAnAsync() => seite.Clock.PauseAtAsync(DateTime.UtcNow.AddSeconds(5));

    public Task LasseDieUhrLaufenAsync(int millisekunden) => seite.Clock.RunForAsync(millisekunden);

    // Hält alle Lesungen dieser Aufgabe an: die Antwort steht mit dem Stand des Abrufs fest und wird erst auf Zuruf zugestellt.
    public Task<Lesehalter> HalteDieLesungenAnAsync(Guid aufgabe) => Lesehalter.StarteAsync(seite, aufgabe: aufgabe);

    public IReadOnlyList<(string Methode, string Pfad, string? Koerper)> Anfragen => _anfragen.ToArray();

    public int HoechstensGleichzeitig => _hoechstensGleichzeitig;

    // Schreibende Anfragen, deren Antwort der Browser schon hat; vor einem Neuladen darauf warten, sonst bricht es die laufende Anfrage ab.
    public IReadOnlyList<string> Antworten => _antworten.ToArray();

    public int Abgeschlossen => _antworten.Count;

    // Schreibende Anfragen, die der Treiber beantwortet hat (auch abgebrochene und gestellte).
    public int Beantwortet => Volatile.Read(ref _beantwortet);

    // Die Zeile, deren Text genau so lautet (der Zeilenstand „Wartet“ gehört nicht zum Text).
    public ILocator ZeileMit(string text) => Zeilen.Filter(new() { Has = seite.Locator(".teilaufgaben-text", new() { HasTextRegex = new Regex("^" + Regex.Escape(text) + "$") }) });

    public ILocator ZeileMitAnfang(string anfang) => Zeilen.Filter(new() { Has = seite.Locator(".teilaufgaben-text", new() { HasTextRegex = new Regex("^" + Regex.Escape(anfang)) }) });

    public async Task ZeigtAnzahlAsync(int anzahl) => await Assertions.Expect(Zeilen).ToHaveCountAsync(anzahl);

    public async Task<string[]> TexteAsync() => await Zeilen.Locator(".teilaufgaben-text").EvaluateAllAsync<string[]>("e => e.map(x => x.textContent)");

    public async Task VerschiebeMitMenueAsync(string text, bool nachOben)
    {
        await ZeileMit(text).Locator(".teilaufgaben-griff").ClickAsync();
        var richtung = "nach unten";
        if (nachOben)
        {
            richtung = "nach oben";
        }

        await KlickeAsync($"Teilaufgabe {text} {richtung} verschieben");
    }

    public Task ZeigtHakenAsync(string text) =>
        Assertions.Expect(ZeileMit(text).Locator("input[type=checkbox]")).ToBeCheckedAsync();

    public async Task<bool[]> ErledigtAsync() => await Zeilen.Locator("input[type=checkbox]").EvaluateAllAsync<bool[]>("e => e.map(x => x.checked)");

    public async Task ZaehlerZeigtAsync(string text) =>
        await Assertions.Expect(Abschnitt.Locator("#aufgabe-teilaufgaben-zaehler [aria-hidden=true]")).ToHaveTextAsync(text);

    // Was der Barrierefreiheitsbaum vom Zähler liefert: die ausgeschriebene Fassung, nicht „2/4“.
    public async Task ZaehlerHatDenZugaenglichenNamenAsync(string name)
    {
        var zaehler = Abschnitt.Locator("#aufgabe-teilaufgaben-zaehler");
        await Assertions.Expect(zaehler).ToMatchAriaSnapshotAsync($"- text: {name}");
    }

    public async Task ZeigtLeerzustandAsync() => await Assertions.Expect(Abschnitt.Locator(".teilaufgaben-leer")).ToHaveTextAsync("Noch keine Teilaufgaben.");

    public async Task HatKeineBedienelementeAsync()
    {
        await Assertions.Expect(Abschnitt).ToBeVisibleAsync();
        await Assertions.Expect(Abschnitt.Locator("input, button:not([role=switch]), textarea, [role=button], [role=checkbox]")).ToHaveCountAsync(0);
    }

    public Task KlickeInsFeldAsync() => Eingabe.ClickAsync();

    public Task SchreibeAsync(string text) => Eingabe.PressSequentiallyAsync(text);

    public Task DrueckeAsync(string taste) => seite.Keyboard.PressAsync(taste);

    public async Task LegeAnAsync(string text)
    {
        await Eingabe.PressSequentiallyAsync(text);
        await seite.Keyboard.PressAsync("Enter");
    }

    public async Task<string> FeldwertAsync() => await Eingabe.InputValueAsync();

    public async Task FokusLiegtImFeldAsync() => await Assertions.Expect(Eingabe).ToBeFocusedAsync();

    public Task KlickeKaestchenAsync(string text) => ZeileMit(text).Locator("input[type=checkbox]").ClickAsync();

    public async Task DrueckeLeertasteAmKaestchenAsync(string text)
    {
        await ZeileMit(text).Locator("input[type=checkbox]").FocusAsync();
        await seite.Keyboard.PressAsync("Space");
    }

    public Task KlickeStiftAsync(string text) => ZeileMit(text).Locator(".teilaufgaben-stift").ClickAsync();

    public Task KlickeStiftBeiAnfangAsync(string anfang) => ZeileMitAnfang(anfang).Locator(".teilaufgaben-stift").ClickAsync();

    public async Task StiftBeiAnfangIstFokussiertAsync(string anfang) => await Assertions.Expect(ZeileMitAnfang(anfang).Locator(".teilaufgaben-stift")).ToBeFocusedAsync();

    public Task KlickeTextAsync(string text) => ZeileMit(text).Locator(".teilaufgaben-text").ClickAsync(new() { Position = new Position { X = 2, Y = 6 } });

    public ILocator Editorfeld => Abschnitt.Locator(".teilaufgaben-editor input[type=text]");

    public async Task<string> EditorwertAsync() => await Editorfeld.InputValueAsync();

    public Task SchreibeInsEditorfeldAsync(string text) => Editorfeld.FillAsync(text);

    public async Task EditorfeldIstFokussiertAsync() => await Assertions.Expect(Editorfeld).ToBeFocusedAsync();

    public async Task KeinEditorAsync() => await Assertions.Expect(Abschnitt.Locator(".teilaufgaben-editor")).ToHaveCountAsync(0);

    public async Task StiftIstFokussiertAsync(string text) => await Assertions.Expect(ZeileMit(text).Locator(".teilaufgaben-stift")).ToBeFocusedAsync();

    public async Task GriffIstFokussiertAsync(string text) => await Assertions.Expect(ZeileMit(text).Locator(".teilaufgaben-griff")).ToBeFocusedAsync();

    public Task FokussiereGriffAsync(string text) => ZeileMit(text).Locator(".teilaufgaben-griff").FocusAsync();

    public async Task ZeigtTextAsync(string text) => await Assertions.Expect(Abschnitt.GetByText(text, new() { Exact = true })).ToBeVisibleAsync();

    public async Task ZeigtMeldungAsync(string text) => await Assertions.Expect(Abschnitt.Locator("[role=alert]").Filter(new() { HasText = text })).ToBeVisibleAsync();

    public async Task ZeigtHinweisAsync(string text) => await Assertions.Expect(Abschnitt.Locator("#aufgabe-teilaufgaben-hinweis")).ToHaveTextAsync(text);

    public async Task ZeigtStummenHinweisAsync(string text)
    {
        await ZeigtHinweisAsync(text);
        await Assertions.Expect(Abschnitt.Locator("#aufgabe-teilaufgaben-hinweis")).ToHaveAttributeAsync("aria-live", "off");
    }

    public async Task ZeigtKeinenHinweisAsync() => await Assertions.Expect(Abschnitt.Locator("#aufgabe-teilaufgaben-hinweis")).ToBeHiddenAsync();

    public async Task ZeigtAnsageAsync(string text) => await Assertions.Expect(Abschnitt.Locator("#aufgabe-teilaufgaben-ansage")).ToHaveTextAsync(text);

    public Task KlickeAsync(string knopf) => Abschnitt.GetByRole(AriaRole.Button, new() { Name = knopf, Exact = true }).ClickAsync();

    public async Task ZeigtKnopfAsync(string name) =>
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Button, new() { Name = name, Exact = true })).ToBeVisibleAsync();

    public async Task HatKeineEingabeAsync() => await Assertions.Expect(Abschnitt.Locator("input")).ToHaveCountAsync(0);

    public async Task ZeigtRueckfrageAsync(string zeile)
    {
        var gruppe = Abschnitt.GetByRole(AriaRole.Group, new() { Name = "Entwurf verwerfen?" });
        await Assertions.Expect(gruppe).ToBeVisibleAsync();
        await Assertions.Expect(gruppe).ToContainTextAsync(zeile);
    }

    public async Task KeineRueckfrageAsync() =>
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Group, new() { Name = "Entwurf verwerfen?" })).ToHaveCountAsync(0);

    public async Task<string[]> ZeilenstaendeAsync() => await Zeilen.Locator(".teilaufgaben-stand").EvaluateAllAsync<string[]>("e => e.map(x => x.textContent)");

    // Zieht den Griff von `von` auf die obere (davor) oder untere Hälfte (dahinter) der Zeile `auf` — mit der Maus, Schritt für Schritt.
    public async Task ZieheAsync(string von, string auf, bool davor)
    {
        var griff = await ZeileMit(von).Locator(".teilaufgaben-griff").BoundingBoxAsync();
        var ziel = await ZeileMit(auf).BoundingBoxAsync();
        float y = ziel!.Y + ziel.Height * 0.25f;
        if (!davor)
        {
            y = ziel.Y + ziel.Height * 0.75f;
        }

        await seite.Mouse.MoveAsync(griff!.X + griff.Width / 2, griff.Y + griff.Height / 2);
        await seite.Mouse.DownAsync();
        await seite.Mouse.MoveAsync(griff.X + griff.Width / 2, (griff.Y + y) / 2, new() { Steps = 4 });
        await seite.Mouse.MoveAsync(griff.X + griff.Width / 2, y, new() { Steps = 4 });
        await seite.Mouse.UpAsync();
    }

    public async Task HalteGriffUndZieheAsync(string von, string auf)
    {
        var griff = await ZeileMit(von).Locator(".teilaufgaben-griff").BoundingBoxAsync();
        var ziel = await ZeileMit(auf).BoundingBoxAsync();
        await seite.Mouse.MoveAsync(griff!.X + griff.Width / 2, griff.Y + griff.Height / 2);
        await seite.Mouse.DownAsync();
        await seite.Mouse.MoveAsync(griff.X + griff.Width / 2, ziel!.Y + ziel.Height * 0.25f, new() { Steps = 6 });
    }

    public Task LasseDieMausLosAsync() => seite.Mouse.UpAsync();

    // Der Browser bricht die Geste ab (Systemgeste, Fensterwechsel): `pointercancel` am Griff.
    public Task BrichDieGesteAbAsync(string text) =>
        ZeileMit(text).Locator(".teilaufgaben-griff").DispatchEventAsync("pointercancel", new { pointerId = 1, bubbles = true });

    public async Task ZeigtZeilenstandAsync(string text, string stand) =>
        await Assertions.Expect(ZeileMit(text).Locator(".teilaufgaben-stand")).ToHaveTextAsync(stand);

    // Zählt alle Anfragen an die Teilaufgabenwege und die gleichzeitig laufenden; `ausgang` je Anfrage stellt der Aufrufer (null = echt).
    // `speichereUndHalte` führt eine schreibende Anfrage selbst am Server aus (der Browser-Transport kann das Testzertifikat nicht prüfen) und gibt die Antwort erst
    // zurück, wenn der Aufrufer sie freigibt: der Server hat gespeichert, die Anfrage gilt dem Browser als unbeantwortet.
    public async Task BeobachteAsync(int verzoegerungInMillisekunden, Func<string, int, string?, Task<Teilaufgabenausgang?>>? ausgang = null,
        Func<int, string, string?, Task<(int Status, string Inhalt)>>? speichereUndHalte = null)
    {
        var zaehler = 0;
        seite.Response += (_, antwort) =>
        {
            if (antwort.Url.Contains("/teilaufgaben", StringComparison.Ordinal) && antwort.Request.Method != "GET")
            {
                _antworten.Enqueue($"{antwort.Request.Method} {antwort.Status}");
            }
        };
        await seite.RouteAsync(Teilaufgabenweg, async route =>
        {
            var anfrage = route.Request;
            var pfad = new Uri(anfrage.Url).AbsolutePath;
            var nummer = Interlocked.Increment(ref zaehler);
            _anfragen.Enqueue((anfrage.Method, pfad, anfrage.PostData));
            _adressen.Enqueue($"{anfrage.Method} {new Uri(anfrage.Url).PathAndQuery}");
            if (anfrage.Method == "GET")
            {
                await route.FallbackAsync();
                return;
            }

            var gleichzeitig = Interlocked.Increment(ref _gleichzeitig);
            InterlockedMax(ref _hoechstensGleichzeitig, gleichzeitig);
            try
            {
                await Task.Delay(verzoegerungInMillisekunden);
                Teilaufgabenausgang? gewaehlt = null;
                if (ausgang is not null)
                {
                    gewaehlt = await ausgang(anfrage.Method, nummer, anfrage.PostData);
                }

                if (gewaehlt is null && speichereUndHalte is not null)
                {
                    var (status, inhalt) = await speichereUndHalte(nummer, pfad, anfrage.PostData);
                    await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = inhalt });
                    return;
                }

                await AntworteAsync(route, gewaehlt);
            }
            finally
            {
                Interlocked.Decrement(ref _gleichzeitig);
                Interlocked.Increment(ref _beantwortet);
            }
        });
    }

    private static async Task AntworteAsync(IRoute route, Teilaufgabenausgang? gewaehlt)
    {
        switch (gewaehlt)
        {
            case null:
                await route.ContinueAsync();
                return;
            case Teilaufgabenausgang.Abbruch:
                await route.AbortAsync();
                return;
            case Teilaufgabenausgang.Konflikt:
                await route.FulfillAsync(new() { Status = 409, ContentType = "application/json", Body = "{\"fehler\":\"kennung.vergeben\"}" });
                return;
            case Teilaufgabenausgang.Serverfehler:
                await route.FulfillAsync(new() { Status = 500, ContentType = "application/json", Body = "{}" });
                return;
            case Teilaufgabenausgang.ZuViele:
                await route.FulfillAsync(new() { Status = 400, ContentType = "application/json", Body = "{\"fehler\":\"teilaufgabe.zu-viele\"}" });
                return;
            case Teilaufgabenausgang.RechtFehlt:
                await route.FulfillAsync(new() { Status = 403, ContentType = "application/json", Body = "{\"fehler\":\"recht.fehlt\"}" });
                return;
            case Teilaufgabenausgang.AufgabeWeg:
                await route.FulfillAsync(new() { Status = 404, ContentType = "application/json", Body = "{\"fehler\":\"aufgabe.nicht-gefunden\"}" });
                return;
            case Teilaufgabenausgang.BoardWeg:
                await route.FulfillAsync(new() { Status = 404, ContentType = "application/json", Body = "{\"fehler\":\"board.nicht-gefunden\"}" });
                return;
            case Teilaufgabenausgang.BereitsAusgegliedert:
                await route.FulfillAsync(new() { Status = 409, ContentType = "application/json", Body = "{\"fehler\":\"teilaufgabe.ausgegliedert\"}" });
                return;
            default:
                await route.FulfillAsync(new() { Status = 404, ContentType = "application/json", Body = "{\"fehler\":\"teilaufgabe.nicht-gefunden\"}" });
                return;
        }
    }

    private static void InterlockedMax(ref int ziel, int wert)
    {
        int aktuell;
        do
        {
            aktuell = Volatile.Read(ref ziel);
            if (wert <= aktuell)
            {
                return;
            }
        }
        while (Interlocked.CompareExchange(ref ziel, wert, aktuell) != aktuell);
    }

    // Wo der Fokus liegt: „<Rolle>@<Text der Zeile>“ (Rolle = Kennung ohne Zeilenkennung), „BODY“, wenn er auf der Seite liegt.
    public async Task<string> FokusAsync() => await seite.EvaluateAsync<string>("""
        () => {
          const a = document.activeElement;
          if (!a || a === document.body) return "BODY";
          const li = a.closest("li.teilaufgaben-zeile");
          const text = li === null ? "" : li.querySelector(".teilaufgaben-text").textContent;
          const rolle = a.id ? a.id.replace(/^aufgabe-teilaufgabe-[0-9a-f-]{36}-/, "") : a.tagName.toLowerCase();
          return rolle + "@" + text;
        }
        """);

    public async Task FokusIstAsync(string erwartet)
    {
        var frist = DateTime.UtcNow.AddSeconds(10);
        var ist = await FokusAsync();
        while (ist != erwartet && DateTime.UtcNow < frist)
        {
            await Task.Delay(50);
            ist = await FokusAsync();
        }

        Assert.That(ist, Is.EqualTo(erwartet), "Fokus");
    }

    public Task FokussiereKnopfAsync(string name) => Abschnitt.GetByRole(AriaRole.Button, new() { Name = name, Exact = true }).FocusAsync();

    public Task FokussiereLinkAsync(string linktext) => Abschnitt.GetByRole(AriaRole.Link, new() { Name = linktext }).First.FocusAsync();

    public Task FokussiereStiftAsync(string text) => ZeileMit(text).Locator(".teilaufgaben-stift").FocusAsync();

    public async Task KeinKnopfAsync(string name) =>
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Button, new() { Name = name, Exact = true })).ToHaveCountAsync(0);

    public async Task<string> SendeansageAsync() => await Abschnitt.Locator("#aufgabe-teilaufgaben-sendeansage").TextContentAsync() ?? "";

    public async Task SendeansageIstLiveRegionAsync() =>
        await Assertions.Expect(Abschnitt.Locator("#aufgabe-teilaufgaben-sendeansage[role=status][aria-atomic=false]")).ToHaveCountAsync(1);

    // Das Fenster des Kästchens einer Zeile in CSS-Pixeln.
    public async Task<(float Breite, float Hoehe)> KaestchenMassAsync(string text)
    {
        var box = await ZeileMit(text).Locator("input[type=checkbox]").BoundingBoxAsync();
        return (box!.Width, box.Height);
    }

    // Klickt das Kästchen 1 px innerhalb seiner linken oberen Ecke: nur die ganze Fläche trifft.
    public Task KlickeKaestchenAmRandAsync(string text) => ZeileMit(text).Locator("input[type=checkbox]").ClickAsync(new() { Position = new Position { X = 1, Y = 1 } });

    public async Task<(float Breite, float Hoehe, float Rand)> KnopfMassAsync(string name)
    {
        var knopf = Abschnitt.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
        var box = await knopf.BoundingBoxAsync();
        var breite = await seite.EvaluateAsync<int>("() => document.documentElement.clientWidth");
        return (box!.Width, box.Height, breite - (box.X + box.Width));
    }

    public Task TippeKnopfAsync(string name) => Abschnitt.GetByRole(AriaRole.Button, new() { Name = name, Exact = true }).TapAsync();

    public Task KlickeGriffAsync(string text) => ZeileMit(text).Locator(".teilaufgaben-griff").ClickAsync();

    public Task TippeGriffAsync(string text) => ZeileMit(text).Locator(".teilaufgaben-griff").TapAsync();

    public async Task SchreibeInsEingabefeldAsync(string text) => await Eingabe.FillAsync(text);

    public async Task<string> ZeilentextAsync(string text) => await ZeileMit(text).TextContentAsync() ?? "";

    public async Task ZeigtMeldungAnZeileAsync(string zeile, string meldung) =>
        await Assertions.Expect(ZeileMit(zeile).Locator("[role=alert]").Filter(new() { HasText = meldung })).ToBeVisibleAsync();

    public async Task ZeigtOrdnenhilfeAsync(string wortlaut) =>
        await Assertions.Expect(Abschnitt.Locator("#aufgabe-teilaufgaben-ordnenhilfe")).ToHaveTextAsync(wortlaut);

    public async Task EingabemeldungIstVerborgenAsync() => await Assertions.Expect(Abschnitt.Locator("#aufgabe-teilaufgaben-eingabemeldung")).ToBeHiddenAsync();

    public IReadOnlyList<string> Schreibkoerper() =>
        _anfragen.Where(anfrage => anfrage.Methode is "POST" or "PATCH").Select(anfrage => $"{anfrage.Methode} {anfrage.Koerper}").ToArray();

    // Lässt die Ereignisschleife der Seite zweimal durchlaufen: was eine Antwort sofort auslöst (Zeichnen, nächster Aufruf), ist danach geschehen.
    public async Task LasseDieSeiteLeerlaufenAsync()
    {
        for (var runde = 0; runde < 2; runde++)
        {
            await seite.EvaluateAsync("() => new Promise(fertig => setTimeout(fertig, 0))");
        }
    }

    public IReadOnlyList<string> SchreibendeAnfragen() =>
        _anfragen.Where(anfrage => anfrage.Methode is "POST" or "PATCH").Select(anfrage => $"{anfrage.Methode} {anfrage.Pfad}").ToArray();

    public static bool IstTeilaufgabenweg(string anfrage) => Regex.IsMatch(anfrage, "^(POST|PATCH) /api/aufgaben/[^/]+/teilaufgaben(/[^/]+)?$");

    // Felder des Körpers je schreibender Anfrage, in Reihenfolge der Anfragen.
    public IReadOnlyList<JsonElement> Koerper() => _anfragen.Where(anfrage => anfrage.Koerper is not null)
        .Select(anfrage => JsonDocument.Parse(anfrage.Koerper!).RootElement.Clone()).ToArray();

    public Task<int> ElementeAsync(string selektor) => Abschnitt.Locator(selektor).CountAsync();

    public async Task<string> TextImAbschnittAsync(string selektor) =>
        await Abschnitt.Locator(selektor).First.EvaluateAsync<string>("e => e.textContent");

    public async Task<T> PruefeImAbschnittAsync<T>(string skript) => await Abschnitt.EvaluateAsync<T>(skript);

    public async Task<T> PruefeAmSeitenwurzelAsync<T>(string skript, object? argument = null) => await seite.EvaluateAsync<T>(skript, argument);

    public Task<bool> PruefeTextregelAsync(string text) => seite.EvaluateAsync<bool>("t => window.kanbanE.aufgabeTeilaufgaben.pruefeText(t) !== null", text);

    private readonly ConcurrentQueue<string> _fremdeAnfragen = new();

    // Merkt jede Anfrage an einen anderen Ursprung als den der Seite (Angriffsmatrix I0104 G1: keine Fremdanfragen).
    public void BeobachteFremdeAnfragen()
    {
        var ursprung = new Uri(seite.Url).GetLeftPart(UriPartial.Authority);
        seite.Request += (_, anfrage) =>
        {
            var istFremd = !anfrage.Url.StartsWith(ursprung, StringComparison.Ordinal) && !anfrage.Url.StartsWith("data:", StringComparison.Ordinal);
            if (istFremd)
            {
                _fremdeAnfragen.Enqueue(anfrage.Url);
            }
        };
    }

    public IReadOnlyList<string> FremdeAnfragen => _fremdeAnfragen.ToArray();

    public Task<IPage> KlickeLinkImNeuenTabAsync(string linktext) =>
        seite.RunAndWaitForPopupAsync(() => Abschnitt.GetByRole(AriaRole.Link, new() { Name = linktext }).First.ClickAsync());
}
