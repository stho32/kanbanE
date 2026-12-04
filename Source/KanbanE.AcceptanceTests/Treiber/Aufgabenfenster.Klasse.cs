using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Aufgabenfenster
{
    private ILocator Kopf => Fenster.Locator(".aufgabe-kopf");
    private ILocator Kopfklasse => Kopf.Locator(".klassenkopf-chip:not([hidden])");
    private ILocator Farbfeld => Kopfklasse.Locator(".klassenkopf-farbfeld:not([hidden])");
    private int _skriptdialoge;

    public int Skriptdialoge => _skriptdialoge;

    public void BeobachteSkriptdialoge() => seite.Dialog += async (_, dialog) =>
    {
        Interlocked.Increment(ref _skriptdialoge);
        await dialog.DismissAsync();
    };

    public Task<int> MarkupImTitelAsync() => Kopf.Locator("h2 img").CountAsync();

    public async Task ZeigtBekannteKlasseAsync(string bezeichnung)
    {
        await ZeigtKlasseVorDemTitelAsync(bezeichnung);
        await Expect(Farbfeld).ToBeVisibleAsync();
        var farben = await KopffarbenAsync();
        var felderfarben = await Fenster.Locator(".felder-gruppe[data-feld=klasse] .felder-klasse").EvaluateAsync<string[]>(
            "chip => [getComputedStyle(chip).backgroundColor, getComputedStyle(chip).borderInlineStartColor]");
        Assert.That(farben, Is.EqualTo(new[] { felderfarben[0], felderfarben[1], felderfarben[1], "4px" }));
    }

    public async Task ZeigtKlasseVorDemTitelAsync(string bezeichnung)
    {
        await Expect(Kopfklasse).ToHaveCountAsync(1);
        await Expect(Kopfklasse.Locator("bdi")).ToHaveTextAsync(bezeichnung);
        await Expect(Kopfklasse).ToBeInViewportAsync();
        Assert.That(await Kopfklasse.EvaluateAsync<bool>("chip => chip.previousElementSibling.id === 'aufgabe-fenster-nr' && chip.nextElementSibling.id === 'aufgabe-fenster-titeltext'"), Is.True);
    }

    public async Task<string[]> KopffarbenAsync() => await Fenster.EvaluateAsync<string[]>("""
        fenster => {
          const kopf = getComputedStyle(fenster.querySelector('.aufgabe-kopf'));
          const rahmen = getComputedStyle(fenster);
          const farbfeld = fenster.querySelector('.klassenkopf-chip:not([hidden]) .klassenkopf-farbfeld:not([hidden])');
          return [kopf.backgroundColor, rahmen.borderTopColor, farbfeld ? getComputedStyle(farbfeld).backgroundColor : '', rahmen.borderTopWidth];
        }
        """);

    public async Task ZeigtNeutralenKopfAsync()
    {
        await Expect(Kopfklasse).ToHaveCountAsync(0);
        await KopffarbenSindNeutralAsync();
    }

    public async Task ZeigtFremdeKlasseAsync(string schluessel)
    {
        await ZeigtKlasseVorDemTitelAsync(schluessel);
        await Expect(Farbfeld).ToHaveCountAsync(0);
        await Expect(Kopfklasse).ToHaveCSSAsync("border-top-style", "dashed");
        await KopffarbenSindNeutralAsync();
    }

    private async Task KopffarbenSindNeutralAsync()
    {
        // Geschlossene Dialoge haben keinen Layout-Kasten, ihre berechneten Farben und der Streifen müssen trotzdem neutral sein.
        Assert.That(await Fenster.EvaluateAsync<bool>("""
            fenster => {
              const rahmen = getComputedStyle(fenster);
              const kopf = getComputedStyle(fenster.querySelector('.aufgabe-kopf'));
              const probe = document.createElement('span');
              probe.style.color = 'var(--kd-line-strong)';
              probe.style.backgroundColor = 'var(--kd-sunken)';
              fenster.append(probe);
              const neutral = getComputedStyle(probe);
              const stimmt = kopf.backgroundColor === neutral.backgroundColor && rahmen.borderTopColor === neutral.color && rahmen.borderTopWidth === '4px';
              probe.remove();
              return stimmt;
            }
            """), Is.True, "neutraler Kopfgrund und neutraler 4-px-Streifen");
    }

    public async Task KlasseIstNurTextAsync()
    {
        await Expect(Kopf.GetByRole(AriaRole.Button, new() { Name = "Klasse: Fehler" })).ToHaveCountAsync(0);
        var fokussierbar = await Kopfklasse.EvaluateAsync<bool>("chip => chip.tabIndex >= 0 || chip.matches('[tabindex], [contenteditable], [role=button]')");
        Assert.That(fokussierbar, Is.False);
    }

    public async Task ScrolleDenInhaltAsync()
    {
        var gescrollt = await Fenster.Locator(".aufgabe-rolle").EvaluateAsync<int>("rolle => { rolle.scrollTop = rolle.scrollHeight; return rolle.scrollTop; }");
        Assert.That(gescrollt, Is.GreaterThan(0));
    }

    public async Task WechsleZurGelesenenAufgabeAsync(string hash, Guid aufgabe)
    {
        var lesen = seite.WaitForResponseAsync(antwort =>
            antwort.Request.Method == "GET" && antwort.Url.EndsWith($"/api/aufgaben/{aufgabe}", StringComparison.Ordinal));
        await seite.EvaluateAsync("hash => { window.location.hash = hash; }", hash);
        var antwort = await lesen;
        await antwort.FinishedAsync();
        Assert.That(antwort.Ok, Is.True, "Die Zielaufgabe ist gelesen.");
    }

    public Task UnterbindeLiveNachlesenAsync() => seite.RouteAsync(Leseweg, route =>
    {
        if (route.Request.Method == "GET")
        {
            return route.AbortAsync("connectionfailed");
        }

        return route.FallbackAsync();
    });

    public Task BeobachteDenKlassenwechselAsync() => Fenster.EvaluateAsync("""
        fenster => {
          window.klassenpaare = [];
          const notiere = () => {
            const kopf = Array.from(fenster.querySelectorAll('.klassenkopf-chip:not([hidden]) bdi')).map(chip => chip.textContent);
            const feld = fenster.querySelector('.felder-gruppe[data-feld=klasse] .felder-klasse');
            const paar = kopf.join(',') + '|' + feld?.textContent;
            if (window.klassenpaare.at(-1) !== paar) window.klassenpaare.push(paar);
          };
          new MutationObserver(notiere).observe(fenster, {subtree: true, childList: true, characterData: true, attributes: true});
          notiere();
        }
        """);

    public Task<string[]> BeobachteteKlassenpaareAsync() => seite.EvaluateAsync<string[]>("() => window.klassenpaare");

    public Task<string[]> PalettenfarbenAsync() => seite.EvaluateAsync<string[]>("""
        () => Array.from(getComputedStyle(document.documentElement))
          .filter(name => /^--kd-c-[a-z]+-line$/.test(name))
          .map(name => name.slice('--kd-c-'.length, -'-line'.length))
        """);

    public async Task KontrasteGenuegenAsync(string farbe)
    {
        var texte = await Kopf.EvaluateAsync<Dictionary<string, double>>("""
            kopf => Object.fromEntries(
              ['#aufgabe-fenster-nr', '#aufgabe-fenster-titeltext', '.klassenkopf-chip bdi', '.klassenkopf-farbfeld']
                .map(selektor => {
                  const stil = getComputedStyle(kopf.querySelector(selektor));
                  const kontrast = KONTRAST;
                  const vordergrund = selektor === '.klassenkopf-farbfeld' ? stil.borderTopColor : stil.color;
                  return [selektor, kontrast(vordergrund, getComputedStyle(kopf).backgroundColor)];
                }))
            """.Replace("KONTRAST", Kontrast, StringComparison.Ordinal));

        foreach (var (selektor, kontrast) in texte)
        {
            var minimum = 4.5;
            if (selektor == ".klassenkopf-farbfeld")
            {
                minimum = 3;
            }

            Assert.That(kontrast, Is.GreaterThanOrEqualTo(minimum), $"{farbe}: {selektor}");
        }

        await seite.Keyboard.PressAsync("Tab");
        foreach (var name in new[] { "Titel bearbeiten", "Aktionen", "Aufgabenfenster schließen" })
        {
            var knopf = Kopf.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
            await knopf.FocusAsync();
            var kontrast = await knopf.EvaluateAsync<double>("""
                knopf => {
                  const stil = getComputedStyle(knopf);
                  if (!knopf.matches(':focus-visible') || stil.outlineStyle === 'none' || parseFloat(stil.outlineWidth) < 2) return 0;
                  const kontrast = KONTRAST;
                  return kontrast(stil.outlineColor, getComputedStyle(knopf.closest('.aufgabe-kopf')).backgroundColor);
                }
                """.Replace("KONTRAST", Kontrast, StringComparison.Ordinal));
            Assert.That(kontrast, Is.GreaterThanOrEqualTo(3), $"{farbe}: Fokusring {name}");
        }
    }

    private const string Kontrast = """
        (vordergrund, hintergrund) => {
          const leinwand = document.createElement('canvas');
          leinwand.width = leinwand.height = 1;
          const pixel = leinwand.getContext('2d', {willReadFrequently: true});
          const leuchtdichte = farbe => {
            pixel.fillStyle = farbe;
            pixel.fillRect(0, 0, 1, 1);
            const [r, g, b] = Array.from(pixel.getImageData(0, 0, 1, 1).data).slice(0, 3).map(kanal => {
              const srgb = kanal / 255;
              return srgb <= 0.04045 ? srgb / 12.92 : ((srgb + 0.055) / 1.055) ** 2.4;
            });
            return 0.2126 * r + 0.7152 * g + 0.0722 * b;
          };
          const a = leuchtdichte(vordergrund);
          const b = leuchtdichte(hintergrund);
          return (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
        }
        """;

    public async Task KlasseStehtInEigenerZeileAsync()
    {
        var eigeneZeile = await Kopfklasse.EvaluateAsync<bool>("""
            chip => {
              const nummer = chip.previousElementSibling.getBoundingClientRect();
              const klasse = chip.getBoundingClientRect();
              const titel = chip.nextElementSibling.getBoundingClientRect();
              const kopf = chip.closest('.aufgabe-kopf');
              const innenbreite = kopf.clientWidth - parseFloat(getComputedStyle(kopf).paddingLeft) - parseFloat(getComputedStyle(kopf).paddingRight);
              return nummer.bottom <= klasse.top && klasse.bottom <= titel.top && titel.width >= innenbreite - 1;
            }
            """);
        Assert.That(eigeneZeile, Is.True, "Klasse zwischen Nummer und Titel; Titel über die ganze Kopf-Innenbreite");
    }
}
