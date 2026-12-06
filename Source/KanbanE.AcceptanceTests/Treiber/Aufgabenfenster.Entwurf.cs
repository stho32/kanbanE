using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Aufgabenfenster
{
    private ILocator Rueckfrage => Fenster.GetByRole(AriaRole.Group, new() { Name = "Entwurf verwerfen?", Exact = true });
    private ILocator WeiterBearbeiten => Rueckfrage.GetByRole(AriaRole.Button, new() { Name = "Weiter bearbeiten", Exact = true });

    public Task TabbeZumSchliessenAsync() => TabbeZumZielAsync(Schliessen, "Aufgabenfenster schließen");

    public async Task<string[]> TabzieleAusserhalbDerAbschnitteAsync() =>
        await TabzieleAusserhalbDerAbschnitte.EvaluateAllAsync<string[]>("""
            ziele => ziele.map(ziel => ziel.getAttribute("aria-label") || ziel.textContent.trim() || ziel.id || ziel.localName)
            """);

    public Task TabbeZumZielAusserhalbDerAbschnitteAsync(int position, string name) =>
        TabbeZumZielAsync(TabzieleAusserhalbDerAbschnitte.Nth(position), name);

    private ILocator TabzieleAusserhalbDerAbschnitte => Fenster.Locator(
        ":is(button, input:not([type=hidden]), select, textarea, a[href], area[href], summary, [contenteditable=true], [tabindex])" +
        ":not(:disabled, [tabindex^='-'], [inert], [inert] *, [data-abschnitt], [data-abschnitt] *, " +
        "#aufgabe-fenster-kopfplatz, #aufgabe-fenster-kopfplatz *):visible");

    private async Task TabbeZumZielAsync(ILocator ziel, string name)
    {
        var schritte = await Fenster.Locator("*").CountAsync();
        for (var schritt = 0; schritt < schritte; schritt++)
        {
            await seite.Keyboard.PressAsync("Tab");
            var zielHatFokus = await ziel.EvaluateAsync<bool>("ziel => document.activeElement === ziel");
            if (zielHatFokus)
            {
                return;
            }
        }

        Assert.Fail($"Per Tab nicht erreichbar: {name}");
    }

    public async Task KlickeAufFlaecheOhneBedienelementAsync()
    {
        await Fenster.Locator("#aufgabe-fenster-nr").ClickAsync();
        var fokusLiegtAufDokumentOderFenster = await Fenster.EvaluateAsync<bool>(
            "fenster => document.activeElement === document.body || document.activeElement === fenster");
        Assert.That(fokusLiegtAufDokumentOderFenster, Is.True, "Klick in die Kopffläche setzt keinen Abschnittsfokus");
    }

    public Task<int> SichtbareRueckfragenAsync() => Rueckfrage.CountAsync();

    public async Task ZeigtGenauEineRueckfrageAsync()
    {
        await Assertions.Expect(Rueckfrage).ToHaveCountAsync(1);
        await Assertions.Expect(Rueckfrage).ToBeVisibleAsync();
    }

    public async Task FokusIstSichtbarAufWeiterBearbeitenAsync()
    {
        await Assertions.Expect(WeiterBearbeiten).ToBeFocusedAsync();
        var fokusIstSichtbar = await WeiterBearbeiten.EvaluateAsync<bool>("""
            ziel => {
                const rahmen = ziel.getBoundingClientRect();
                const mitte = document.elementFromPoint(rahmen.left + rahmen.width / 2, rahmen.top + rahmen.height / 2);
                return ziel.matches(":focus-visible") && getComputedStyle(ziel).outlineStyle !== "none" && ziel.contains(mitte);
            }
            """);
        Assert.That(fokusIstSichtbar, Is.True, "sichtbarer Tastaturfokus auf „Weiter bearbeiten“");
    }

    public Task<string> AbschnittDerRueckfrageAsync() =>
        Rueckfrage.EvaluateAsync<string>("frage => frage.closest('[data-abschnitt]').dataset.abschnitt");

    public Task VerwirfBestaetigtenEntwurfAsync() =>
        Rueckfrage.GetByRole(AriaRole.Button, new() { Name = "Entwurf verwerfen", Exact = true }).ClickAsync();

    public Task BearbeiteEntwurfWeiterAsync() => WeiterBearbeiten.ClickAsync();

    public Task<ZurueckgehalteneAntwort> HalteAntwortAufSpeichernZurueckAsync() => HalteDieNaechsteAntwortZurueckAsync("PATCH");
}
