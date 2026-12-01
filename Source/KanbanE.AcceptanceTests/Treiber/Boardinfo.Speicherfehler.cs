using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Boardinfo
{
    private ILocator Schreibmeldung => Bereich.Locator("#info-schreibmeldung");
    private ILocator Kopien => Bereich.GetByRole(AriaRole.Group, new() { NameRegex = new("^Dein Entwurf \\(Kopie( \\d+)?\\)$") });

    public async Task SpeichereMitAbweisungAsync(int status, string rumpf)
    {
        await WeiseSpeichernAbAsync(status, rumpf, SpeichereAsync,
            () => Assertions.Expect(Schreibmeldung).ToBeVisibleAsync());
    }

    public Task ZeigtDenLivehinweisAsync() => Assertions.Expect(Bereich.Locator("#info-live-hinweis")).ToBeVisibleAsync();

    public Task SetzeFensterAsync(int breite, int hoehe) => seite.SetViewportSizeAsync(breite, hoehe);

    // Sichtbar heißt: im Fenster und im sichtbaren Ausschnitt des Editors, ohne dass der Benutzer zurückscrollen muss.
    public async Task ZeigtDieSchreibmeldungOhneRueckscrollenAsync()
    {
        var lage = await seite.EvaluateAsync<double[]>("""
            () => {
                const meldung = document.getElementById('info-schreibmeldung').getBoundingClientRect();
                const editor = document.getElementById('info-editor').getBoundingClientRect();
                return [meldung.top, meldung.bottom, editor.top, editor.bottom, window.innerHeight];
            }
            """);
        Assert.That(lage[0], Is.GreaterThanOrEqualTo(0).And.GreaterThanOrEqualTo(lage[2] - 1), "Meldung beginnt im Ausschnitt");
        Assert.That(lage[1], Is.LessThanOrEqualTo(lage[4] + 1).And.LessThanOrEqualTo(lage[3] + 1), "Meldung endet im Ausschnitt");
    }

    // Die erste Taste nach einer Abweisung darf nie eine Aktion treffen, die fremden Text ersetzt.
    public async Task DerErsteTabFuehrtNichtZumUeberschreibenAsync()
    {
        await seite.Keyboard.PressAsync("Tab");
        var name = await seite.EvaluateAsync<string>("() => document.activeElement.textContent.trim() + '|' + document.activeElement.id");
        Assert.That(name, Does.Not.Contain("Meine Fassung speichern"));
        Assert.That(name, Does.Not.Contain("info-meine-fassung"));
    }

    public async Task ZweiKonfliktentwuerfeBleibenBeideKopierbarAsync(string ersterEntwurf, string zweiterEntwurf, string neuerText)
    {
        await BeginneEntwurfAsync(ersterEntwurf);
        await SpeichereMitKonfliktAsync();
        await Bereich.GetByRole(AriaRole.Button, new() { Name = "Neuen Text laden", Exact = true }).ClickAsync();
        await Assertions.Expect(Feld).ToHaveValueAsync(neuerText);
        await Assertions.Expect(Kopien).ToHaveCountAsync(1);
        await Feld.FillAsync(zweiterEntwurf);
        await SpeichereMitKonfliktAsync();
        await Bereich.GetByRole(AriaRole.Button, new() { Name = "Neuen Text laden", Exact = true }).ClickAsync();
        await Assertions.Expect(Kopien).ToHaveCountAsync(2);
        await Assertions.Expect(Kopien.Nth(0)).ToContainTextAsync(ersterEntwurf);
        await Assertions.Expect(Kopien.Nth(1)).ToContainTextAsync(zweiterEntwurf);
        await Assertions.Expect(Feld).ToHaveValueAsync(neuerText);

        await Kopien.Nth(0).GetByRole(AriaRole.Button, new() { Name = "Kopie verwerfen", Exact = true }).ClickAsync();
        await Assertions.Expect(Kopien).ToHaveCountAsync(1);
        await Assertions.Expect(Kopien.First).ToContainTextAsync(zweiterEntwurf);
        await Assertions.Expect(Kopien.First).Not.ToContainTextAsync(ersterEntwurf);
        await Kopien.First.GetByRole(AriaRole.Button, new() { Name = "Kopie verwerfen", Exact = true }).ClickAsync();
        await Assertions.Expect(Kopien).ToHaveCountAsync(0);
    }
}
