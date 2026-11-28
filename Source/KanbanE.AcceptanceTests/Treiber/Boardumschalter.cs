using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Boardumschalter(IPage seite)
{
    private const string Pfad = "**/api/boards";
    private ILocator Umschalter => seite.Locator("#board-umschalter");
    private ILocator Titel => seite.Locator("#board-titel");
    private ILocator Meldung => seite.Locator("#board-fehler");
    private ILocator Anlegen => seite.Locator("#board-absenden");

    public Task ZeigtAktuellAsync(string titel) => Assertions.Expect(Umschalter).ToHaveTextAsync(titel);

    public async Task ZeigtAngelegtAsync(string titel)
    {
        await Assertions.Expect(Umschalter).ToBeFocusedAsync();
        await Assertions.Expect(Umschalter).ToHaveAccessibleNameAsync($"Board-Umschalter: {titel}");
        await Assertions.Expect(seite.Locator("#board-ansage")).ToHaveTextAsync($"Board „{titel}“ angelegt.");
        await Assertions.Expect(Titel).ToBeHiddenAsync();
    }

    public async Task OeffneAnlegenAsync(string titel)
    {
        await Umschalter.ClickAsync(new() { Timeout = 3000 });
        var boardAnlegen = seite.GetByRole(AriaRole.Button, new() { Name = "Board anlegen", Exact = true });
        await Assertions.Expect(boardAnlegen).ToBeFocusedAsync();
        await boardAnlegen.ClickAsync();
        await Assertions.Expect(Titel).ToBeFocusedAsync();
        await Assertions.Expect(seite.GetByRole(AriaRole.Dialog, new() { Name = "Board anlegen" })).ToBeVisibleAsync();
        await Titel.FillAsync(titel);
    }

    public Task SendeAsync() => Titel.PressAsync("Enter");

    public async Task AdresseIstAsync(string slug)
    {
        await Assertions.Expect(seite).ToHaveURLAsync(new System.Text.RegularExpressions.Regex($"#/board/{slug}$"));
    }

    public async Task ZeigtFehlerAsync(string text, string titel, bool fokusImFeld)
    {
        await Assertions.Expect(Meldung).ToHaveTextAsync(text);
        await Assertions.Expect(Meldung).ToBeVisibleAsync();
        await Assertions.Expect(Titel).ToHaveValueAsync(titel);
        await Assertions.Expect(Anlegen).ToBeEnabledAsync();
        if (fokusImFeld)
        {
            await Assertions.Expect(Titel).ToBeFocusedAsync();
            return;
        }

        await Assertions.Expect(Meldung).ToBeFocusedAsync();
    }

    public async Task BrichAbAsync(bool mitEscape)
    {
        if (mitEscape)
        {
            await seite.Keyboard.PressAsync("Escape");
        }
        else
        {
            await seite.GetByRole(AriaRole.Button, new() { Name = "Abbrechen" }).ClickAsync();
        }

        await Assertions.Expect(Titel).ToBeHiddenAsync();
        await Assertions.Expect(Umschalter).ToBeFocusedAsync();
    }

    public async Task PruefeTabfolgeAsync()
    {
        await seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(Anlegen).ToBeFocusedAsync();
        await seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(seite.GetByRole(AriaRole.Button, new() { Name = "Abbrechen" })).ToBeFocusedAsync();
        await seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(seite.Locator("#kontoknopf")).ToBeFocusedAsync();
        await Assertions.Expect(Titel).ToBeHiddenAsync();
    }

    public Task SetzeSchmalenViewportAsync() => seite.SetViewportSizeAsync(320, 800);

    public Task<bool> MeldungPasstInViewportAsync() => Meldung.EvaluateAsync<bool>("""
        element => {
            const wurzel = document.documentElement;
            const text = document.createRange();
            text.selectNodeContents(element);
            return wurzel.clientWidth === 320 && wurzel.scrollWidth === wurzel.clientWidth &&
                [...text.getClientRects()].every(rect => rect.left >= 0 && rect.right <= 320);
        }
        """);

    public Task AntworteMitAblehnungAsync() => seite.RouteAsync(Pfad,
        route => route.FulfillAsync(new() { Status = 415, Json = new { fehler = "anfrage.kein-json" } }));

    public Task UnterbrichNetzAsync() => seite.RouteAsync(Pfad, route => route.AbortAsync("connectionfailed"));

    public async Task PruefeFristUndEinmaligesSendenAsync()
    {
        var ersteAnfrage = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var antworte = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var anfragen = 0;
        var beginn = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        await seite.Clock.InstallAsync(new() { TimeDate = beginn });
        await seite.RouteAsync(Pfad, async route =>
        {
            Interlocked.Increment(ref anfragen);
            ersteAnfrage.TrySetResult();
            await antworte.Task;
            await route.FulfillAsync(new() { Status = 201, Json = new { slug = "verspaetet", titel = "Verspätet" } });
        });
        try
        {
            await seite.Clock.PauseAtAsync(beginn.AddMinutes(1));
            await SendeAsync();
            await ersteAnfrage.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await SendeAsync();
            var region = seite.Locator("#board-ansage");
            await Assertions.Expect(region).ToHaveTextAsync("Board wird angelegt …");
            await Assertions.Expect(seite.Locator("#board-anlegen")).ToHaveAttributeAsync("aria-busy", "true");
            await Assertions.Expect(Anlegen).ToBeDisabledAsync();
            await Assertions.Expect(Anlegen).ToHaveTextAsync("Wird angelegt …");
            await Assertions.Expect(seite.GetByRole(AriaRole.Button, new() { Name = "Abbrechen" })).ToBeDisabledAsync();
            await Assertions.Expect(Titel).ToHaveAttributeAsync("readonly", "");
            await seite.Clock.RunForAsync(14999);
            await Assertions.Expect(Anlegen).ToBeDisabledAsync();
            await seite.Clock.RunForAsync(1);
            await Assertions.Expect(Anlegen).ToBeEnabledAsync();
            await Assertions.Expect(region).ToHaveTextAsync("");
            Assert.That(Volatile.Read(ref anfragen), Is.EqualTo(1));
        }
        finally
        {
            antworte.TrySetResult();
            await seite.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.Wait });
            await seite.Clock.ResumeAsync();
        }
    }

    public Task HebeAbfangenAufAsync() => seite.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.Wait });
}
