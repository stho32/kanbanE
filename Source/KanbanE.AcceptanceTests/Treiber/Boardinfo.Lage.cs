using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Boardinfo
{
    private ILocator Griff => seite.Locator("#info-griff");
    private ILocator Rahmen => seite.Locator("#info-rahmen");

    public async Task WaehleLageAsync(string name)
    {
        await Bereich.GetByRole(AriaRole.Button, new() { Name = "Lage", Exact = true }).ClickAsync();
        await Bereich.GetByRole(AriaRole.Menuitemradio, new() { Name = name, Exact = true }).ClickAsync();
    }

    // Ist-Zustand gemessen: Lage am Rahmen, Maß des Bereichs in Pixeln (Breite seitlich, Höhe oben/unten) und der Wert am Griff.
    public async Task ZeigtLageAsync(string lage, int pixel)
    {
        await Assertions.Expect(Rahmen).ToHaveAttributeAsync("data-lage", lage);
        await Assertions.Expect(Griff).ToHaveAttributeAsync("aria-valuenow", pixel.ToString());
        var seitlich = lage is "links" or "rechts";
        var gemessen = await seite.EvaluateAsync<double>(
            "seitlich => document.getElementById('info-bereich').getBoundingClientRect()[seitlich ? 'width' : 'height']", seitlich);
        Assert.That(gemessen, Is.EqualTo(pixel).Within(2), $"gemessene {(seitlich ? "Breite" : "Höhe")} bei Lage {lage}");
    }

    public async Task ZiehtDenGriffUmAsync(int dx, int dy)
    {
        var box = (await Griff.BoundingBoxAsync())!;
        var x = box.X + box.Width / 2;
        var y = box.Y + box.Height / 2;
        await seite.Mouse.MoveAsync(x, y);
        await seite.Mouse.DownAsync();
        await seite.Mouse.MoveAsync(x + dx / 2, y + dy / 2);
        await seite.Mouse.MoveAsync(x + dx, y + dy);
        await seite.Mouse.UpAsync();
    }

    public async Task DruecktAmGriffAsync(string taste)
    {
        await Griff.FocusAsync();
        await Griff.PressAsync(taste);
    }

    public Task<int> HoechstgroesseAmGriffAsync() =>
        seite.EvaluateAsync<int>("() => Number(document.getElementById('info-griff').getAttribute('aria-valuemax'))");

    public async Task<(int Breite, int Hoehe)> FenstergroesseAsync()
    {
        var werte = await seite.EvaluateAsync<int[]>("() => [window.innerWidth, window.innerHeight]");
        return (werte[0], werte[1]);
    }

    public Task KlicktGroesserAsync() => Bereich.GetByRole(AriaRole.Button, new() { Name = "Info-Bereich größer", Exact = true }).ClickAsync();

    public Task KlicktKleinerAsync() => Bereich.GetByRole(AriaRole.Button, new() { Name = "Info-Bereich kleiner", Exact = true }).ClickAsync();

    public Task MerkeLageAsync(string slug, string json) =>
        seite.EvaluateAsync("([schluessel, wert]) => window.localStorage.setItem(schluessel, wert)", new[] { "kanbanE.info." + slug, json });

    public async Task WechseltZumBoardAsync(string slug, string titel)
    {
        await seite.EvaluateAsync("slug => { window.location.hash = '#/board/' + slug; }", slug);
        await Assertions.Expect(seite).ToHaveTitleAsync(new System.Text.RegularExpressions.Regex(titel));
    }

    public Task BleibtAusgeblendetOhneBereichAsync() => Assertions.Expect(Bereich).ToBeHiddenAsync();

    // Kopfaktionen und Seitenrand: nichts ragt aus Fenster oder Bereich hinaus, die Seite scrollt nicht seitwärts.
    public async Task ZeigtKopfaktionenVollstaendigAsync()
    {
        var bereich = await Bereich.BoundingBoxAsync();
        var fenster = await FenstergroesseAsync();
        var seitenbreiten = await seite.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
        Assert.That(seitenbreiten[0], Is.LessThanOrEqualTo(seitenbreiten[1]), "kein Seitenüberlauf");
        foreach (var name in new[] { "Lage", "Info-Bereich ausblenden", "Info-Bereich kleiner", "Info-Bereich größer" })
        {
            var knopf = (await Bereich.GetByRole(AriaRole.Button, new() { Name = name, Exact = true }).BoundingBoxAsync())!;
            Assert.That(knopf.X, Is.GreaterThanOrEqualTo(bereich!.X - 1), name + " links im Bereich");
            Assert.That(knopf.X + knopf.Width, Is.LessThanOrEqualTo(bereich.X + bereich.Width + 1), name + " rechts im Bereich");
            Assert.That(knopf.X + knopf.Width, Is.LessThanOrEqualTo(fenster.Breite + 1), name + " im Fenster");
        }
    }
}
