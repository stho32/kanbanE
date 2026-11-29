using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class BoardwechselImBrowser(IPage seite)
{
    private ILocator Umschalter => seite.Locator("#board-umschalter");
    private ILocator Popover => seite.Locator("#board-popover");
    private ILocator Suche => Popover.GetByRole(AriaRole.Combobox, new() { Name = "Board suchen" });

    public async Task OeffneAsync()
    {
        await Umschalter.ClickAsync();
        await Assertions.Expect(Suche).ToBeFocusedAsync();
    }

    public async Task SucheAsync(string text) => await Suche.FillAsync(text);

    public async Task ZeigtBoardsAsync(params string[] titel) =>
        await Assertions.Expect(Popover.GetByRole(AriaRole.Option)).ToHaveTextAsync(titel);

    public async Task ZeigtHinweisAsync(string text) =>
        await Assertions.Expect(Popover.GetByRole(AriaRole.Status)).ToHaveTextAsync(text);

    public async Task WaehleZweitenTrefferAsync()
    {
        await Suche.PressAsync("ArrowDown");
        await Suche.PressAsync("Enter");
    }
}
