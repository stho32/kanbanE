using System.Text.Json;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class FeldkontrastImBrowser(IPage seite)
{
    private const string Felder = """
        input:not([type=hidden],[type=checkbox],[type=radio],[type=color],[type=file],[type=range],[type=button],[type=submit],[type=reset],[type=image]),
        textarea, select, [role=textbox], [role=searchbox], [role=combobox], [contenteditable=true], .felder-wahl
        """;

    // Wahlfelder (Kreuzkästchen, Radioknöpfe) zeichnet der Browser selbst und sie zählen nicht als Textfelder; ihren Fokusring misst die Abtastung trotzdem.
    private const string Wahlfelder = "input[type=checkbox], input[type=radio]";

    public async Task StelleDarstellungEinAsync(Feldthema thema, int breite)
    {
        await seite.SetViewportSizeAsync(breite, 900);
        var farbschema = ColorScheme.Light;
        if (thema == Feldthema.Systemdunkel)
        {
            farbschema = ColorScheme.Dark;
        }

        await seite.EmulateMediaAsync(new() { ColorScheme = farbschema });
        await seite.EvaluateAsync("""
            dunkelErzwungen => {
              if (dunkelErzwungen) {
                document.documentElement.dataset.theme = 'dark';
              } else {
                delete document.documentElement.dataset.theme;
              }
            }
            """, thema == Feldthema.Erzwungendunkel);
    }

    public async Task<Feldmessung[]> MissSichtbareFelderAsync()
    {
        await seite.EvaluateAsync("() => document.activeElement?.blur()");
        return await LiesMesswerteAsync<Feldmessung[]>("""
            selektor => sichtbareFelder(selektor).map(feld => ({
              Name: feldname(feld),
              Rand: getComputedStyle(feld).borderTopColor,
              Aussen: missRand(feld, aussenflaeche(feld)),
              Innen: missRand(feld, [...aussenflaeche(feld), flaechenfarbe(feld)]),
              IstFokussiert: feld === document.activeElement,
              IstDeaktiviert: istDeaktiviert(feld)
            }))
            """, Felder);
    }

    public Task<Ringmessung[]> MissFokusringeAsync() => MissFokusringeAsync(Felder);

    public Task<Ringmessung[]> MissFokusringeDerWahlfelderAsync() => MissFokusringeAsync(Wahlfelder);

    private async Task<Ringmessung[]> MissFokusringeAsync(string selektor)
    {
        await seite.Keyboard.PressAsync("Shift");
        return await LiesMesswerteAsync<Ringmessung[]>("""
            selektor => sichtbareFelder(selektor).filter(feld => !istDeaktiviert(feld)).map(feld => {
              feld.focus({ preventScroll: true });
              const ring = missRing(feld);
              feld.blur();
              return ring;
            })
            """, selektor);
    }

    public Task<Ringmessung> MissFokusringAsync() => LiesMesswerteAsync<Ringmessung>("() => missRing(document.activeElement)", "");

    public async Task<Ringmessung> MissRingNachTabAsync(string davor, string ziel)
    {
        await seite.Locator(davor).FocusAsync();
        await seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(seite.Locator(ziel)).ToBeFocusedAsync();
        return await LiesMesswerteAsync<Ringmessung>("() => missRing(document.activeElement)", "");
    }

    public Task<Textkontrastmessung[]> MissTextkontrastAsync(string selektor) => LiesMesswerteAsync<Textkontrastmessung[]>("""
        selektor => Array.from(document.querySelectorAll(selektor)).map(element => {
          const stil = getComputedStyle(element);
          return {
            Text: element.textContent,
            IstSichtbar: element.checkVisibility({ checkVisibilityCSS: true, checkOpacity: true }),
            Kontrast: kontrast([...aussenflaeche(element), stil.backgroundColor], [stil.color])
          };
        })
        """, selektor);

    // Misst jeden sichtbaren Textknoten der Seite (nicht deaktiviert, nicht verborgen, nicht aria-hidden, nicht nur für Screenreader) gegen die deckende
    // Fläche seiner Vorfahren (R00099 US-5: „jeder Text“, kein Stichprobenmaß).
    public Task<Knotenkontrast[]> MissAlleTextknotenAsync() => LiesMesswerteAsync<Knotenkontrast[]>("""
        () => {
          const befunde = [];
          const gang = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
          for (let knoten = gang.nextNode(); knoten; knoten = gang.nextNode()) {
            const text = knoten.textContent.replace(/\s+/g, ' ').trim();
            const element = knoten.parentElement;
            if (!text || !element) continue;
            if (element.closest('script, style, noscript, template, [hidden], [inert], [aria-hidden=true], :disabled, [aria-disabled=true]')) continue;
            if (!element.checkVisibility({ checkOpacity: true, checkVisibilityCSS: true })) continue;
            const kasten = element.getBoundingClientRect();
            if (kasten.width < 2 || kasten.height < 2) continue;
            const stil = getComputedStyle(element);
            befunde.push({
              Text: text.slice(0, 40),
              Ort: element.tagName.toLowerCase() + (element.id ? '#' + element.id : '') + (element.classList.length ? '.' + [...element.classList].join('.') : ''),
              Kontrast: kontrast([...aussenflaeche(element), stil.backgroundColor], [stil.color])
            });
          }
          return befunde;
        }
        """, "");

    // I0076 B1537: jede Farbe der Spaltenwahl — Name, Anzeigename, Farbfeld, die Regel `[data-farbe]` (Eigenschaft `--ton`) und das Token `--kd-c-<name>` — und der Kontrast des Texts
    // und der gedämpften Schrift (`--kd-text`, `--kd-muted`) gegen die Fläche, die aus Ton, `--kd-surface` und `--kd-spalte-anteil` gemischt wird.
    public Task<Farbflaechenmessung[]> MissFarbwahlAsync(string selektor) => LiesMesswerteAsync<Farbflaechenmessung[]>("""
        selektor => Array.from(document.querySelectorAll(selektor)).filter(etikett => etikett.dataset.farbe !== undefined).map(etikett => {
          const stil = getComputedStyle(etikett);
          const farbe = eigenschaft => {
            const probe = document.createElement('span');
            probe.style.color = eigenschaft;
            etikett.append(probe);
            const wert = getComputedStyle(probe).color;
            probe.remove();
            return wert;
          };
          const grund = [...aussenflaeche(etikett), stil.backgroundColor];
          return {
            Name: etikett.dataset.farbe,
            Anzeige: etikett.textContent.trim(),
            HatFarbfeld: etikett.querySelector('.se-muster') !== null,
            Ton: stil.getPropertyValue('--ton').trim(),
            Token: stil.getPropertyValue('--kd-c-' + etikett.dataset.farbe).trim(),
            KontrastText: kontrast(grund, [farbe('var(--kd-text)')]),
            KontrastGedaempft: kontrast(grund, [farbe('var(--kd-muted)')])
          };
        })
        """, selektor);

    public Task<double[]> MesseBekannteKontrasteAsync() => seite.EvaluateAsync<double[]>(ImBrowser("""
        () => {
          const elternteil = document.createElement('div');
          const transparent = document.createElement('div');
          const feld = document.createElement('input');
          elternteil.style.backgroundColor = '#fff';
          feld.style.border = '1px solid #767676';
          transparent.append(feld);
          elternteil.append(transparent);
          document.body.append(elternteil);
          try {
            const grauanweiss = missRand(feld, aussenflaeche(feld));
            elternteil.style.backgroundColor = '#000';
            feld.style.borderColor = '#fff';
            return [
              grauanweiss,
              kontrast(['oklch(0.995 0.002 250)'], ['oklch(0.76 0.014 250)']),
              missRand(feld, aussenflaeche(feld)),
              kontrast(['#fff'], ['#0008'])
            ];
          } finally {
            elternteil.remove();
          }
        }
        """));

    public Task<string[]> BoardlinienAsync() => seite.EvaluateAsync<string[]>("""
        () => ['.bahnen', '.bahn-kopf'].map(selektor => {
          const element = document.querySelector(selektor);
          if (!element?.getClientRects().length) throw new Error(`Boardlinie nicht sichtbar: ${selektor}`);
          return getComputedStyle(element).borderBottomColor;
        })
        """);

    public Task<double[]> MesseDenKartenfortschrittAsync(Guid aufgabe) => LiesMesswerteAsync<double[]>("""
        selektor => {
          const karte = document.querySelector(selektor);
          const fuellung = karte.querySelector('.fortschritt-fuellung');
          const kurzstatus = karte.querySelector('.fortschritt-kurz');
          const grundfarben = [...aussenflaeche(karte), getComputedStyle(karte).backgroundColor];
          return [
            kontrast(grundfarben, [getComputedStyle(fuellung).backgroundColor]),
            kontrast(grundfarben, [getComputedStyle(kurzstatus).color])
          ];
        }
        """, $".ka[data-aufgabe='{aufgabe:D}']");

    public Task<string> LoeseStileAufAsync(string css) => seite.EvaluateAsync<string>("""
        css => {
          const probe = document.createElement('span');
          probe.style.color = css;
          document.body.append(probe);
          try {
            return getComputedStyle(probe).color;
          } finally {
            probe.remove();
          }
        }
        """, css);

    private static string ImBrowser(string messung) => Messwerkzeug + "return (" + messung + "); })()";

    private async Task<T> LiesMesswerteAsync<T>(string messung, string selektor)
    {
        var funktion = ImBrowser(messung);
        var json = await seite.EvaluateAsync<string>($"selektor => JSON.stringify(({funktion})(selektor))", selektor);
        var ergebnis = JsonSerializer.Deserialize<T>(json);
        if (ergebnis is null)
        {
            throw new InvalidOperationException("Der Browser lieferte keine Kontrastmessung.");
        }

        return ergebnis;
    }

    private const string Messwerkzeug = """
        (() => {
          const leinwand = document.createElement('canvas');
          leinwand.width = leinwand.height = 1;
          const stift = leinwand.getContext('2d', { willReadFrequently: true, colorSpace: 'srgb' });
          const seitenfarbe = document.documentElement.appendChild(document.createElement('span'));
          seitenfarbe.style.color = 'Canvas';
          const canvasfarbe = getComputedStyle(seitenfarbe).color;
          seitenfarbe.remove();
          const seiten = ['Top', 'Right', 'Bottom', 'Left'];

          function luminanz(farben) {
            stift.clearRect(0, 0, 1, 1);
            for (const farbe of farben) {
              stift.fillStyle = farbe;
              stift.fillRect(0, 0, 1, 1);
            }
            const [r, g, b, alpha] = stift.getImageData(0, 0, 1, 1).data;
            if (alpha !== 255) throw new Error('Messfläche hat keinen deckenden Untergrund');
            return 0.2126 * linear(r) + 0.7152 * linear(g) + 0.0722 * linear(b);
          }

          function linear(kanal) {
            const wert = kanal / 255;
            if (wert <= 0.04045) return wert / 12.92;
            return ((wert + 0.055) / 1.055) ** 2.4;
          }

          function kontrast(grund, auflage) {
            return verhaeltnis(luminanz(grund), luminanz([...grund, ...auflage]));
          }

          function verhaeltnis(eins, zwei) {
            return (Math.max(eins, zwei) + 0.05) / (Math.min(eins, zwei) + 0.05);
          }

          function aussenflaeche(feld) {
            const farben = [];
            for (let vorfahr = feld.parentElement; vorfahr; vorfahr = vorfahr.parentElement) {
              farben.unshift(flaechenfarbe(vorfahr));
            }
            return [canvasfarbe, ...farben];
          }

          function flaechenfarbe(element) {
            return getComputedStyle(element).backgroundColor;
          }

          function missRand(feld, flaeche) {
            const stil = getComputedStyle(feld);
            const randgrund = aussenflaeche(feld);
            if (stil.backgroundClip === 'border-box') randgrund.push(stil.backgroundColor);
            const flaechenluminanz = luminanz(flaeche);
            return Math.min(...seiten.map(seite => {
              const sichtbar = parseFloat(stil[`border${seite}Width`]) >= 1 && stil[`border${seite}Style`] === 'solid';
              if (!sichtbar) return 1;
              const rand = stil[`border${seite}Color`];
              return verhaeltnis(flaechenluminanz, luminanz([...randgrund, rand]));
            }));
          }

          function sichtbareFelder(selektor) {
            const aktiverDialogDomElement = [...document.querySelectorAll('dialog:modal')].at(-1);
            const messbereich = aktiverDialogDomElement || document;
            return [...messbereich.querySelectorAll(selektor)].filter(feld =>
              !feld.closest('[inert]') && feld.checkVisibility({ checkOpacity: true, checkVisibilityCSS: true }));
          }

          function istDeaktiviert(feld) {
            return feld.matches(':disabled') || feld.closest('[aria-disabled=true]') !== null;
          }

          function feldname(feld) {
            const beschriftetDurch = feld.getAttribute('aria-labelledby');
            const namen = beschriftetDurch?.split(/\s+/).map(id => document.getElementById(id)?.textContent.trim()).join(' ');
            const label = Array.from(feld.labels || [], labelDomElement => labelDomElement.textContent.trim()).join(' ');
            return namen || feld.getAttribute('aria-label') || label || feld.id || feld.outerHTML.slice(0, 120);
          }

          function missRing(feld) {
            const stil = getComputedStyle(feld);
            const farbe = stil.outlineColor;
            const abstand = parseFloat(stil.outlineOffset);
            const grundfarben = aussenflaeche(feld);
            // Der Aufgaben-Dialog zeichnet einige Ringe innen; dort grenzt der Ring an die Feldfläche.
            if (abstand < 0) grundfarben.push(stil.backgroundColor);
            return {
              Name: feldname(feld),
              Kontrast: kontrast(grundfarben, [farbe]),
              Breite: parseFloat(stil.outlineWidth),
              Abstand: abstand,
              IstSichtbar: feld.matches(':focus-visible') && stil.outlineStyle === 'solid',
              Unterscheidbar: !seiten.some(seite => farbe === stil[`border${seite}Color`])
            };
          }
        """;
}

internal sealed record Knotenkontrast(string Text, string Ort, double Kontrast);

internal sealed record Farbflaechenmessung(string Name, string Anzeige, bool HatFarbfeld, string Ton, string Token, double KontrastText, double KontrastGedaempft);

internal sealed record Textkontrastmessung(string Text, bool IstSichtbar, double Kontrast);

internal enum Feldthema { Hell, Systemdunkel, Erzwungendunkel }

internal sealed record Feldmessung(string Name, string Rand, double Aussen, double Innen, bool IstFokussiert, bool IstDeaktiviert);

internal sealed record Ringmessung(string Name, double Kontrast, double Breite, double Abstand, bool IstSichtbar, bool Unterscheidbar);
