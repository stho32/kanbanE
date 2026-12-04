using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Boardsicht
{
    private static readonly Regex Kartenlesepfad = new(@"/api/boards/entwicklung/spalten/\d+/karten(?:\?|$)");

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

    public async Task KartenlinkHatFokusAsync(Guid aufgabe) =>
        await Assertions.Expect(KarteMit(aufgabe).Locator(".karte-link")).ToBeFocusedAsync();

    public async Task<(Task Angefragt, Action Freigeben)> HalteDieNaechsteSpaltenlesungAnAsync()
    {
        var angefragt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await seite.RouteAsync(Kartenlesepfad, async route =>
        {
            angefragt.TrySetResult();
            await freigabe.Task;
            await route.FallbackAsync();
        }, new() { Times = 1 });
        return (angefragt.Task, () => freigabe.TrySetResult());
    }

    public Func<int> ZaehleSpaltenlesungen()
    {
        var anzahl = 0;
        seite.Request += (_, anfrage) =>
        {
            if (anfrage.Method == "GET" && Kartenlesepfad.IsMatch(anfrage.Url))
            {
                Interlocked.Increment(ref anzahl);
            }
        };
        return () => Volatile.Read(ref anzahl);
    }
}
