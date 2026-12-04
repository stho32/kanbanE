using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Benutzermaske
{
    public async Task PruefeFokusBisZurKuerzelabweisungAsync(bool mitEnter)
    {
        await VerzoegereAnlegenAsync(1500);
        var ausloeser = Anlegeknopf;
        if (mitEnter)
        {
            ausloeser = Feld("name");
        }

        var kuerzelabweisung = seite.WaitForResponseAsync(antwort => antwort.Request.Method == "POST"
            && new Uri(antwort.Url).AbsolutePath == "/api/benutzer", new() { Timeout = 8000 });
        var anfragen = await SammleGesendeteKoerperAsync(async () =>
        {
            if (mitEnter)
            {
                await ausloeser.PressAsync("Enter");
            }
            else
            {
                await KlickeAnlegenAsync();
            }

            var messung = System.Diagnostics.Stopwatch.StartNew();
            await Task.Delay(100);
            Assert.That(await ausloeser.EvaluateAsync<string>("e => document.activeElement.id || document.activeElement.tagName"),
                Is.EqualTo(await ausloeser.GetAttributeAsync("id")), "Fokus nach 100 ms");
            await Expect(Anlegeknopf).ToHaveAttributeAsync("aria-disabled", "true", new() { Timeout = 150 });
            await Expect(Sendestatus).ToHaveTextAsync("Benutzer wird angelegt …");
            await WarteBisAsync(messung, 300);
            await DrueckeAsync("Enter");
            if (!mitEnter)
            {
                await DruckeTrotzSperreAsync(Anlegeknopf);
            }

            await WarteBisAsync(messung, 1200);
            await Expect(ausloeser).ToBeFocusedAsync(new() { Timeout = 150 });
            Assert.That((await kuerzelabweisung).Status, Is.EqualTo((int)System.Net.HttpStatusCode.Conflict));
            await Expect(Feldfehler("kuerzel")).ToBeVisibleAsync();
            await Expect(Feld("kuerzel")).ToBeFocusedAsync();
        });
        Assert.That(anfragen, Has.Count.EqualTo(1));
    }

    private static Task WarteBisAsync(System.Diagnostics.Stopwatch messung, int millisekunden) =>
        Task.Delay(Math.Max(0, millisekunden - (int)messung.ElapsedMilliseconds));
}
