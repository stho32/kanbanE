using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Einrichten · Spalten (R00117 F0081, Artboard D0008 #spalten): Treiber der Seite — Selektoren stehen nur hier.
internal sealed partial class Anmeldeseite
{
    private ILocator Spaltenseite => _seite.Locator("#spalten");
    private ILocator Spaltenzeilen => _seite.Locator("#spalten-liste > li");
    private ILocator SpaltenNachweis => _seite.Locator("#spalten-ansage");

    public async Task OeffneSpaltenUeberEinrichtenAsync()
    {
        await OeffneAllgemeinUeberEinrichtenAsync();
        await _seite.Locator("#allgemein-navigation").GetByRole(AriaRole.Link, new() { Name = "Spalten", Exact = true }).ClickAsync();
        await Assertions.Expect(_seite.Locator("#spalten-inhalt")).ToBeVisibleAsync();
    }

    public async Task OeffneSpaltenPerAdresseAsync(string slug)
    {
        await _seite.EvaluateAsync($"() => {{ window.location.hash = '#/board/{slug}/spalten'; }}");
    }

    public async Task GehtZumBoardAsync(string slug)
    {
        await _seite.EvaluateAsync($"() => {{ window.location.hash = '#/board/{slug}'; }}");
        await Assertions.Expect(_seite.Locator("#board-bereich")).ToHaveAttributeAsync("data-zustand", "board");
    }

    public async Task SiehtDieSpaltenAsync(params (string Name, string Karten, bool Abschluss)[] erwartet)
    {
        await Assertions.Expect(Spaltenzeilen).ToHaveCountAsync(erwartet.Length);
        await Assertions.Expect(Spaltenzeilen.Locator(".spalten-daten b")).ToHaveTextAsync(erwartet.Select(spalte => spalte.Name).ToArray());
        for (var index = 0; index < erwartet.Length; index++)
        {
            var zeile = Spaltenzeilen.Nth(index);
            await Assertions.Expect(zeile.Locator(".spalten-daten .hin")).ToHaveTextAsync(erwartet[index].Karten);
            await Assertions.Expect(zeile.Locator(".spalten-abschluss")).ToHaveCountAsync(erwartet[index].Abschluss ? 1 : 0);
            await Assertions.Expect(zeile.Locator(".spalten-position")).ToHaveTextAsync((index + 1).ToString("00", System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    public async Task HatKeinenZugangZuSpaltenAsync()
    {
        var einrichten = await ZeigeEinrichtenAsync(false);
        await einrichten.ClickAsync();
        await Assertions.Expect(_seite.Locator("#allgemein-navigation").GetByRole(AriaRole.Link, new() { Name = "Spalten", Exact = true })).ToHaveCountAsync(0);
    }

    public async Task SiehtKeinRechtMitWegZurueckAsync()
    {
        await Assertions.Expect(_seite.Locator("#spalten-ueberschrift")).ToHaveTextAsync("Kein Recht");
        await Assertions.Expect(_seite.Locator("#spalten-ueberschrift")).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator("#spalten-sperrtext")).ToHaveTextAsync("Du darfst die Spalten dieses Boards nicht einrichten.");
        await Assertions.Expect(_seite.Locator("#spalten-zum-board")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#spalten-inhalt")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator("#spalten-liste > li")).ToHaveCountAsync(0);
    }

    public ILocator SpaltenPfeil(string name, string aktion) =>
        Spaltenzeilen.Filter(new() { Has = _seite.Locator(".spalten-daten b", new() { HasTextRegex = new Regex("^" + Regex.Escape(name) + "$") }) })
            .Locator($"[data-aktion='{aktion}']");

    public async Task OrdnePerTastaturNachUntenAsync(string name)
    {
        var pfeil = SpaltenPfeil(name, "runter");
        await pfeil.FocusAsync();
        await pfeil.PressAsync("Alt+ArrowDown");
    }

    public async Task DannHoertManUndSiehtDieNeueStelleAsync(string ansage, string name, string aktion)
    {
        await Assertions.Expect(SpaltenNachweis).ToHaveTextAsync(ansage);
        await Assertions.Expect(SpaltenPfeil(name, aktion)).ToBeFocusedAsync();
    }

    public async Task WirdWegenAbschlusswechselVorherGewarntAsync(string name, string hinweis)
    {
        var pfeil = SpaltenPfeil(name, "hoch");
        await pfeil.ClickAsync();
        await Assertions.Expect(_seite.Locator("#spalten-ordnungshinweis")).ToHaveTextAsync(hinweis);
        await Assertions.Expect(_seite.Locator("#spalten-ordnung-senden")).ToBeVisibleAsync();
    }

    public async Task BrichtDieOrdnungAbAsync()
    {
        await _seite.Locator("#spalten-ordnung-abbrechen").ClickAsync();
        await Assertions.Expect(_seite.Locator("#spalten-ordnung")).ToBeHiddenAsync();
    }

    public async Task OeffneAllgemeinUeberEinrichtenOhneRechtAsync()
    {
        var einrichten = _seite.GetByRole(AriaRole.Link, new() { Name = "Einrichten", Exact = true });
        await Assertions.Expect(einrichten).ToHaveCountAsync(0);
    }

    public int Ordnungsanfragen => ApiAnfragen.Count(anfrage => Regex.IsMatch(anfrage, "^PUT /api/boards/[^/]+/spalten/\\d+/stelle$"));

    public async Task LegeSpalteAnAsync(string name, string? stelle = null)
    {
        await _seite.Locator("#spalten-hinzufuegen").ClickAsync();
        await Assertions.Expect(_seite.Locator("#spalten-name")).ToBeFocusedAsync();
        await _seite.Locator("#spalten-name").FillAsync(name);
        if (stelle is not null)
        {
            await _seite.Locator("#spalten-stelle").SelectOptionAsync(new SelectOptionValue { Label = stelle });
        }

        await _seite.Locator("#spalten-senden").ClickAsync();
    }

    public async Task BenenneSpalteUmAsync(string alt, string neu)
    {
        var knopf = SpaltenPfeil(alt, "umbenennen");
        await knopf.ClickAsync();
        await Assertions.Expect(_seite.Locator("#spalten-formulartitel")).ToHaveTextAsync($"„{alt}“ umbenennen");
        await _seite.Locator("#spalten-name").FillAsync(neu);
        await _seite.Locator("#spalten-senden").ClickAsync();
    }

    public async Task SiehtAmNamensfeldAsync(string meldung)
    {
        await Assertions.Expect(_seite.Locator("#spalten-name-fehler")).ToHaveTextAsync(meldung);
        await Assertions.Expect(_seite.Locator("#spalten-name")).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator("#spalten-name")).ToHaveAttributeAsync("aria-invalid", "true");
    }

    public async Task DasNamensfeldBehaeltAsync(string wert) => await Assertions.Expect(_seite.Locator("#spalten-name")).ToHaveValueAsync(wert);

    public async Task SiehtAmFormularAsync(string meldung)
    {
        await Assertions.Expect(_seite.Locator("#spalten-formularfehler")).ToHaveTextAsync(meldung);
        await Assertions.Expect(_seite.Locator("#spalten-formularfehler")).ToBeFocusedAsync();
    }

    public async Task LegeSpalteMitDoppelklickAnAsync(string name)
    {
        await _seite.Locator("#spalten-hinzufuegen").ClickAsync();
        await _seite.Locator("#spalten-name").FillAsync(name);
        await _seite.Locator("#spalten-senden").DblClickAsync();
    }

    public int Anlegeanfragen => ApiAnfragen.Count(anfrage => Regex.IsMatch(anfrage, "^POST /api/boards/[^/]+/spalten$"));

    public Task BrichtDasFormularAbAsync() => _seite.Locator("#spalten-name").PressAsync("Escape");

    public async Task SiehtDasFormularNichtMehrAsync() => await Assertions.Expect(_seite.Locator("#spalten-formular")).ToBeHiddenAsync();

    public async Task EntfernenFragtZurueckAsync(string name, string folge)
    {
        await SpaltenPfeil(name, "entfernen").ClickAsync();
        var dialog = _seite.Locator("#spalten-entfernen-dialog");
        await Assertions.Expect(dialog).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#spalten-entfernen-titel")).ToHaveTextAsync($"„{name}“ entfernen?");
        await Assertions.Expect(_seite.Locator("#spalten-entfernen-folge")).ToHaveTextAsync(folge);
        await Assertions.Expect(_seite.Locator("#spalten-entfernen-abbrechen")).ToBeFocusedAsync();
    }

    public async Task BrichtDieRueckfrageAbAsync()
    {
        await _seite.Locator("#spalten-entfernen-abbrechen").ClickAsync();
        await Assertions.Expect(_seite.Locator("#spalten-entfernen-dialog")).ToBeHiddenAsync();
    }

    public async Task FokusLiegtAufZeileAsync(string name) =>
        await Assertions.Expect(Spaltenzeilen.Filter(new() { Has = _seite.Locator(".spalten-daten b", new() { HasTextRegex = new Regex("^" + Regex.Escape(name) + "$") }) }))
            .ToBeFocusedAsync();

    public async Task BestaetigtDasEntfernenAsync() => await _seite.Locator("#spalten-entfernen-senden").ClickAsync();

    public async Task SiehtAnDerZeileAsync(string name, string meldung)
    {
        var zeile = Spaltenzeilen.Filter(new() { Has = _seite.Locator(".spalten-daten b", new() { HasTextRegex = new Regex("^" + Regex.Escape(name) + "$") }) });
        await Assertions.Expect(zeile.Locator("[role=alert]")).ToHaveTextAsync(meldung);
        await Assertions.Expect(zeile.Locator("[role=alert]")).ToBeFocusedAsync();
    }

    public int Entfernenanfragen => ApiAnfragen.Count(anfrage => Regex.IsMatch(anfrage, "^DELETE /api/boards/[^/]+/spalten/\\d+$"));

    public async Task NenntDenNamenNurAlsTextAsync(string name)
    {
        await Assertions.Expect(Spaltenzeilen.Locator(".spalten-daten b").First).ToHaveTextAsync(name);
        Assert.That(await _seite.EvaluateAsync<int>("() => document.querySelectorAll('#spalten img, #spalten svg, #bahnen img').length"), Is.Zero);
        Assert.That(await _seite.EvaluateAsync<bool>("() => window.__x === undefined"), Is.True);
    }

    public async Task PruefeKeinSkriptUndKeinMarkupAufDemBoardAsync()
    {
        Assert.That(await _seite.EvaluateAsync<int>("() => document.querySelectorAll('#bahnen img, #bahnen script').length"), Is.Zero);
        Assert.That(await _seite.EvaluateAsync<bool>("() => window.__x === undefined"), Is.True);
    }

    public async Task SpaltenseiteLiestKeineBreiterAlsDasFensterAsync(int mindestgroesse)
    {
        var breiter = await _seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");
        Assert.That(breiter, Is.False, "kein waagrechtes Scrollen");
        var zuKlein = await _seite.EvaluateAsync<string[]>("""
            (grenze) => Array.from(document.querySelectorAll('#spalten button, #spalten input, #spalten select'))
                .filter(e => e.offsetParent !== null)
                .map(e => { const r = e.getBoundingClientRect(); return (r.width < grenze || r.height < grenze) ? e.textContent.trim() + ' ' + Math.round(r.width) + 'x' + Math.round(r.height) : ''; })
                .filter(t => t !== '')
            """, mindestgroesse);
        Assert.That(zuKlein, Is.Empty, $"Ziele mindestens {mindestgroesse} px");
    }

    // I0076 R00149 F0121: die Einstellungen je Spalte (Artboard D0008 #spalten-einstellungen).
    private ILocator Einstellungen(string spalte) =>
        Spaltenzeilen.Filter(new() { Has = _seite.Locator(".spalten-daten b", new() { HasTextRegex = new Regex("^" + Regex.Escape(spalte) + "$") }) }).Locator(".se-felder");

    public ILocator WipFeld(string spalte) => Einstellungen(spalte).Locator("[data-aktion='wipGrenze']");

    public ILocator NotizFeld(string spalte) => Einstellungen(spalte).Locator("[data-aktion='notiz']");

    public ILocator EigentuemerFeld(string spalte) => Einstellungen(spalte).Locator("select[data-aktion='eigentuemer']");

    public ILocator TrennerSchalter(string spalte) => Einstellungen(spalte).Locator("input[data-aktion='datumstrenner']");

    public ILocator FarbwahlOeffner(string spalte) => Einstellungen(spalte).Locator("summary");

    public ILocator Farboption(string spalte, string name) => Einstellungen(spalte).GetByLabel(name, new() { Exact = true });

    public ILocator Feldmeldungen(string spalte) => Einstellungen(spalte).Locator(".fehler");

    public async Task WaehleFarbeAsync(string spalte, string name)
    {
        await FarbwahlOeffner(spalte).ClickAsync();
        await Farboption(spalte, name).CheckAsync();
    }

    public async Task PruefeKeinMarkupAusEinstellungenAsync()
    {
        Assert.That(await _seite.EvaluateAsync<int>("() => document.querySelectorAll('#spalten-liste img, #spalten-liste script').length"), Is.Zero);
        Assert.That(await _seite.EvaluateAsync<bool>("() => window.__x === undefined"), Is.True);
    }
}
