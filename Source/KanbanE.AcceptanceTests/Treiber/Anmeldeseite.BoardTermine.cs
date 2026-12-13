using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Einrichten · Termine (R00129 F0094, Artboard D0008 #termine): Treiber der Seite — Selektoren stehen nur hier.
internal sealed partial class Anmeldeseite
{
    private ILocator Terminzeilen => _seite.Locator("#bt-liste > li");

    public async Task OeffneTermineUeberDieAdresseAsync(string slug)
    {
        await _seite.EvaluateAsync($"() => {{ window.location.hash = '#/board/{slug}/termine'; }}");
        await Assertions.Expect(_seite.Locator("#bt-inhalt")).ToBeVisibleAsync();
    }

    public async Task OeffneTermineUeberDieAdresseOhneRechtAsync(string slug) =>
        await _seite.EvaluateAsync($"() => {{ window.location.hash = '#/board/{slug}/termine'; }}");

    public async Task SiehtKeinRechtFuerDieTermineAsync()
    {
        await Assertions.Expect(_seite.Locator("#bt-ueberschrift")).ToHaveTextAsync("Kein Recht");
        await Assertions.Expect(_seite.Locator("#bt-sperrtext")).ToHaveTextAsync("Du hast kein Recht, die Termine dieses Boards einzurichten.");
        await Assertions.Expect(_seite.Locator("#bt-zum-board")).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator("#bt-inhalt")).ToBeHiddenAsync();
        await Assertions.Expect(Terminzeilen).ToHaveCountAsync(0);
    }

    // Name, Datum (TT.MM.JJJJ) und der Zusatz „Vergangen“ je Zeile in der Folge der Liste.
    public async Task SiehtDieTermineAsync(params (string Name, string Datum, bool Vergangen)[] erwartet)
    {
        await Assertions.Expect(Terminzeilen).ToHaveCountAsync(erwartet.Length);
        await Assertions.Expect(Terminzeilen.Locator("[data-bt-name]")).ToHaveTextAsync(erwartet.Select(termin => termin.Name).ToArray());
        await Assertions.Expect(Terminzeilen.Locator("time")).ToHaveTextAsync(erwartet.Select(termin => termin.Datum).ToArray());
        await Assertions.Expect(Terminzeilen.Locator(".bt-vergangen")).ToHaveCountAsync(erwartet.Count(termin => termin.Vergangen));
        await Assertions.Expect(_seite.Locator("#bt-anzahl")).ToHaveTextAsync($"({erwartet.Length})");
    }

    public async Task SiehtDenLeerzustandAsync() => await Assertions.Expect(_seite.Locator("#bt-leer")).ToHaveTextAsync("Noch keine Termine.");

    public async Task OeffnetDasFormularZumAnlegenAsync()
    {
        await _seite.Locator("#bt-anlegen").ClickAsync();
        await Assertions.Expect(_seite.Locator("#bt-formulartitel")).ToHaveTextAsync("Termin anlegen");
        await Assertions.Expect(_seite.Locator("#bt-name")).ToBeFocusedAsync();
    }

    public async Task FuelltDasTerminformularAsync(string name, string datum, string farbe, string linie, string staerke)
    {
        await _seite.Locator("#bt-name").FillAsync(name);
        await _seite.Locator("#bt-datum").FillAsync(datum);
        await _seite.Locator($"#bt-formular input[name='bt-farbe'][value='{farbe}']").CheckAsync();
        await _seite.Locator($"#bt-formular input[name='bt-linie'][value='{linie}']").CheckAsync();
        await _seite.Locator($"#bt-formular input[name='bt-staerke'][value='{staerke}']").CheckAsync();
    }

    public async Task SendetDasTerminformularAsync() => await _seite.Locator("#bt-senden").ClickAsync();

    public async Task SiehtDieLinienprobeAsync(string art, string breite)
    {
        var vorschau = _seite.Locator("#bt-vorschau");
        await Assertions.Expect(vorschau).ToHaveCSSAsync("border-top-style", art);
        await Assertions.Expect(vorschau).ToHaveCSSAsync("border-top-width", breite);
    }

    public async Task SiehtDenFeldfehlerAsync(string feld, string text)
    {
        await Assertions.Expect(_seite.Locator($"#bt-{feld}-fehler")).ToHaveTextAsync(text);
        await Assertions.Expect(_seite.Locator($"#bt-{feld}")).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator($"#bt-{feld}")).ToHaveAttributeAsync("aria-invalid", "true");
    }

    public async Task KlicktAendernAsync(string name) => await ZeileVon(name).Locator("[data-aktion='aendern']").ClickAsync();

    public async Task KlicktEntfernenAsync(string name) => await ZeileVon(name).Locator("[data-aktion='entfernen']").ClickAsync();

    public async Task SiehtDieEntfernenRueckfrageAsync(string name, string datum)
    {
        await Assertions.Expect(_seite.Locator("#bt-rueckfrage")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#bt-rueckfrage-titel")).ToHaveTextAsync($"Termin „{name}“ vom {datum} entfernen?");
        await Assertions.Expect(_seite.Locator("#bt-rueckfrage-abbrechen")).ToBeFocusedAsync();
    }

    public async Task BrichtDieEntfernenRueckfrageAbAsync(string name)
    {
        await _seite.Locator("#bt-rueckfrage-abbrechen").ClickAsync();
        await Assertions.Expect(_seite.Locator("#bt-rueckfrage")).ToBeHiddenAsync();
        await Assertions.Expect(ZeileVon(name).Locator("[data-aktion='entfernen']")).ToBeFocusedAsync();
    }

    public async Task BestaetigtDasEntfernenDesTerminsAsync() => await _seite.Locator("#bt-rueckfrage-senden").ClickAsync();

    public async Task SiehtDenVeraltetHinweisMitNeuemStandAsync()
    {
        await Assertions.Expect(_seite.Locator("#bt-formularfehler")).ToContainTextAsync("Der Termin wurde inzwischen geändert.");
        await Assertions.Expect(_seite.Locator("#bt-neuer-stand-laden")).ToBeFocusedAsync();
    }

    public async Task LaedtDenNeuenStandAsync(string datumImFormular)
    {
        await _seite.Locator("#bt-neuer-stand-laden").ClickAsync();
        await Assertions.Expect(_seite.Locator("#bt-datum")).ToHaveValueAsync(datumImFormular);
    }

    public async Task SiehtDieSeiteInDerBreiteAsync() =>
        Assert.That(await _seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= document.documentElement.clientWidth"), Is.True, "kein Überlauf nach rechts");

    public async Task SiehtKeinEingefuegtesElementAusDemNamenAsync() =>
        Assert.That(await _seite.EvaluateAsync<int>("() => document.querySelectorAll('#bt-liste b, #bt-liste img').length"), Is.Zero);

    private ILocator ZeileVon(string name) => Terminzeilen.Filter(new() { Has = _seite.Locator("[data-bt-name]", new() { HasTextString = name }) });
}
