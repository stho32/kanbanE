using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Browser-Treiber des Abschnitts „Signale“ im Aufgabenfenster und des Signalzeichens auf der Karte (R00050, Artboard D0011 #signale-*,
// D0007 #signale-karte): kennt als einziger Selektoren, Rollen, Wortlaute der Knöpfe und den Pfad der Signalwege; zählt jede Anfrage der
// Seite mit Methode und rohem Pfad.
internal sealed class Signalabschnitt
{
    private const string Signalwege = "**/api/aufgaben/*/signale/*";
    private readonly IPage _seite;
    private readonly List<string> _anfragen = [];

    public Signalabschnitt(IPage seite)
    {
        _seite = seite;
        seite.Request += (_, anfrage) =>
        {
            lock (_anfragen)
            {
                _anfragen.Add(anfrage.Method + " " + new Uri(anfrage.Url).AbsolutePath);
            }
        };
    }

    private ILocator Abschnitt => _seite.Locator("#aufgabe-fenster section[data-abschnitt='signale']");
    private ILocator Einstieg => Abschnitt.GetByRole(AriaRole.Button, new() { Name = "Signal setzen" });
    private ILocator Menue => Abschnitt.GetByRole(AriaRole.Menu, new() { Name = "Signal setzen" });
    private ILocator Optionen => Menue.GetByRole(AriaRole.Menuitem);
    private ILocator Meldung => Abschnitt.Locator("#aufgabe-signale-meldung");
    private ILocator Status => Abschnitt.Locator("#aufgabe-signale-status");
    private ILocator Zuruecknehmen(string name) => Abschnitt.GetByRole(AriaRole.Button, new() { Name = $"Zurücknehmen: {name}", Exact = true });

    public string[] SchreibendeAnfragen()
    {
        lock (_anfragen)
        {
            return _anfragen.Where(anfrage => !anfrage.StartsWith("GET ", StringComparison.Ordinal) && !anfrage.StartsWith("HEAD ", StringComparison.Ordinal))
                .ToArray();
        }
    }

    public void VergissAnfragen()
    {
        lock (_anfragen)
        {
            _anfragen.Clear();
        }
    }

    public async Task ZeigtAsync(params string[] eintraege) =>
        await Assertions.Expect(Abschnitt.Locator(".signale-eintrag .signale-wert")).ToHaveTextAsync(eintraege);

    public async Task ZeigtLeerzustandAsync() =>
        await Assertions.Expect(Abschnitt.GetByText("Noch keine Signale.", new() { Exact = true })).ToBeVisibleAsync();

    public async Task ZeigtEntferntesAsync(string schluessel)
    {
        var eintrag = Abschnitt.Locator($".signale-eintrag[data-signal='{schluessel}']");
        await Assertions.Expect(eintrag.Locator(".signale-wert bdi.mono")).ToHaveTextAsync(schluessel);
        await Assertions.Expect(eintrag.Locator(".signale-leise")).ToHaveTextAsync("nicht mehr eingerichtet");
        Assert.That(await eintrag.Locator(".signal-farbig").CountAsync(), Is.Zero, "ohne Farbe");
    }

    public async Task<int> ElementeAsync(string selektor) => await Abschnitt.Locator(selektor).CountAsync();

    public async Task<int> BedienelementeAsync() => await Abschnitt.Locator("button, input, select, a, [role=menuitem]").CountAsync();

    public async Task IstNichtMehrImFensterAsync() => await Assertions.Expect(Abschnitt).ToHaveCountAsync(0);

    // Erst wenn das Angebot geladen ist, öffnet Enter das Menü sofort; ein früheres Enter merkt sich der Einstieg (geprüft in
    // B0592_Wenn_Enter_vor_dem_Laden_des_Angebots_kommt). Gewartet wird auf das offene Menü, nie auf Zeit.
    public async Task OeffneMenueMitTastaturAsync()
    {
        await Einstieg.FocusAsync();
        await _seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Menue).ToBeVisibleAsync();
    }

    public async Task<string[]> AngeboteneAsync()
    {
        await Assertions.Expect(Menue).ToBeVisibleAsync();
        return (await Optionen.AllTextContentsAsync()).ToArray();
    }

    // Wartet auf den Zustand: das offene Menü bietet genau diese Wahlen an (eine fremde Änderung kommt über den Strom und zeichnet später).
    public async Task ZeigtAngebotAsync(params string[] namen)
    {
        await Assertions.Expect(Menue).ToBeVisibleAsync();
        await Assertions.Expect(Optionen).ToHaveTextAsync(namen);
    }

    public async Task MenueIstZuAsync()
    {
        await Assertions.Expect(Menue).ToHaveCountAsync(0);
        await Assertions.Expect(Einstieg).ToHaveAttributeAsync("aria-expanded", "false");
    }

    public async Task MenueIstOffenAsync()
    {
        await Assertions.Expect(Menue).ToBeVisibleAsync();
        await Assertions.Expect(Einstieg).ToHaveAttributeAsync("aria-expanded", "true");
    }

    public async Task FokusAufOptionAsync(string name) => await Assertions.Expect(Optionen.Filter(new() { HasText = name })).ToBeFocusedAsync();

    // Im offenen Menü: Pfeil nach unten bis zur Option, dann Enter.
    public async Task WaehleMitTastaturAsync(string name)
    {
        for (var schritt = 0; schritt < 60; schritt++)
        {
            var istDort = await _seite.EvaluateAsync<bool>("name => document.activeElement?.getAttribute('role') === 'menuitem' && document.activeElement.textContent === name", name);
            if (istDort)
            {
                await _seite.Keyboard.PressAsync("Enter");
                return;
            }

            await _seite.Keyboard.PressAsync("ArrowDown");
        }

        Assert.Fail($"Option {name} nicht erreicht");
    }

    // Ein Mausklick hält die Taste kurz gedrückt (Delay): zwischen Druck und Loslassen laufen die Zeitgeber der Seite.
    public Task KlickeOptionAsync(string name) => Optionen.Filter(new() { HasText = name }).ClickAsync(new() { Force = true, Delay = 100 });

    public Task DoppelklickeOptionAsync(string name) => Optionen.Filter(new() { HasText = name }).DblClickAsync(new() { Force = true });

    public Task KlickeEinstiegAsync() => Einstieg.ClickAsync(new() { Force = true });

    public async Task NimmMitTastaturZurueckAsync(string name)
    {
        await Zuruecknehmen(name).FocusAsync();
        await _seite.Keyboard.PressAsync("Enter");
    }

    public Task KlickeZuruecknehmenAsync(string name) => Zuruecknehmen(name).ClickAsync(new() { Force = true });

    public Task DrueckeAsync(string taste) => _seite.Keyboard.PressAsync(taste);

    public Task KlickeDanebenAsync() => Abschnitt.Locator("h3").ClickAsync(new() { Force = true });

    // Gesperrt heißt aria-disabled, nie das Attribut disabled: der Auslöser bleibt fokussierbar und behält den Fokus bis zur Antwort.
    public async Task<bool> ZuruecknehmenIstGesperrtAsync(string name) =>
        await Zuruecknehmen(name).GetAttributeAsync("aria-disabled") == "true" && await Zuruecknehmen(name).GetAttributeAsync("disabled") is null;

    public async Task EinstiegIstGesperrtAsync(string hinweis)
    {
        await Assertions.Expect(Einstieg).ToHaveAttributeAsync("aria-disabled", "true");
        await Assertions.Expect(Abschnitt.Locator("#aufgabe-signale-hinweis")).ToHaveTextAsync(hinweis);
        await Einstieg.FocusAsync();
        await Assertions.Expect(Einstieg).ToBeFocusedAsync();
        await _seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Menue).ToHaveCountAsync(0);
    }

    public async Task StatusAsync(string text) => await Assertions.Expect(Status).ToHaveTextAsync(text);

    // Die Bezeichnung in der Statusmeldung steht in einem eigenen bdi.
    public async Task StatusNenntIsoliertAsync(string bezeichnung) =>
        await Assertions.Expect(Status.Locator("bdi")).ToHaveTextAsync(bezeichnung);

    public async Task MeldungAsync(string text)
    {
        await Assertions.Expect(Meldung).ToHaveTextAsync(text);
        await Assertions.Expect(Meldung).ToHaveAttributeAsync("role", "alert");
        var beschreibung = await Einstieg.GetAttributeAsync("aria-describedby") ?? "";
        Assert.That(beschreibung.Split(' '), Does.Contain("aufgabe-signale-meldung"), "die Meldung ist dem Einstieg zugeordnet");
    }

    public async Task KeineMeldungAsync() => await Assertions.Expect(Meldung).ToBeHiddenAsync();

    // Der scrollende Bereich des Fensters steht ganz oben: der Einstieg unter den Daten liegt dann unterhalb des sichtbaren Ausschnitts, bis der Fokus ihn heranholt.
    public async Task ScrolleDenFensterbereichNachObenAsync() => await _seite.EvaluateAsync("() => { document.querySelector('.aufgabe-rolle').scrollTop = 0; }");

    // Ein anderer Abschnitt zeichnet erst nach dem Fokussieren des Einstiegs (die Herkunft nach derselben Meldung): 80 px neuer Inhalt über dem Abschnitt.
    public async Task LasseNachDemNaechstenFokusAmEinstiegInhaltDarueberWachsenAsync() => await _seite.EvaluateAsync("""
        () => document.addEventListener("focusin", ereignis => requestAnimationFrame(() => {
            const abstand = document.createElement("div");
            abstand.style.height = "80px";
            ereignis.target.closest("section[data-abschnitt='signale']").before(abstand);
        }), { once: true })
        """);

    // Eine späte Antwort eines anderen Abschnitts (die Herkunft) schiebt das Menü zwischen Drücken und Loslassen der Maustaste nach unten:
    // 80 px neuer Inhalt über dem Abschnitt, sobald der Druck auf eine Option der Seite begonnen hat.
    public async Task LasseBeimDruckAufEineOptionInhaltDarueberWachsenAsync() => await _seite.EvaluateAsync("""
        () => document.addEventListener("pointerdown", ereignis => {
            if (ereignis.target.closest(".signale-option") === null) {
                return;
            }

            requestAnimationFrame(() => {
                const abstand = document.createElement("div");
                abstand.style.height = "80px";
                document.querySelector("#aufgabe-fenster section[data-abschnitt='signale']").before(abstand);
                window.inhaltIstGewachsen = true;
            });
        }, { capture: true, once: true })
        """);

    public Task<bool> InhaltIstGewachsenAsync() => _seite.EvaluateAsync<bool>("() => window.inhaltIstGewachsen === true");

    public async Task FokusAufEinstiegAsync() => await IstSichtbarFokussiertAsync(Einstieg);

    public async Task FokusAufZuruecknehmenAsync(string name) => await IstSichtbarFokussiertAsync(Zuruecknehmen(name));

    // Nach einem Mausklick ist kein Fokusring gefordert, wohl aber ein Fokus, der nie auf dem Dokument (BODY) liegt.
    public async Task FokusAufZuruecknehmenOhneRingAsync(string name) => await Assertions.Expect(Zuruecknehmen(name)).ToBeFocusedAsync();

    public async Task FokusAufOptionSichtbarAsync(string name) => await IstSichtbarFokussiertAsync(Optionen.Filter(new() { HasText = name }));

    // Im offenen Menü: Pfeil nach unten, bis die Option den Fokus hat (ohne Enter).
    public async Task GeheMitPfeilZuOptionAsync(string name)
    {
        for (var schritt = 0; schritt < 60; schritt++)
        {
            var istDort = await _seite.EvaluateAsync<bool>("name => document.activeElement?.getAttribute('role') === 'menuitem' && document.activeElement.textContent === name", name);
            if (istDort)
            {
                return;
            }

            await _seite.Keyboard.PressAsync("ArrowDown");
        }

        Assert.Fail($"Option {name} nicht erreicht");
    }

    // Ein Druck auf die Überschrift behält den Fokus, wo er ist: kein focusout, nur der Klick sagt, dass daneben geklickt wurde.
    public async Task DruckAufDieUeberschriftBehaeltDenFokusAsync() => await _seite.EvaluateAsync("""
        () => document.addEventListener("mousedown", ereignis => {
            if (ereignis.target.closest("section[data-abschnitt='signale'] h3") !== null) {
                ereignis.preventDefault();
            }
        }, true)
        """);

    public async Task<string> AktivesElementAsync() =>
        await _seite.EvaluateAsync<string>("() => document.activeElement?.tagName ?? 'keines'");

    // Ein echter Fokusverlust: der Fokus geht auf ein Element außerhalb des Abschnitts.
    public Task FokussiereDasSchliessenAsync() =>
        _seite.GetByRole(AriaRole.Button, new() { Name = "Aufgabenfenster schließen", Exact = true }).FocusAsync();

    // Browser ohne Klickfokus (Safari, Firefox auf macOS): der Druck auf eine Option setzt den Fokus nicht auf sie, sondern entzieht ihn der
    // bisherigen Stelle — focusout ohne relatedTarget, noch bevor der Klick ankommt.
    public async Task OhneKlickfokusAsync() => await _seite.EvaluateAsync("""
        () => document.addEventListener("mousedown", ereignis => {
            if (ereignis.target.closest("#aufgabe-signale-wahl") !== null) {
                ereignis.preventDefault();
                document.activeElement.blur();
            }
        }, true)
        """);

    // Gewartet wird auf den Zustand, nie auf Zeit: Fokus am Ziel, dann sichtbarer Fokusrahmen und unverdecktes Ziel — der Abschnitt holt einen
    // später verschobenen Fokus mit dem nächsten Bild zurück. Das Ziel wird über seinen Inhaltsschlüssel erkannt: ein Neuzeichnen ersetzt das Element.
    private async Task IstSichtbarFokussiertAsync(ILocator ziel)
    {
        await Assertions.Expect(ziel).ToBeFocusedAsync();
        var schluessel = await ziel.GetAttributeAsync("data-fokus");
        try
        {
            await _seite.WaitForFunctionAsync("""
                schluessel => {
                    const element = document.activeElement;
                    if (element === null || element.dataset.fokus !== schluessel) {
                        return false;
                    }

                    const rahmen = element.getBoundingClientRect();
                    const mitte = document.elementFromPoint(rahmen.left + rahmen.width / 2, rahmen.top + rahmen.height / 2);
                    return element.matches(":focus-visible") && getComputedStyle(element).outlineStyle !== "none" && (mitte === element || element.contains(mitte));
                }
                """, schluessel, new() { Timeout = 5000 });
        }
        catch (TimeoutException)
        {
            var lage = await _seite.EvaluateAsync<string>("""
                schluessel => {
                    const element = document.activeElement;
                    const rahmen = element.getBoundingClientRect();
                    const mitte = document.elementFromPoint(rahmen.left + rahmen.width / 2, rahmen.top + rahmen.height / 2);
                    const bereich = element.closest(".aufgabe-rolle")?.getBoundingClientRect();
                    return `Fokus ${element.dataset.fokus} (erwartet ${schluessel}), focus-visible ${element.matches(":focus-visible")}, Umriss ${getComputedStyle(element).outlineStyle}, `
                        + `Mitte ${mitte?.tagName}.${mitte?.className}, Ziel ${Math.round(rahmen.top)}..${Math.round(rahmen.bottom)}, Bereich ${Math.round(bereich?.top)}..${Math.round(bereich?.bottom)}`;
                }
                """, schluessel);
            Assert.Fail("Fokus sichtbar und das Ziel unverdeckt: " + lage);
        }
    }

    public async Task<bool> SkriptLiefAsync() => await _seite.EvaluateAsync<bool>("() => window.__x !== undefined");

    // Antworten der Signalwege verzögern (Lesen bleibt echt) bzw. ersetzen: Status 0 bricht ab; „vorDerAntwort“ ändert den Bestand des
    // Servers so, als hätte er die Anfrage noch ausgeführt, bevor die Antwort verloren ging.
    public async Task VerzoegereAsync(int millisekunden) => await _seite.RouteAsync(Signalwege, async route =>
    {
        await Task.Delay(millisekunden);
        await route.FallbackAsync();
    });

    public async Task BeantworteAsync(string methode, int status, Func<Task>? vorDerAntwort = null, string fehler = "server.fehler") =>
        await _seite.RouteAsync(Signalwege, async route =>
    {
        if (route.Request.Method != methode)
        {
            await route.FallbackAsync();
            return;
        }

        if (vorDerAntwort is not null)
        {
            await vorDerAntwort();
        }

        if (status == 0)
        {
            await route.AbortAsync();
            return;
        }

        await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = $"{{\"fehler\":\"{fehler}\"}}" });
    });

    public async Task VerzoegereDasAngebotAsync(int millisekunden) => await _seite.RouteAsync("**/api/signale", async route =>
    {
        await Task.Delay(millisekunden);
        await route.FallbackAsync();
    });

    public async Task DrueckeEnterAmEinstiegAsync()
    {
        await Einstieg.FocusAsync();
        await _seite.Keyboard.PressAsync("Enter");
    }

    public Task LassNachlesenScheiternAsync(Guid aufgabe) => _seite.RouteAsync($"**/api/aufgaben/{aufgabe}", route => route.AbortAsync());

    public async Task WarteAufAntwortAsync(string methode)
    {
        var antwort = await _seite.WaitForResponseAsync(antwort => antwort.Request.Method == methode && antwort.Url.Contains("/signale/", StringComparison.Ordinal),
            new() { Timeout = 10_000 });
        await antwort.FinishedAsync();
    }

    public async Task<bool> ScrolltWaagerechtAsync() => await _seite.EvaluateAsync<bool>("""
        () => {
            const rolle = document.querySelector("#aufgabe-fenster .aufgabe-rolle");
            const fenster = document.getElementById("aufgabe-fenster");
            return rolle.scrollWidth > rolle.clientWidth + 1 || fenster.scrollWidth > fenster.clientWidth + 1;
        }
        """);

    // Kontrast je Palettenfarbe gegen die Fläche, auf der der Text steht: die Farbe kommt aus derselben Regel wie die gezeichneten Signale
    // (Klasse signal-farbig, Palettenlinie als Eigenschaft), umgerechnet über eine Leinwand nach sRGB.
    public async Task<Dictionary<string, double>> KontrasteAsync(string ortSelektor, string klasse) =>
        await _seite.EvaluateAsync<Dictionary<string, double>>(KontrastSkript, new { ort = ortSelektor, klasse });

    public const string KontrastSkript = """
        ({ ort, klasse }) => {
            const palette = ["yellow", "amber", "orange", "red", "rose", "pink", "magenta", "violet", "indigo", "blue", "sky", "cyan", "teal",
                "green", "lime", "grey"];
            const leinwand = document.createElement("canvas");
            leinwand.width = 1;
            leinwand.height = 1;
            const malen = leinwand.getContext("2d", { willReadFrequently: true });
            const alsRgb = farbe => {
                malen.clearRect(0, 0, 1, 1);
                malen.fillStyle = "#000";
                malen.fillStyle = farbe;
                malen.fillRect(0, 0, 1, 1);
                return Array.from(malen.getImageData(0, 0, 1, 1).data).slice(0, 3);
            };
            const leuchte = rgb => {
                const [r, g, b] = rgb.map(wert => {
                    const anteil = wert / 255;
                    return anteil <= 0.04045 ? anteil / 12.92 : Math.pow((anteil + 0.055) / 1.055, 2.4);
                });
                return 0.2126 * r + 0.7152 * g + 0.0722 * b;
            };
            const flaeche = element => {
                for (let stelle = element; stelle !== null; stelle = stelle.parentElement) {
                    const hintergrund = getComputedStyle(stelle).backgroundColor;
                    if (hintergrund !== "rgba(0, 0, 0, 0)" && hintergrund !== "transparent") {
                        return hintergrund;
                    }
                }
                return "#fff";
            };
            const ortDomElement = document.querySelector(ort);
            const ergebnis = {};
            for (const name of palette) {
                const probe = document.createElement("span");
                probe.className = klasse;
                probe.style.setProperty("--signal-linie", "var(--kd-c-" + name + "-line)");
                probe.textContent = "Probe";
                ortDomElement.append(probe);
                const vorn = leuchte(alsRgb(getComputedStyle(probe).color));
                const hinten = leuchte(alsRgb(flaeche(probe)));
                probe.remove();
                ergebnis[name] = (Math.max(vorn, hinten) + 0.05) / (Math.min(vorn, hinten) + 0.05);
            }
            return ergebnis;
        }
        """;

    // ---------- Karte ----------

    private ILocator Karte(string titel) => _seite.Locator("li.ka").Filter(new() { Has = _seite.Locator(".titel", new() { HasTextString = titel }) });

    private ILocator Zeichen(string titel) => Karte(titel).Locator(".signal-zeichen");

    public async Task KarteTraegtAsync(string titel, string zugaenglicherName, string sichtbarerName, bool farbig)
    {
        var zeichen = Zeichen(titel);
        await Assertions.Expect(zeichen).ToHaveAttributeAsync("aria-label", zugaenglicherName);
        await Assertions.Expect(zeichen.Locator(".signal-namen")).ToHaveTextAsync(sichtbarerName);
        await Assertions.Expect(zeichen.Locator("svg")).ToHaveCountAsync(1);
        if (farbig)
        {
            await Assertions.Expect(zeichen).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bsignal-farbig\b"));
        }
        else
        {
            await Assertions.Expect(zeichen).Not.ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bsignal-farbig\b"));
        }

        var beschrieben = await Karte(titel).Locator(".karte-link").GetAttributeAsync("aria-describedby");
        Assert.That(beschrieben, Is.EqualTo(await zeichen.GetAttributeAsync("id")), "der Link der Karte nennt das Zeichen");
        Assert.That(await zeichen.EvaluateAsync<string>("element => getComputedStyle(element).animationName + '|' + getComputedStyle(element.querySelector('svg')).animationName"),
            Is.EqualTo("none|none"), "das Zeichen ruht");
    }

    public async Task KarteHatPalettenfarbeAsync(string titel, string farbe) =>
        await Assertions.Expect(Zeichen(titel)).ToHaveAttributeAsync("style", new System.Text.RegularExpressions.Regex($@"--signal-linie:\s*var\(--kd-c-{farbe}-line\)"));

    public async Task KarteOhneZeichenAsync(string titel)
    {
        await Assertions.Expect(Karte(titel)).ToHaveCountAsync(1);
        await Assertions.Expect(Zeichen(titel)).ToHaveCountAsync(0);
    }

    // Je Signalname ein eigenes bdi (isoliert), damit ein Steuerzeichen in einem Namen die Nachbarn nicht dreht: die Namen lesen sich
    // von links nach rechts, gemessen an der Stelle des ersten und des letzten Zeichens.
    public async Task<string[]> NamenIsoliertAsync(string titel, params string[] namen)
    {
        var bdi = Zeichen(titel).Locator(".signal-namen bdi");
        await Assertions.Expect(bdi).ToHaveTextAsync(namen);
        return await bdi.EvaluateAllAsync<string[]>("""
            elemente => elemente.map(element => {
                const text = element.firstChild;
                const laenge = text.length;
                const von = (stelle) => { const b = document.createRange(); b.setStart(text, stelle); b.setEnd(text, stelle + 1); return b.getBoundingClientRect().left; };
                const gleiche = element.textContent.length < 2 || von(0) < von(laenge - 1);
                return element.textContent + "|" + getComputedStyle(element).unicodeBidi + ":" + (gleiche ? "ltr" : "umgedreht");
            })
            """);
    }

    public async Task<int> ElementeImZeichenAsync(string titel, string selektor) => await Zeichen(titel).Locator(selektor).CountAsync();

    // Sichtbare Namen höchstens zwei Zeilen und abgeschnitten, der zugängliche Name vollständig.
    public async Task<double[]> NamenzeilenUndAbgeschnittenAsync(string titel) =>
        await Zeichen(titel).Locator(".signal-namen").EvaluateAsync<double[]>("""
            element => {
                const zeilenhoehe = parseFloat(getComputedStyle(element).lineHeight) || parseFloat(getComputedStyle(element).fontSize) * 1.2;
                return [element.clientHeight / zeilenhoehe, element.scrollHeight > element.clientHeight + 1 ? 1 : 0];
            }
            """);

    public async Task<double> KontrastDesZeichensAsync(string titel) => await Zeichen(titel).EvaluateAsync<double>("""
        element => {
            const leinwand = document.createElement("canvas");
            leinwand.width = 1;
            leinwand.height = 1;
            const malen = leinwand.getContext("2d", { willReadFrequently: true });
            const alsRgb = farbe => {
                malen.clearRect(0, 0, 1, 1);
                malen.fillStyle = farbe;
                malen.fillRect(0, 0, 1, 1);
                return Array.from(malen.getImageData(0, 0, 1, 1).data).slice(0, 3);
            };
            const leuchte = rgb => {
                const [r, g, b] = rgb.map(wert => {
                    const anteil = wert / 255;
                    return anteil <= 0.04045 ? anteil / 12.92 : Math.pow((anteil + 0.055) / 1.055, 2.4);
                });
                return 0.2126 * r + 0.7152 * g + 0.0722 * b;
            };
            const vorn = leuchte(alsRgb(getComputedStyle(element).color));
            const hinten = leuchte(alsRgb(getComputedStyle(element.closest("li.ka")).backgroundColor));
            return (Math.max(vorn, hinten) + 0.05) / (Math.min(vorn, hinten) + 0.05);
        }
        """);
}
