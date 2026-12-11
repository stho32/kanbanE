using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Browser-Treiber des Abschnitts „Felder“ und des Titels im Kopf des Aufgabenfensters (R00045, Artboard D0011 #felder-*):
// kennt als einziger Selektoren, Rollen, Wortlaute der Knöpfe und die Pfade des Änderungswegs und des Bewegens.
internal sealed class Felderabschnitt(IPage seite)
{
    private const string Aenderungsweg = "**/api/aufgaben/*";

    private ILocator Fenster => seite.Locator("#aufgabe-fenster");
    private ILocator Abschnitt => seite.Locator("#aufgabe-fenster section[data-abschnitt='felder']");
    private ILocator Kopfplatz => seite.Locator("#aufgabe-fenster-kopfplatz");
    private ILocator Titelstift => Kopfplatz.GetByRole(AriaRole.Button, new() { Name = "Titel bearbeiten", Exact = true });
    private ILocator Titelfeld => Kopfplatz.GetByRole(AriaRole.Textbox, new() { Name = "Titel", Exact = true });
    private ILocator Gruppe(string feld) => Abschnitt.Locator($".felder-gruppe[data-feld='{feld}']");

    public async Task IstGeladenAsync() => await Assertions.Expect(Abschnitt.Locator("#aufgabe-felder-titel")).ToHaveTextAsync("Felder");

    public async Task ZeigtAsync(string spalte, string klasse, string[] labels, string faelligkeit)
    {
        await Assertions.Expect(Gruppe("spalte").Locator(".felder-wahl, .felder-platz").First).ToContainTextAsync(spalte);
        await Assertions.Expect(Gruppe("klasse").Locator(".felder-klasse, .felder-wahl > span:first-child, span:not(.felder-name)").First).ToHaveTextAsync(klasse);
        if (labels.Length == 0)
        {
            await Assertions.Expect(Gruppe("labels").GetByText("Keine Labels", new() { Exact = true })).ToBeVisibleAsync();
        }
        else
        {
            await Assertions.Expect(Gruppe("labels").Locator(".felder-chip")).ToHaveTextAsync(labels);
        }

        await Assertions.Expect(Gruppe("faellig").Locator(".felder-wert, .felder-leer").First).ToHaveTextAsync(faelligkeit);
    }

    public async Task<string?> KlassenfarbeAsync() =>
        await Gruppe("klasse").Locator(".felder-klasse").EvaluateAsync<string?>("element => element.style.getPropertyValue('--klasse-linie') || null");

    public async Task ZeigtKeineBedienelementeAsync()
    {
        await Assertions.Expect(Titelstift).ToHaveCountAsync(0);
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Button)).ToHaveCountAsync(0);
        await Assertions.Expect(Abschnitt.Locator("input, textarea, select")).ToHaveCountAsync(0);
    }

    public async Task SpalteIstNurTextAsync()
    {
        await Assertions.Expect(Gruppe("spalte").Locator(".felder-wahl")).ToHaveCountAsync(0);
        await Assertions.Expect(Gruppe("spalte").Locator(".felder-platz").First).ToBeVisibleAsync();
    }

    public async Task<string[]> AnderePlatzierungenAsync() =>
        (await Gruppe("spalte").Locator(".felder-andere li").AllTextContentsAsync()).ToArray();

    public async Task ZeigtAnderePlatzierungAsync(string titel, string spalte, string? adresse)
    {
        var zeilen = Gruppe("spalte").Locator(".felder-andere li");
        await Assertions.Expect(zeilen).ToHaveCountAsync(1);
        await Assertions.Expect(zeilen.Locator("bdi")).ToHaveTextAsync([titel, spalte]);
        var nebenzeile = zeilen.Locator(".board-adresse");
        if (adresse is null)
        {
            await Assertions.Expect(nebenzeile).ToHaveCountAsync(0);
            return;
        }
        await Assertions.Expect(nebenzeile).ToHaveTextAsync("Adresse " + adresse);
    }

    public async Task<string[]> PlatzierungenAsync() => await Gruppe("spalte").EvaluateAsync<string[]>("""
        gruppe => {
            const eigene = gruppe.querySelector(".felder-wahl, .felder-platz:not(li)");
            const name = gruppe.querySelector(".felder-name").textContent.replace(/^Spalte · /, "");
            const zeilen = [];
            if (eigene) zeilen.push(name + eigene.firstChild.textContent.trim());
            for (const li of gruppe.querySelectorAll(".felder-andere li")) zeilen.push(li.textContent.replace(": ", ""));
            return zeilen;
        }
        """);

    public Task WaehleDenTitelstiftAsync() => Titelstift.ClickAsync();

    public async Task TitelstiftIstDaAsync() => await Assertions.Expect(Titelstift).ToHaveCountAsync(1);

    public async Task SchreibeTitelAsync(string titel)
    {
        await Titelfeld.FocusAsync();
        await seite.Keyboard.PressAsync("Control+A");
        await seite.Keyboard.InsertTextAsync(titel);
    }

    public async Task<string> TitelfeldwertAsync() => await Titelfeld.InputValueAsync();

    public async Task FokusLiegtImTitelfeldAsync() => await Assertions.Expect(Titelfeld).ToBeFocusedAsync();

    public async Task FokusLiegtAufDemTitelstiftAsync() => await Assertions.Expect(Titelstift).ToBeFocusedAsync();

    public async Task TitelfeldIstUngueltigAsync() => await Assertions.Expect(Titelfeld).ToHaveAttributeAsync("aria-invalid", "true");

    public async Task TitelfeldIstGesperrtAsync() => await Assertions.Expect(Titelfeld).ToHaveAttributeAsync("readonly", "");

    public async Task TiteleditorIstZuAsync() => await Assertions.Expect(Titelfeld).ToHaveCountAsync(0);

    public async Task ZeigtTitelmeldungAsync(string text) => await Assertions.Expect(Kopfplatz.GetByRole(AriaRole.Alert)).ToHaveTextAsync(text);

    public async Task ZeigtTitelstatusAsync(string text) =>
        await Assertions.Expect(Kopfplatz.GetByRole(AriaRole.Status).Filter(new() { HasText = text })).ToHaveCountAsync(1);

    public async Task TitelknoepfeHeissenAsync(string links, string rechts)
    {
        await Assertions.Expect(Kopfplatz.Locator("#aufgabe-felder-titel-verwerfen")).ToHaveTextAsync(links);
        await Assertions.Expect(Kopfplatz.Locator("#aufgabe-felder-titel-speichern")).ToHaveTextAsync(rechts);
    }

    public Task KlickeImKopfAsync(string knopf) => Kopfplatz.GetByRole(AriaRole.Button, new() { Name = knopf, Exact = true }).ClickAsync();

    public Task DoppelklickeTitelSpeichernAsync() => Kopfplatz.Locator("#aufgabe-felder-titel-speichern").DblClickAsync(new() { Force = true });

    public Task DrueckeAsync(string taste) => seite.Keyboard.PressAsync(taste);

    public Task KlickeTitelSpeichernAsync() => Kopfplatz.Locator("#aufgabe-felder-titel-speichern").ClickAsync();

    // Rolle und Name des fokussierten Elements; „(unsichtbar)“, wenn der Fokus nicht sichtbar ist, „(außerhalb)“ außerhalb des Fensters.
    public async Task<string> FokusAsync() => await seite.EvaluateAsync<string>("""
        () => {
            const element = document.activeElement;
            const art = element.getAttribute("role") || element.tagName.toLowerCase();
            const name = (element.getAttribute("aria-label") || element.textContent || "").trim().slice(0, 60);
            const istSichtbar = element.matches(":focus-visible") && getComputedStyle(element).outlineStyle !== "none";
            const istImFenster = document.getElementById("aufgabe-fenster").contains(element);
            return art + ":" + name + (istSichtbar ? "" : " (unsichtbar)") + (istImFenster ? "" : " (außerhalb)");
        }
        """);

    // Die Auswahl per Tastatur öffnen und den Fokus auf einen Eintrag legen (der Fokus bleibt so sichtbar).
    public async Task FokussiereDenEintragAsync(string feld, string eintrag)
    {
        await Abschnitt.Locator($"#aufgabe-felder-{feld}wahl").FocusAsync();
        await seite.Keyboard.PressAsync("Enter");
        await Abschnitt.Locator($"#aufgabe-felder-{feld}liste").GetByRole(AriaRole.Option, new() { Name = eintrag, Exact = true }).FocusAsync();
    }

    public Task OeffneAuswahlAsync(string feld) => Abschnitt.Locator($"#aufgabe-felder-{feld}wahl").ClickAsync();

    public async Task WaehleAsync(string feld, string eintrag)
    {
        await OeffneAuswahlAsync(feld);
        await Abschnitt.Locator($"#aufgabe-felder-{feld}liste").GetByRole(AriaRole.Option, new() { Name = eintrag, Exact = true }).ClickAsync();
    }

    public async Task<string[]> AuswahleintraegeAsync(string feld) =>
        (await Abschnitt.Locator($"#aufgabe-felder-{feld}liste").GetByRole(AriaRole.Option).AllTextContentsAsync()).ToArray();

    public async Task AuswahlIstZuAsync(string feld) => await Assertions.Expect(Abschnitt.Locator($"#aufgabe-felder-{feld}liste")).ToHaveCountAsync(0);

    public async Task FokusLiegtAufDerWahlAsync(string feld) => await Assertions.Expect(Abschnitt.Locator($"#aufgabe-felder-{feld}wahl")).ToBeFocusedAsync();

    public async Task SchreibeLabelsAsync(string zeilen)
    {
        await Abschnitt.GetByRole(AriaRole.Button, new() { Name = "Labels bearbeiten", Exact = true }).ClickAsync();
        var feld = Abschnitt.GetByRole(AriaRole.Textbox, new() { Name = "Labels", Exact = true });
        await feld.FocusAsync();
        await seite.Keyboard.PressAsync("Control+A");
        await seite.Keyboard.InsertTextAsync(zeilen);
    }

    public async Task OeffneDasDatumAsync() => await Gruppe("faellig").Locator("#aufgabe-felder-faelligwahl").ClickAsync();

    public async Task SchreibeDatumAsync(string datum)
    {
        await OeffneDasDatumAsync();
        var feld = Gruppe("faellig").GetByRole(AriaRole.Textbox, new() { Name = "Datum (TT.MM.JJJJ)", Exact = true });
        await feld.FocusAsync();
        await seite.Keyboard.PressAsync("Control+A");
        await seite.Keyboard.InsertTextAsync(datum);
    }

    public async Task<string> DatumsfeldwertAsync() =>
        await Gruppe("faellig").GetByRole(AriaRole.Textbox, new() { Name = "Datum (TT.MM.JJJJ)", Exact = true }).InputValueAsync();

    public async Task DatumseditorIstZuAsync() =>
        await Assertions.Expect(Gruppe("faellig").GetByRole(AriaRole.Textbox, new() { Name = "Datum (TT.MM.JJJJ)", Exact = true })).ToHaveCountAsync(0);

    public async Task DatumsknopfIstGesperrtAsync() => await Assertions.Expect(Gruppe("faellig").Locator("#aufgabe-felder-faelligwahl")).ToBeDisabledAsync();

    // Klick auch auf einen gesperrten Knopf: die Sperre muss im Fenster wirken, nicht erst im Browser.
    public Task KlickeDenDatumsknopfTrotzSperreAsync() => Gruppe("faellig").Locator("#aufgabe-felder-faelligwahl").ClickAsync(new() { Force = true });

    public async Task WaehleImKalenderAsync(string tag)
    {
        await KlickeAsync("Kalender öffnen");
        await Gruppe("faellig").Locator("#aufgabe-felder-kalender").GetByRole(AriaRole.Button, new() { Name = tag, Exact = true }).ClickAsync();
    }

    // Touch: tippen statt klicken, Text wie eine Bildschirmtastatur einsetzen (ohne Enter).
    public async Task TippeEinDatumAsync(string datum)
    {
        await Gruppe("faellig").Locator("#aufgabe-felder-faelligwahl").TapAsync();
        await Gruppe("faellig").GetByRole(AriaRole.Textbox, new() { Name = "Datum (TT.MM.JJJJ)", Exact = true }).FillAsync(datum);
    }

    public Task TippeAsync(string feld, string knopf) => Gruppe(feld).GetByRole(AriaRole.Button, new() { Name = knopf, Exact = true }).TapAsync();

    public async Task<string> LabelfeldwertAsync() => await Abschnitt.GetByRole(AriaRole.Textbox, new() { Name = "Labels", Exact = true }).InputValueAsync();

    public async Task LabelknoepfeHeissenAsync(string links, string rechts)
    {
        await Assertions.Expect(Abschnitt.Locator("#aufgabe-felder-labels-verwerfen")).ToHaveTextAsync(links);
        await Assertions.Expect(Abschnitt.Locator("#aufgabe-felder-labels-speichern")).ToHaveTextAsync(rechts);
    }

    public async Task DatumsknopfHeisstAsync(string text) => await Assertions.Expect(Gruppe("faellig").Locator("#aufgabe-felder-faelligwahl")).ToHaveTextAsync(text);

    public Task KlickeAsync(string knopf) => Abschnitt.GetByRole(AriaRole.Button, new() { Name = knopf, Exact = true }).ClickAsync();

    public async Task ZeigtMeldungAsync(string feld, string text) => await Assertions.Expect(Gruppe(feld).GetByRole(AriaRole.Alert)).ToHaveTextAsync(text);

    public async Task ZeigtMeldungMitAsync(string feld, string text) => await Assertions.Expect(Gruppe(feld).GetByRole(AriaRole.Alert)).ToContainTextAsync(text);

    public async Task ZeigtStatusAsync(string feld, string text) =>
        await Assertions.Expect(Gruppe(feld).GetByRole(AriaRole.Status).Filter(new() { HasText = text })).ToHaveCountAsync(1);

    public async Task ZeigtGewaehltAsync(string feld, string text) => await Assertions.Expect(Gruppe(feld).Locator(".felder-gewaehlt")).ToHaveTextAsync(text);

    public async Task ZeigtRueckfrageAsync() =>
        await Assertions.Expect(Fenster.GetByRole(AriaRole.Group, new() { Name = "Entwurf verwerfen?" })).ToBeVisibleAsync();

    public async Task FokusLiegtAufAsync(string knopf) =>
        await Assertions.Expect(Fenster.GetByRole(AriaRole.Button, new() { Name = knopf, Exact = true })).ToBeFocusedAsync();

    // Antworten des Änderungswegs um `millisekunden` verzögern oder durch einen Status bzw. Abbruch ersetzen; Lesen bleibt echt.
    public async Task VerzoegereDasSpeichernAsync(int millisekunden) => await seite.RouteAsync(Aenderungsweg, async route =>
    {
        if (route.Request.Method != "PATCH")
        {
            await route.FallbackAsync();
            return;
        }

        await Task.Delay(millisekunden);
        await route.ContinueAsync();
    });

    public async Task BeantworteDasSpeichernMitAsync(int status, string koerper) => await seite.RouteAsync(Aenderungsweg, async route =>
    {
        if (route.Request.Method != "PATCH")
        {
            await route.FallbackAsync();
            return;
        }

        if (status == 0)
        {
            await route.AbortAsync();
            return;
        }

        await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = koerper });
    });

    // Die erste Änderung kommt beim Server an: erst ändert „der andere“ seinen Stand, dann bekommt das Fenster das 409; weitere Änderungen laufen echt.
    public async Task BeantworteDieErsteAenderungMit409NachAsync(Func<Task> derAndereAendert)
    {
        var gesehen = 0;
        await seite.RouteAsync(Aenderungsweg, async route =>
        {
            if (route.Request.Method != "PATCH" || Interlocked.Exchange(ref gesehen, 1) == 1)
            {
                await route.FallbackAsync();
                return;
            }

            await derAndereAendert();
            await route.FulfillAsync(new() { Status = 409, ContentType = "application/json", Body = """{"fehler":"aufgabe.veraltet"}""" });
        });
    }

    // Leseantwort gefälscht: darfBearbeiten wahr (Angriffsmatrix I0101 B5) — der Server entscheidet trotzdem.
    public async Task FaelscheDasBearbeitungsrechtAsync(string echteLeseantwort)
    {
        var gefaelscht = echteLeseantwort.Replace("\"darfBearbeiten\":false", "\"darfBearbeiten\":true", StringComparison.Ordinal);
        Assert.That(gefaelscht, Is.Not.EqualTo(echteLeseantwort), "die echte Antwort verneint das Recht");
        await seite.RouteAsync(Aenderungsweg, async route =>
        {
            if (route.Request.Method != "GET")
            {
                await route.FallbackAsync();
                return;
            }

            await route.FulfillAsync(new() { Status = 200, ContentType = "application/json", Body = gefaelscht });
        });
    }

    // Der Server hat gespeichert (die Testwelt setzt den Wert), das Fenster bekommt aber nur 503 (Nachlesen nach PO #101).
    public async Task BeantworteDasSpeichernNachDemSpeichernMit503Async(Func<Task> speichere) => await seite.RouteAsync(Aenderungsweg, async route =>
    {
        if (route.Request.Method != "PATCH")
        {
            await route.FallbackAsync();
            return;
        }

        await speichere();
        await route.FulfillAsync(new() { Status = 503, ContentType = "application/json", Body = "{}" });
    });

    // Auf genau diese Antwort warten, samt Körper, nie eine feste Zeit.
    public async Task WarteAufDieAntwortDesSpeichernsAsync()
    {
        var antwort = await seite.WaitForResponseAsync(antwort => antwort.Request.Method == "PATCH", new() { Timeout = 10_000 });
        await antwort.FinishedAsync();
    }

    public Task HebeUmleitungenAufAsync() => seite.UnrouteAllAsync();

    public async Task<bool> ScrolltDasFensterWaagerechtAsync() => await seite.EvaluateAsync<bool>("""
        () => {
            const rolle = document.querySelector("#aufgabe-fenster .aufgabe-rolle");
            const fenster = document.getElementById("aufgabe-fenster");
            return rolle.scrollWidth > rolle.clientWidth + 1 || fenster.scrollWidth > fenster.clientWidth + 1;
        }
        """);

    public async Task<int> ElementeImFensterAsync(string selektor) => await Fenster.Locator(selektor).CountAsync();

    public static bool IstPatch(string anfrage) => Regex.IsMatch(anfrage, "^PATCH /api/aufgaben/");

    public static bool IstBewegen(string anfrage) => Regex.IsMatch(anfrage, "^POST /api/boards/[^/]+/bewegen");
}
