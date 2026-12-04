using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Boardsicht
{
    private static Regex Kartenlesepfad(string board) => new($@"/api/boards/{Regex.Escape(board)}/spalten/\d+/karten(?:\?|$)");

    private ILocator KarteMit(Guid aufgabe) => seite.Locator($".ka[data-aufgabe='{aufgabe}']");

    public Task StellKartengroesseEinAsync(int breite) => seite.SetViewportSizeAsync(breite, 800);

    public Task OeffneKarteAsync(Guid aufgabe) => KarteMit(aufgabe).Locator(".karte-link").ClickAsync();

    public async Task StelleZeitzoneEinAsync(string zone)
    {
        var protokoll = await seite.Context.NewCDPSessionAsync(seite);
        await protokoll.SendAsync("Emulation.setTimezoneOverride", new Dictionary<string, object> { ["timezoneId"] = zone });
        Assert.That(await seite.EvaluateAsync<string>("() => Intl.DateTimeFormat().resolvedOptions().timeZone"), Is.EqualTo(zone));
    }

    public async Task KlasseIstAsync(Guid aufgabe, string name, bool bekannt, bool hinterDemFenster = false)
    {
        var karte = KarteMit(aufgabe);
        var chip = karte.GetByRole(AriaRole.Group, new() { Name = $"Klasse: {name}", Exact = true, IncludeHidden = hinterDemFenster });
        await Assertions.Expect(chip).ToBeVisibleAsync();
        await Assertions.Expect(chip).ToHaveTextAsync(name);
        var feld = chip.Locator(".karte-klassenfarbe");
        if (bekannt)
        {
            await Assertions.Expect(karte).ToHaveCSSAsync("border-inline-start-width", "3px");
            await Assertions.Expect(feld).ToHaveCSSAsync("width", "10px");
            await Assertions.Expect(feld).ToHaveCSSAsync("border-top-width", "1px");
            await Assertions.Expect(feld).ToHaveAttributeAsync("aria-hidden", "true");
            var textfarbe = await karte.EvaluateAsync<string>("karte => getComputedStyle(karte).color");
            await Assertions.Expect(feld).ToHaveCSSAsync("border-top-color", textfarbe);
            return;
        }

        await Assertions.Expect(karte).ToHaveCSSAsync("border-inline-start-width", "1px");
        await Assertions.Expect(chip).ToHaveCSSAsync("border-top-style", "dashed");
        await Assertions.Expect(feld).ToHaveCountAsync(0);
    }

    public async Task KlasseFehltAsync(Guid aufgabe)
    {
        var karte = KarteMit(aufgabe);
        await Assertions.Expect(karte.Locator(".karte-klasse")).ToHaveCountAsync(0);
        await Assertions.Expect(karte).ToHaveCSSAsync("border-inline-start-width", "1px");
    }

    public Task<string[]> KartenfarbenAsync(Guid aufgabe) => KarteMit(aufgabe).EvaluateAsync<string[]>(
        "karte => { const stil = getComputedStyle(karte); return [stil.backgroundColor, stil.borderInlineStartColor]; }");

    public async Task KeineMetadatenzeileAsync(Guid aufgabe) =>
        await Assertions.Expect(KarteMit(aufgabe).Locator(":scope > :not(.karte-link)")).ToHaveCountAsync(0);

    public async Task ZeigtZeilenfolgeAsync(Guid aufgabe)
    {
        var zeilen = await KarteMit(aufgabe).EvaluateAsync<string[]>("""
            karte => Array.from(karte.children).map(zeile => {
                if (zeile.matches("a")) return "Link";
                if (zeile.matches(".signal-zeichen")) return "Signal";
                if (zeile.querySelector(".karte-klasse")) return "Klasse";
                if (zeile.querySelector(".karte-label")) return "Labels";
                if (zeile.querySelector(".karte-faellig")) return "Fälligkeit";
                if (zeile.querySelector(".karte-herkunft")) return "Herkunft";
                return zeile.textContent.trim();
            })
            """);
        Assert.That(zeilen, Is.EqualTo(new[] { "Link", "Signal", "Klasse", "Zuständig: mi", "Labels", "Fälligkeit", "Herkunft" }));
    }

    public async Task ZeigtMetadatenAsync(Guid aufgabe, string[] labels, string faellig, string[] herkuenfte)
    {
        var karte = KarteMit(aufgabe);
        await Assertions.Expect(karte.Locator(".karte-label:visible")).ToHaveTextAsync(labels);
        await Assertions.Expect(karte.Locator(".karte-faellig")).ToHaveTextAsync(faellig);
        await ZeigtHerkunftAsync(aufgabe, herkuenfte);
        await Assertions.Expect(karte.Locator("img, b, .karte-herkunft a")).ToHaveCountAsync(0);
        Assert.That(await seite.EvaluateAsync<bool>("() => window.__x === undefined"), Is.True);
    }

    public async Task ZeigtHerkunftAsync(Guid aufgabe, string[] herkuenfte) =>
        await Assertions.Expect(KarteMit(aufgabe).Locator(".karte-herkunft:visible")).ToHaveTextAsync(herkuenfte);

    public async Task KartePasstAsync(Guid aufgabe)
    {
        Assert.That(await KarteMit(aufgabe).EvaluateAsync<bool>("""
            karte => document.documentElement.scrollWidth <= document.documentElement.clientWidth
                && [karte, ...karte.querySelectorAll(".karte-label, .karte-herkunft")]
                    .every(element => element.scrollWidth <= element.clientWidth)
            """), Is.True);
    }

    public async Task KartenlinkHeisstAsync(Guid aufgabe, string name) =>
        await Assertions.Expect(KarteMit(aufgabe).Locator(".karte-link")).ToHaveAccessibleNameAsync(new Regex("^" + Regex.Escape(name) + "$"));

    // Kontrast von Nummer, Titel, Fälligkeit und Herkunft gegen den Grund der Karte, gemessen an den berechneten Farben der Produktionsstile.
    public Task<Dictionary<string, double>> TextkontrasteAsync(Guid aufgabe) => KarteMit(aufgabe).EvaluateAsync<Dictionary<string, double>>("""
        karte => {
            const leinwand = document.createElement("canvas").getContext("2d", { willReadFrequently: true });
            const kanaele = farbe => {
                leinwand.clearRect(0, 0, 1, 1);
                leinwand.fillStyle = "#000000";
                leinwand.fillStyle = farbe;
                leinwand.fillRect(0, 0, 1, 1);
                return Array.from(leinwand.getImageData(0, 0, 1, 1).data.slice(0, 3));
            };
            const linear = kanal => { const wert = kanal / 255; return wert <= 0.04045 ? wert / 12.92 : Math.pow((wert + 0.055) / 1.055, 2.4); };
            const leuchtdichte = farbe => { const [r, g, b] = kanaele(farbe); return 0.2126 * linear(r) + 0.7152 * linear(g) + 0.0722 * linear(b); };
            const grund = leuchtdichte(getComputedStyle(karte).backgroundColor);
            const verhaeltnis = element => {
                const text = leuchtdichte(getComputedStyle(element).color);
                return (Math.max(grund, text) + 0.05) / (Math.min(grund, text) + 0.05);
            };
            const messung = {};
            for (const [name, selektor] of [["Nummer", ".nr"], ["Titel", ".titel"], ["Fälligkeit", ".karte-faellig"], ["Herkunft", ".karte-herkunft"]]) {
                const element = karte.querySelector(selektor);
                if (element === null) throw new Error("Die Karte zeigt keine " + name);
                messung[name] = verhaeltnis(element);
            }
            return messung;
        }
        """);

    public async Task KartenlinkHatFokusAsync(Guid aufgabe) =>
        await Assertions.Expect(KarteMit(aufgabe).Locator(".karte-link")).ToBeFocusedAsync();

    public async Task<(Task Angefragt, Action Freigeben)> HalteDieNaechsteSpaltenlesungAnAsync(string board = "entwicklung")
    {
        var angefragt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await seite.RouteAsync(Kartenlesepfad(board), async route =>
        {
            angefragt.TrySetResult();
            await freigabe.Task;
            await route.FallbackAsync();
        }, new() { Times = 1 });
        return (angefragt.Task, () => freigabe.TrySetResult());
    }

    public Func<int> ZaehleSpaltenlesungen(string board = "entwicklung")
    {
        var anzahl = 0;
        var lesepfad = Kartenlesepfad(board);
        seite.Request += (_, anfrage) =>
        {
            if (anfrage.Method == "GET" && lesepfad.IsMatch(anfrage.Url))
            {
                Interlocked.Increment(ref anzahl);
            }
        };
        return () => Volatile.Read(ref anzahl);
    }

    // Die nächste Leseantwort der Aufgabe selbst (das Fenster liest nach): Wer danach noch eine Spaltenlesung sucht, wartet nicht mehr vergeblich.
    public Task BeobachteDasNachlesenDerAufgabeAsync(Guid aufgabe) => seite.WaitForResponseAsync(
        antwort => antwort.Request.Method == "GET" && antwort.Url.EndsWith($"/api/aufgaben/{aufgabe}", StringComparison.Ordinal), new() { Timeout = 10_000 });

    // Die Reihenfolge der Änderungsantworten („PATCH 409“) und der Spaltenlesungen („SPALTE“) des Boards, wie die Seite sie erlebt.
    public Func<string[]> ProtokolliereAenderungenUndSpaltenlesungen()
    {
        var ereignisse = new List<string>();
        var lesepfad = Kartenlesepfad("entwicklung");
        seite.Request += (_, anfrage) =>
        {
            if (anfrage.Method == "GET" && lesepfad.IsMatch(anfrage.Url))
            {
                lock (ereignisse)
                {
                    ereignisse.Add("SPALTE");
                }
            }
        };
        seite.Response += (_, antwort) =>
        {
            if (antwort.Request.Method == "PATCH")
            {
                lock (ereignisse)
                {
                    ereignisse.Add($"PATCH {antwort.Status}");
                }
            }
        };
        return () =>
        {
            lock (ereignisse)
            {
                return ereignisse.ToArray();
            }
        };
    }

    // Was der Mensch vom Board sieht und wo sein Fokus liegt; zwei gleiche Werte heißen: nichts hat sich gezeichnet oder bewegt.
    public async Task<string> SichtUndFokusAsync() => await seite.EvaluateAsync<string>("""
        () => {
            const aktiv = document.activeElement;
            const fokus = aktiv.tagName + "|" + aktiv.id + "|" + aktiv.className + "|" + (aktiv.getAttribute("aria-label") || aktiv.textContent || "").trim().slice(0, 60);
            return document.querySelector(".bahnen").outerHTML + "\n" + fokus;
        }
        """);
}
