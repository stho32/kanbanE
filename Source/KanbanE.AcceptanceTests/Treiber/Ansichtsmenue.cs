using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Browser-Treiber des Ansichtsmenüs im Aufgabenfenster (R00048, Artboard D0011 #ansichten-*): kennt als einziger Rollen, Selektoren
// und den Weg, auf dem die Leseantwort weitere Ansichten nennt.
internal sealed class Ansichtsmenue(IPage seite)
{
    private ILocator Fenster => seite.Locator("#aufgabe-fenster");
    private ILocator Menue => Fenster.GetByRole(AriaRole.Tablist, new() { Name = "Ansichten", Exact = true });
    private ILocator Reiter(string titel) => Menue.GetByRole(AriaRole.Tab, new() { Name = titel, Exact = true });

    public async Task<string[]> ReiterAsync()
    {
        await Assertions.Expect(Menue).ToBeVisibleAsync();
        return (await Menue.GetByRole(AriaRole.Tab).AllTextContentsAsync()).ToArray();
    }

    // Gewählt heißt: genau dieser Reiter trägt aria-selected, genau sein Bereich ist sichtbar, Reiter und Bereich verweisen aufeinander.
    public async Task IstGewaehltAsync(string titel)
    {
        await Assertions.Expect(Reiter(titel)).ToHaveAttributeAsync("aria-selected", "true");
        Assert.That(await ZustandDesMenuesAsync(), Is.EqualTo($"{titel}|1|1|verbunden"), "gewählt, ein sichtbarer Bereich, verbunden");
    }

    private async Task<string> ZustandDesMenuesAsync() => await Fenster.EvaluateAsync<string>("""
        fenster => {
          const reiter = Array.from(fenster.querySelectorAll("[role=tab]"));
          const gewaehlt = reiter.filter(element => element.getAttribute("aria-selected") === "true");
          const bereiche = Array.from(fenster.querySelectorAll("[role=tabpanel]"));
          const sichtbar = bereiche.filter(element => element.getClientRects().length > 0);
          const verbunden = reiter.every(element => {
            const bereich = document.getElementById(element.getAttribute("aria-controls"));
            return bereich !== null && bereich.getAttribute("role") === "tabpanel" && bereich.getAttribute("aria-labelledby") === element.id;
          }) && bereiche.length === reiter.length;
          const titel = gewaehlt.map(element => element.textContent).join(",");
          const zeigtGewaehltes = sichtbar.length === 1 && gewaehlt.length === 1 && sichtbar[0].id === gewaehlt[0].getAttribute("aria-controls");
          return titel + "|" + gewaehlt.length + "|" + (zeigtGewaehltes ? 1 : 0) + "|" + (verbunden ? "verbunden" : "lose");
        }
        """);

    public Task WaehleAsync(string titel) => Reiter(titel).ClickAsync();

    public Task FokussiereAsync(string titel) => Reiter(titel).FocusAsync();

    public Task DrueckeAsync(string taste) => seite.Keyboard.PressAsync(taste);

    public async Task FokusLiegtAufAsync(string titel) => await Assertions.Expect(Reiter(titel)).ToBeFocusedAsync();

    public async Task<bool> FokusIstSichtbarAsync() => await seite.EvaluateAsync<bool>("""
        () => {
          const aktiv = document.activeElement;
          const stil = getComputedStyle(aktiv);
          return aktiv.matches(":focus-visible") && stil.outlineStyle !== "none" && parseFloat(stil.outlineWidth) >= 2;
        }
        """);

    public async Task<int> TabHalteImMenueAsync() => await Menue.EvaluateAsync<int>(
        "menue => Array.from(menue.querySelectorAll('[role=tab]')).filter(reiter => reiter.tabIndex >= 0).length");

    // Wo der Fokus liegt, ausgedrückt in der Sprache des Menüs: „Reiter:<Titel>“, „Bereich:<Titel>“ (der Bereich selbst),
    // „in:<Titel>“ (ein Element im Bereich), sonst „anderes“ bzw. „BODY“.
    public async Task<string> FokusortAsync() => await seite.EvaluateAsync<string>("""
        () => {
          const aktiv = document.activeElement;
          if (aktiv === null || aktiv === document.body) {
            return "BODY";
          }
          if (aktiv.getAttribute("role") === "tab") {
            return "Reiter:" + aktiv.textContent;
          }
          const bereich = aktiv.closest("[role=tabpanel]");
          if (bereich === null) {
            return document.getElementById("aufgabe-fenster").contains(aktiv) ? "anderes" : "draussen";
          }
          const titel = document.getElementById(bereich.getAttribute("aria-labelledby")).textContent;
          return (bereich === aktiv ? "Bereich:" : "in:") + titel;
        }
        """);

    public async Task BereichZeigtAsync(string titel, string text)
    {
        var bereich = await BereichAsync(titel);
        await Assertions.Expect(bereich).ToHaveTextAsync(text);
        await Assertions.Expect(bereich.Locator("button, [aria-busy=true], progress, [role=progressbar]")).ToHaveCountAsync(0);
    }

    // Die Einträge der Ansicht „Verlauf“ (I0113) in der gezeigten Reihenfolge: je Eintrag der sichtbare Text, Leerraum zu einem Leerzeichen zusammengefasst.
    public async Task<IReadOnlyList<string>> VerlaufszeilenAsync()
    {
        var bereich = await BereichAsync("Verlauf");
        await Assertions.Expect(bereich.Locator("li.verlauf-eintrag").First).ToBeVisibleAsync();
        var texte = await bereich.Locator("li.verlauf-eintrag").AllInnerTextsAsync();
        return texte.Select(text => System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Trim()).ToList();
    }

    // Ein Bereich mit eigenem Inhalt (Verlauf, I0113): der Text kommt vom Server, nur ein Teil davon ist hier Vertrag.
    public async Task BereichEnthaeltAsync(string titel, string text) =>
        await Assertions.Expect(await BereichAsync(titel)).ToContainTextAsync(text);

    public async Task BereichZeigtFehlerAsync(string titel)
    {
        var bereich = await BereichAsync(titel);
        await Assertions.Expect(bereich.GetByRole(AriaRole.Alert)).ToHaveTextAsync("Diese Ansicht konnte nicht angezeigt werden.");
        await Assertions.Expect(bereich.Locator("button")).ToHaveCountAsync(0);
        await Assertions.Expect(Fenster.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Diese Ansicht konnte nicht angezeigt werden." }))
            .ToHaveCountAsync(1);
    }

    private async Task<ILocator> BereichAsync(string titel)
    {
        var kennung = await Reiter(titel).GetAttributeAsync("aria-controls") ?? throw new InvalidOperationException("Reiter ohne Bereich.");
        return Fenster.Locator($"[role=tabpanel][id=\"{kennung}\"]");
    }

    // Markiert das Element des Bereichs; ist die Markierung später noch da, wurde der Bereich nicht neu gebaut.
    public async Task MarkiereDenBereichAsync(string titel) =>
        await (await BereichAsync(titel)).EvaluateAsync("bereich => { bereich.dataset.probe = 'markiert'; bereich.firstElementChild.dataset.probe = 'markiert'; }");

    public async Task<bool> BereichIstMarkiertAsync(string titel) =>
        await (await BereichAsync(titel)).EvaluateAsync<bool>("bereich => bereich.dataset.probe === 'markiert' && bereich.firstElementChild.dataset.probe === 'markiert'");

    public async Task<bool> MarkierungIstImFensterAsync() =>
        await Fenster.EvaluateAsync<bool>("fenster => fenster.querySelector('[data-probe]') !== null");

    // Test-Ansicht unter einem Namen, den der Server liefert: wirft beim Zeichnen, solange window.__ansichtWirft gesetzt ist; zählt Zeichnungen.
    public async Task MeldeZaehlendeAnsichtAnAsync(string name, string titel, bool wirftZuerst) => await seite.EvaluateAsync("""
        ([name, titel, wirftZuerst]) => {
          window.__ansichtWirft = wirftZuerst === "ja";
          window.__zeichnungen = 0;
          kanbanE.aufgabenfenster.ansicht({ name: name, titel: titel, zeige: bereich => {
            window.__zeichnungen += 1;
            if (window.__ansichtWirft) {
              throw new Error("Probe");
            }
            const text = document.createElement("p");
            text.textContent = "Probe gezeichnet";
            bereich.append(text);
          } });
        }
        """, new[] { name, titel, wirftZuerst ? "ja" : "nein" });

    public async Task LasseDieAnsichtGelingenAsync() => await seite.EvaluateAsync("() => { window.__ansichtWirft = false; }");

    public async Task<int> ZeichnungenAsync() => await seite.EvaluateAsync<int>("() => window.__zeichnungen");

    // Test-Ansicht, die den Stand zeigt, mit dem sie gezeichnet bzw. zuletzt benachrichtigt wurde: „Stand: <Beschreibung>“.
    public async Task MeldeStandAnsichtAnAsync(string name, string titel) => await seite.EvaluateAsync("""
        ([name, titel]) => {
          let text = null;
          kanbanE.aufgabenfenster.ansicht({ name: name, titel: titel,
            zeige: (bereich, aufgabe) => {
              text = document.createElement("p");
              text.textContent = "Stand: " + (aufgabe.beschreibung || "");
              bereich.append(text);
            },
            beiNeuemStand: aufgabe => { text.textContent = "Stand: " + (aufgabe.beschreibung || ""); } });
        }
        """, new[] { name, titel });

    // Test-Ansicht, die die Version zeigt, mit der sie gezeichnet bzw. zuletzt benachrichtigt wurde: „Version: <n>“.
    public async Task MeldeVersionsAnsichtAnAsync(string name, string titel) => await seite.EvaluateAsync("""
        ([name, titel]) => {
          let text = null;
          kanbanE.aufgabenfenster.ansicht({ name: name, titel: titel,
            zeige: (bereich, aufgabe) => {
              text = document.createElement("p");
              text.textContent = "Version: " + aufgabe.version;
              bereich.append(text);
            },
            beiNeuemStand: aufgabe => { text.textContent = "Version: " + aufgabe.version; } });
        }
        """, new[] { name, titel });

    public async Task MeldeLeereAnsichtAnAsync(string name, string titel) => await seite.EvaluateAsync("""
        ([name, titel]) => kanbanE.aufgabenfenster.ansicht({ name: name, titel: titel, zeige: bereich => { bereich.textContent = titel; } })
        """, new[] { name, titel });

    // Die Leseantwort nennt zusätzlich diese Ansichten (in dieser Reihenfolge vor „verlauf“); alles andere bleibt die echte Antwort.
    // Im Browser statt über route.FetchAsync: der Abruf des Treibers kennt die lokale Zertifizierungsstelle der Testinstanz nicht.
    public async Task ErgaenzeDieAnsichtenDerAntwortAsync(params string[] namen) => await seite.EvaluateAsync("""
        namen => {
          const abrufen = window.fetch;
          window.fetch = async (...teile) => {
            const antwort = await abrufen(...teile);
            const pfad = new URL(typeof teile[0] === "string" ? teile[0] : teile[0].url, location.href).pathname;
            if (!/^\/api\/aufgaben\/[0-9a-f-]{36}$/.test(pfad) || antwort.status !== 200) {
              return antwort;
            }
            const inhalt = await antwort.json();
            inhalt.ansichten.splice(inhalt.ansichten.indexOf("verlauf"), 0, ...namen);
            return new Response(JSON.stringify(inhalt), { status: 200, headers: antwort.headers });
          };
        }
        """, namen);

    public async Task<string> AngeboteneAnsichtenAsync(string ansichtenAlsJson, params string[] angemeldet) => await seite.EvaluateAsync<string>("""
        ([ansichtenAlsJson, angemeldet]) => {
          const angemeldeteAnsichten = new Map(angemeldet.map(name => [name, { name: name, titel: "T-" + name }]));
          const angeboten = kanbanE.aufgabenfenster.bestimmeAngeboteneAnsichten(JSON.parse(ansichtenAlsJson), angemeldeteAnsichten);
          return angeboten.map(ansicht => ansicht.name + ":" + ansicht.titel).join(",");
        }
        """, new object[] { ansichtenAlsJson, angemeldet });

    // Wandert mit Tab zum Link mit diesem Text, dann mit Umschalt+Tab zurück zum Spaltenknopf des Abschnitts „Felder“ (Tastatur, wie ein Mensch).
    public async Task TabbeZumLinkUndZurueckZumSpaltenknopfAsync(string linktext)
    {
        await FokussiereAsync("Inhalt");
        await ErreicheMitTasteAsync("Tab", "a", linktext);
        await ErreicheMitTasteAsync("Shift+Tab", ".felder-gruppe[data-feld=spalte] button", null);
    }

    private async Task ErreicheMitTasteAsync(string taste, string selektor, string? text)
    {
        var besucht = new List<string>();
        for (var versuch = 0; versuch < 60; versuch++)
        {
            await seite.Keyboard.PressAsync(taste);
            var erreicht = await seite.EvaluateAsync<bool>("""
                ([selektor, text]) => document.activeElement.matches(selektor) && (text === null || document.activeElement.textContent.startsWith(text))
                """, new object?[] { selektor, text });
            if (erreicht)
            {
                return;
            }

            besucht.Add(await seite.EvaluateAsync<string>("() => document.activeElement.tagName + ':' + document.activeElement.textContent.slice(0, 20)"));
        }

        Assert.Fail($"{taste} erreichte {selektor} {text} nicht; besucht: {string.Join(" | ", besucht)}");
    }

    // Liegt das Element mit Fokus samt Fokusring (Außenkante) vollständig unterhalb des haftenden Bands und im Sichtbereich des Fensters, und trifft
    // sein Mittelpunkt es (nichts davor)? Ausgabe „frei“ oder die Abstände in Pixeln.
    public async Task<string> FokusLiegtFreiVomBandAsync() => await seite.EvaluateAsync<string>("""
        () => {
          const aktiv = document.activeElement;
          const rolle = aktiv.closest(".aufgabe-rolle");
          const band = rolle.querySelector(".ansichten-band");
          const rect = aktiv.getBoundingClientRect();
          const rolleRect = rolle.getBoundingClientRect();
          const stil = getComputedStyle(aktiv);
          const ring = parseFloat(stil.outlineOffset) + parseFloat(stil.outlineWidth);
          const abstandZumBand = rect.top - ring - band.getBoundingClientRect().bottom;
          const abstandUnten = rolleRect.bottom - (rect.bottom + ring);
          const treffer = document.elementFromPoint(rect.left + rect.width / 2, rect.top + rect.height / 2);
          const getroffen = treffer === aktiv || aktiv.contains(treffer);
          if (abstandZumBand >= -0.5 && abstandUnten >= -0.5 && getroffen) {
            return "frei";
          }
          return "Abstand zum Band " + abstandZumBand.toFixed(1) + " px, unten " + abstandUnten.toFixed(1) + " px, Mittelpunkt " + (getroffen ? "trifft" : "verdeckt");
        }
        """);

    // Schmale Breite: liegt der gewählte Reiter ganz im sichtbaren Teil des Bands, scrollt das Band in sich, nicht das Fenster?
    public async Task<string> LageImBandAsync() => await Menue.EvaluateAsync<string>("""
        menue => {
          let band = menue;
          while (band !== null && getComputedStyle(band).overflowX !== "auto" && getComputedStyle(band).overflowX !== "scroll") {
            band = band.parentElement;
          }
          const gewaehlt = menue.querySelector("[role=tab][aria-selected=true]");
          const bandRect = band.getBoundingClientRect();
          const reiterRect = gewaehlt.getBoundingClientRect();
          const ganzSichtbar = reiterRect.left >= bandRect.left - 0.5 && reiterRect.right <= bandRect.right + 0.5;
          const bandScrollt = band.scrollWidth > band.clientWidth;
          const fenster = document.getElementById("aufgabe-fenster");
          const rolle = fenster.querySelector(".aufgabe-rolle");
          const fensterScrollt = fenster.scrollWidth > fenster.clientWidth + 1 || rolle.scrollWidth > rolle.clientWidth + 1
            || fenster.scrollLeft !== 0 || rolle.scrollLeft !== 0 || document.documentElement.scrollWidth > window.innerWidth;
          return (ganzSichtbar ? "ganz" : "angeschnitten") + "|" + (bandScrollt ? "band scrollt" : "band fest") + "|"
            + (fensterScrollt ? "fenster scrollt" : "fenster fest");
        }
        """);

    public async Task<double> KleinsteReiterhoeheAsync() => await Menue.EvaluateAsync<double>(
        "menue => Math.min(...Array.from(menue.querySelectorAll('[role=tab]')).map(reiter => reiter.getBoundingClientRect().height))");

    // Kontrast nach WCAG gegen die erste nicht durchsichtige Fläche dahinter: kleinster Reitertext und die Markierung des gewählten Reiters.
    public async Task<double[]> KontrasteAsync() => await Menue.EvaluateAsync<double[]>("""
        menue => {
          const kanal = wert => {
            const anteil = wert / 255;
            return anteil <= 0.03928 ? anteil / 12.92 : Math.pow((anteil + 0.055) / 1.055, 2.4);
          };
          const leinwand = document.createElement("canvas").getContext("2d", { willReadFrequently: true });
          const farbe = text => {
            leinwand.clearRect(0, 0, 1, 1);
            leinwand.fillStyle = text;
            leinwand.fillRect(0, 0, 1, 1);
            return Array.from(leinwand.getImageData(0, 0, 1, 1).data);
          };
          const helligkeit = rgb => 0.2126 * kanal(rgb[0]) + 0.7152 * kanal(rgb[1]) + 0.0722 * kanal(rgb[2]);
          const kontrast = (a, b) => {
            const hell = Math.max(helligkeit(a), helligkeit(b));
            const dunkel = Math.min(helligkeit(a), helligkeit(b));
            return (hell + 0.05) / (dunkel + 0.05);
          };
          const flaeche = element => {
            let ort = element;
            while (ort !== null) {
              const wert = farbe(getComputedStyle(ort).backgroundColor);
              if (wert[3] > 0) {
                return wert;
              }
              ort = ort.parentElement;
            }
            return [255, 255, 255];
          };
          const reiter = Array.from(menue.querySelectorAll("[role=tab]"));
          const text = Math.min(...reiter.map(element => kontrast(farbe(getComputedStyle(element).color), flaeche(element))));
          const gewaehlt = menue.querySelector("[role=tab][aria-selected=true]");
          const markierung = kontrast(farbe(getComputedStyle(gewaehlt, "::after").backgroundColor), flaeche(gewaehlt));
          return [text, markierung];
        }
        """);
}
