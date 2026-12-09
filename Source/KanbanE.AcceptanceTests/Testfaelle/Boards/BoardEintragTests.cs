using System.Runtime.CompilerServices;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
public sealed class BoardEintragTests
{
    [TestCase(new[] { "Bau", "bau ", "Test" }, new[] { true, true, false })]
    [TestCase(new[] { "Ｂａｕ", "Bau", "Baum" }, new[] { true, true, false })]
    [TestCase(new[] { "  Bau\t\u00A0Team", "bau team" }, new[] { true, true })]
    [TestCase(new[] { "Bau" }, new[] { false })]
    [TestCase(new string[] { }, new bool[] { })]
    [TestCase(new string?[] { null, null, "", "  " }, new[] { false, false, false, false })]
    public async Task Wenn_Titel_in_einer_Liste_gleich_sind_dann_sind_genau_diese_Eintraege_markiert(string?[] titel, bool[] erwartet)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();
        var seite = await browser.NewPageAsync();
        await LadeBoardEintragAsync(seite);
        var eintraege = titel.Select(wert => new { titel = wert }).ToArray();

        var markierungen = await seite.EvaluateAsync<bool[]>("eintraege => kanbanE.boardEintrag.markiereGleichnamige(eintraege)", eintraege);

        Assert.That(markierungen, Is.EqualTo(erwartet));
    }

    private static async Task LadeBoardEintragAsync(IPage seite, [CallerFilePath] string dieseDatei = "")
    {
        var source = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(dieseDatei)!, "../../.."));
        var skript = Path.Combine(source, "KanbanE.Web", "wwwroot", "board-eintrag.js");
        await seite.EvaluateAsync("() => { window.kanbanE = {}; }");
        await seite.AddScriptTagAsync(new PageAddScriptTagOptions { Path = skript });
    }
}
