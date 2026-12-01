using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    public Task WarteAufBoardtitelFuerLizenzprobeAsync(string titel) =>
        Assertions.Expect(_seite.GetByRole(AriaRole.Heading, new() { Name = titel, Exact = true })).ToBeVisibleAsync();

    public async Task OeffneLizenzenPerTastaturAsync()
    {
        var link = _seite.GetByRole(AriaRole.Contentinfo).GetByRole(AriaRole.Link, new() { Name = "Lizenzen" });
        await Assertions.Expect(link).ToBeVisibleAsync();
        await TabuliereZumLizenzverweisAsync(link);
        var antwort = new TaskCompletionSource<IResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var adresse = $"{_adresse}/LIZENZEN.md";
        void MerkeLizenzantwort(object? _, IResponse empfangen)
        {
            if (empfangen.Url == adresse)
            {
                antwort.TrySetResult(empfangen);
            }
        }

        _kontext.Response += MerkeLizenzantwort;
        try
        {
            var tab = await _seite.RunAndWaitForPopupAsync(() => _seite.Keyboard.PressAsync("Enter"));
            await tab.WaitForLoadStateAsync();
            Assert.That(tab.Url, Is.EqualTo(adresse));
            Assert.That((await antwort.Task.WaitAsync(TimeSpan.FromSeconds(5))).Status, Is.EqualTo(200));
            Assert.That(await tab.Locator("body").InnerTextAsync(),
                Does.Contain("Oberfläche").And.Contain("MIT License").And.Contain("SIL Open Font License"));
            await tab.CloseAsync();
        }
        finally
        {
            _kontext.Response -= MerkeLizenzantwort;
        }
    }

    private async Task TabuliereZumLizenzverweisAsync(ILocator link)
    {
        var anzahlElemente = await _seite.Locator("a, button, input, select, textarea, summary, [tabindex]").CountAsync();
        for (var schritt = 0; schritt <= anzahlElemente; schritt++)
        {
            await _seite.Keyboard.PressAsync("Tab");
            var linkHatFokus = await link.EvaluateAsync<bool>("el => el === document.activeElement");
            if (linkHatFokus)
            {
                return;
            }
        }

        Assert.Fail("Der Lizenzverweis ist nicht per Tab erreichbar.");
    }
}
