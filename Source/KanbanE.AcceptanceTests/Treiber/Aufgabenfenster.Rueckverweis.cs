using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

// Der Rückverweis einer ausgegliederten Aufgabe im Fenster (Artboard D0011 #teilaufgaben-ausgliedern-rueckverweis, R00088 K11; Angriffsmatrix I0229 R7).
internal sealed partial class Aufgabenfenster
{
    private ILocator Quellzeile => Fenster.Locator("#aufgabe-fenster-quelle");
    private ILocator Quelllink => Quellzeile.GetByRole(AriaRole.Link);

    public async Task ZeigtRueckverweisAsync(string nummer, string titel)
    {
        await Expect(Quellzeile).ToBeVisibleAsync();
        await Expect(Quellzeile).ToHaveTextAsync(new Regex("^Ausgegliedert aus\\s+" + Regex.Escape(nummer) + "\\s+" + Regex.Escape(titel) + "$"));
        await Expect(Quelllink).ToHaveCountAsync(1);
        await Expect(Quelllink).ToHaveAccessibleNameAsync(new Regex("^" + Regex.Escape(nummer) + "\\s+" + Regex.Escape(titel) + "$"));
    }

    public async Task ZeigtKeinenRueckverweisAsync()
    {
        await Expect(Fenster).ToHaveAttributeAsync("open", "");
        await Expect(Quellzeile).ToBeHiddenAsync();
        var sichtbarerText = await Fenster.InnerTextAsync();
        Assert.That(sichtbarerText, Does.Not.Contain("Ausgegliedert aus").And.Not.Contain("unbekannt"), "keine Zeile und kein Platzhalter");
    }

    public async Task RueckverweisZeigtAufAsync(string slug, Guid quelle) =>
        await Expect(Quelllink).ToHaveAttributeAsync("href", $"#/board/{slug}/aufgabe/{quelle}");

    public async Task RueckverweisIstReinerTextAsync()
    {
        Assert.That(await Quellzeile.Locator("img, script, iframe, style").CountAsync(), Is.Zero, "der Titel der Quelle ist Text, nie Markup");
        Assert.That(await Quellzeile.Locator("a").CountAsync(), Is.EqualTo(1), "die einzige Adresse ist der Verweis, nie eine aus dem Titel");
        Assert.That(await seite.EvaluateAsync<bool>("() => window.__x === undefined"), Is.True, "kein Skript aus dem Titel lief");
    }

    public Task WartetAufAdresseMitEndeAsync(string ende) => Expect(seite).ToHaveURLAsync(new Regex(Regex.Escape(ende) + "$"));

    public async Task FokussiereRueckverweisPerTastaturAsync()
    {
        await Quelllink.FocusAsync();
        await Expect(Quelllink).ToBeFocusedAsync();
    }

    public async Task FolgeDemRueckverweisPerTastaturAsync()
    {
        await FokussiereRueckverweisPerTastaturAsync();
        await seite.Keyboard.PressAsync("Enter");
    }

    public Task<bool> RueckverweisIstImVierEckAsync() => Quellzeile.EvaluateAsync<bool>(
        "zeile => { const r = zeile.getBoundingClientRect(); return r.width > 0 && r.right <= window.innerWidth && zeile.scrollWidth <= zeile.clientWidth + 1; }");
}
