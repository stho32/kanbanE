namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    internal Ablageansicht Ablage => new(_seite);

    internal Task<string> SeitentextAsync() => _seite.Locator("body").InnerTextAsync();
}
