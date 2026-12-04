using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Sendemaske
{
    internal async Task PruefeErneutVersuchenAsync(string absenden)
    {
        var aufgabe = Wege.Single(weg => weg.Name == "Neue Aufgabe");
        await BereiteMaskeVorAsync(aufgabe, _ => throw new InvalidOperationException("Neue Aufgabe braucht keine Vorbereitung über die API"));
        var erneut = seite.Locator("#aufgabe-erneut");
        await PruefeAnfrageAsync(aufgabe, Klick, 500);
        await Expect(erneut).ToBeFocusedAsync();
        await PruefeAnfrageAsync(aufgabe with { Knopf = "#aufgabe-erneut", Feld = "#aufgabe-erneut" }, absenden, 500);
        await Expect(erneut).ToBeFocusedAsync();
    }

    internal async Task PruefeKlassenbedienungAsync()
    {
        await seite.EvaluateAsync("() => location.hash = '/instanz/klassen'");
        await KlickeAsync("#klasse-neu");
        await FuelleAsync("#klasse-schluessel", "probe");
        await FuelleAsync("#klasse-bezeichnung", "Probe");
        await seite.Locator("#klasse-farben [value=green]").CheckAsync();
        var weg = Wege.Single(weg => weg.Name == "Klasse anlegen");
        await PruefeAnfrageAsync(weg, Klick, 500, () => PruefeKlassennebenbedienungAsync(weg));
    }

    private async Task PruefeKlassennebenbedienungAsync(Weg weg)
    {
        var gruen = seite.Locator("#klasse-farben [value=green]");
        await KlickeTrotzSperreAsync("#klasse-farben [value=lime]");
        Assert.That(await gruen.IsCheckedAsync(), Is.True, "Klick lässt Grün gewählt");
        var knopf = seite.Locator(weg.Knopf);
        await gruen.PressAsync("ArrowRight");
        Assert.That(await gruen.IsCheckedAsync(), Is.True, "Pfeiltaste lässt Grün gewählt");
        await knopf.FocusAsync();
        await KlickeTrotzSperreAsync("#klasse-formulardialog [data-klasse-abbrechen]");
        await Expect(seite.Locator(weg.Dialog)).ToBeVisibleAsync(new() { Timeout = 150 });
        await PruefeGesperrtesAussehenAsync(knopf);
    }

    private static async Task PruefeGesperrtesAussehenAsync(ILocator knopf)
    {
        var stile = await knopf.EvaluateAsync<string[][]>("""
            knopf => {
              const lies = element => {
                const stil = getComputedStyle(element);
                return [stil.backgroundColor, stil.color, stil.cursor];
              };
              const vergleich = knopf.cloneNode(true);
              vergleich.removeAttribute('id');
              vergleich.removeAttribute('aria-disabled');
              knopf.after(vergleich);
              const frei = lies(vergleich);
              vergleich.disabled = true;
              const nativGesperrt = lies(vergleich);
              vergleich.remove();
              return [lies(knopf), nativGesperrt, frei];
            }
            """);
        Assert.That(stile[0], Is.EqualTo(stile[1]));
        Assert.That(stile[0], Is.Not.EqualTo(stile[2]));
    }

    internal async Task PruefeKuerzelwechselAsync(bool benutzerverwaltung)
    {
        var wegPruefen = Wege.Single(weg => weg.Name == "Kürzel prüfen");
        var wegWechseln = Wege.Single(weg => weg.Name == "Kürzel wechseln");
        var aktion = await OeffneKuerzelAsync(benutzerverwaltung);
        var alt = "pk";
        var absenden = Klick;
        if (benutzerverwaltung)
        {
            alt = "jb";
            absenden = Enter;
        }
        await PruefeAnfrageAsync(wegPruefen with { Pfad = $"/api/personen/{alt}/kuerzel-folgen" }, absenden, null,
            () => PruefeKuerzelnebenbedienungAsync(false));
        await Expect(seite.Locator("#kuerzel-folgen-titel")).ToBeFocusedAsync();
        await seite.Locator("#kuerzel-bestaetigen").CheckAsync();
        await PruefeAnfrageAsync(wegWechseln with { Pfad = $"/api/personen/{alt}/kuerzel" }, Klick, null,
            () => PruefeKuerzelnebenbedienungAsync(true));
        await Expect(seite.Locator("#kuerzel-dialog")).ToBeHiddenAsync();
        if (benutzerverwaltung)
        {
            aktion = Benutzeraktion("pko");
        }
        await Expect(aktion).ToBeFocusedAsync();
    }

    private async Task PruefeKuerzelnebenbedienungAsync(bool bestaetigt)
    {
        var status = "Folgen werden geprüft …";
        if (bestaetigt)
        {
            status = "Kürzel wird geändert …";
            await KlickeTrotzSperreAsync("#kuerzel-bestaetigen");
            Assert.That(await seite.Locator("#kuerzel-bestaetigen").IsCheckedAsync(), Is.True);
        }
        await Expect(seite.Locator("#kuerzel-status")).ToHaveTextAsync(status, new() { Timeout = 150 });
        await KlickeTrotzSperreAsync("#kuerzel-abbrechen");
        await seite.Keyboard.PressAsync("Escape");
        await Expect(seite.Locator("#kuerzel-dialog")).ToBeVisibleAsync(new() { Timeout = 150 });
    }

    private async Task<ILocator> OeffneKuerzelAsync(bool benutzerverwaltung)
    {
        var aktion = new Kuerzeldialog(seite).Zeilenaktion("Prüfagent");
        if (benutzerverwaltung)
        {
            await seite.EvaluateAsync("() => location.hash = '/instanz/benutzer'");
            aktion = Benutzeraktion("jb");
        }
        else
        {
            await seite.EvaluateAsync("() => location.hash = '/personen'");
        }
        await aktion.ClickAsync(new() { Timeout = 6000 });
        await FuelleAsync("#kuerzel-neu", "pko");
        return aktion;
    }

    private ILocator Benutzeraktion(string kuerzel) => seite.Locator($"#benutzer-zeilen [data-kuerzel={kuerzel}] [data-aktion=kuerzel]");

    internal async Task PruefeKeyErfolgAsync()
    {
        await seite.EvaluateAsync("() => location.hash = '/konto/keys'");
        await OeffneEinzelmaskeAsync("API-Key anlegen");
        var weg = Wege.Single(weg => weg.Name == "API-Key anlegen");
        await PruefeAnfrageAsync(weg, Enter, null);
        await Expect(seite.Locator("#keys-klartext-hinweis")).ToBeFocusedAsync();
        await Expect(seite.Locator("#keys-klartext-name")).ToHaveTextAsync("Laptop");
    }
}
