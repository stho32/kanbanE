using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Benutzermaske
{
    public async Task PruefeFokusBisZurKuerzelabweisungAsync(bool mitEnter)
    {
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await seite.RouteAsync("**/api/benutzer", async route =>
        {
            await freigabe.Task.WaitAsync(TimeSpan.FromSeconds(15));
            await route.ContinueAsync();
        });
        var ausloeser = Anlegeknopf;
        if (mitEnter)
        {
            ausloeser = Feld("name");
        }

        var kuerzelabweisung = seite.WaitForResponseAsync(antwort => antwort.Request.Method == "POST"
            && new Uri(antwort.Url).AbsolutePath == "/api/benutzer", new() { Timeout = 8000 });
        try
        {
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

                await Expect(Sendestatus).ToBeVisibleAsync();
                await Expect(Sendestatus).ToHaveTextAsync("Wird angelegt …");
                await Expect(Anlegeknopf).ToHaveAttributeAsync("aria-disabled", "true");
                await Expect(ausloeser).ToBeFocusedAsync();
                await DrueckeAsync("Enter");
                if (!mitEnter)
                {
                    await DruckeTrotzSperreAsync(Anlegeknopf);
                }

                await Expect(ausloeser).ToBeFocusedAsync();
                freigabe.SetResult();
                Assert.That((await kuerzelabweisung).Status, Is.EqualTo((int)System.Net.HttpStatusCode.Conflict));
                await Expect(Feldfehler("kuerzel")).ToBeVisibleAsync();
                await Expect(Feld("kuerzel")).ToBeFocusedAsync();
            });
            Assert.That(anfragen, Has.Count.EqualTo(1));
        }
        finally
        {
            freigabe.TrySetResult();
        }
    }
}
