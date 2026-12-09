using System.Text.Json;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Boardkopiedialog(IPage seite)
{
    private ILocator Dialog => seite.GetByRole(AriaRole.Dialog, new() { Name = "Board duplizieren", Exact = true });
    private ILocator Titel => Dialog.GetByLabel("Titel", new() { Exact = true });
    private ILocator Meldung => Dialog.GetByRole(AriaRole.Alert);
    private ILocator Umschalter => seite.Locator("#board-umschalter");
    private ILocator EinstiegImUmschalter => seite.GetByRole(AriaRole.Button, new() { Name = "Duplizieren …", Exact = true });
    private ILocator EinstiegInAllgemein => seite.GetByRole(AriaRole.Button, new() { Name = "Board duplizieren …", Exact = true });

    public async Task OeffneImUmschalterAsync()
    {
        await Umschalter.ClickAsync();
        await Assertions.Expect(EinstiegImUmschalter).ToBeVisibleAsync();
        await EinstiegImUmschalter.ClickAsync();
    }

    public async Task OeffneInAllgemeinAsync()
    {
        await seite.Locator("#board-einrichten-link").ClickAsync();
        await EinstiegInAllgemein.ClickAsync();
    }

    public async Task SchlaegtMarkiertenTitelVorAsync(string vorschlag)
    {
        await Assertions.Expect(Titel).ToBeFocusedAsync();
        await Assertions.Expect(Titel).ToHaveValueAsync(vorschlag);
        var auswahl = await Titel.EvaluateAsync<string>("feld => feld.value.slice(feld.selectionStart, feld.selectionEnd)");
        Assert.That(auswahl, Is.EqualTo(vorschlag));
        await Assertions.Expect(Dialog.GetByText("Wird übernommen", new() { Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(Dialog.GetByText("Wird nicht übernommen", new() { Exact = true })).ToBeVisibleAsync();
    }

    public async Task ZeigeMoeglichkeitImUmschalterAsync(bool darfDuplizieren)
    {
        await Umschalter.ClickAsync();
        await Assertions.Expect(seite.GetByRole(AriaRole.Button, new() { Name = "Board anlegen", Exact = true })).ToBeVisibleAsync();
        if (darfDuplizieren)
        {
            await Assertions.Expect(EinstiegImUmschalter).ToBeVisibleAsync();
        }
        else
        {
            await Assertions.Expect(EinstiegImUmschalter).ToHaveCountAsync(0);
        }
    }

    public async Task PruefeFehlerAsync(int status, string code, string text, bool amFeld, bool sperrt, bool erneut)
    {
        const string eingabe = "Entwurf bleibt erhalten";
        await seite.RouteAsync("**/api/boards/*/kopien", route => AntworteAsync(route, status, code));
        await OeffneImUmschalterAsync();
        await Titel.FillAsync(eingabe);
        await SendeVorschlagAsync();
        await Assertions.Expect(Meldung).ToHaveTextAsync(text);
        await Assertions.Expect(Titel).ToHaveValueAsync(eingabe);
        var wiederholen = Dialog.GetByRole(AriaRole.Button, new() { Name = "Erneut versuchen", Exact = true });
        var anzahl = 0;
        if (erneut)
        {
            anzahl = 1;
        }
        await Assertions.Expect(wiederholen).ToHaveCountAsync(anzahl);
        if (amFeld)
        {
            await Assertions.Expect(Titel).ToBeFocusedAsync();
            await Assertions.Expect(Titel).ToHaveAttributeAsync("aria-invalid", "true");
        }

        if (sperrt)
        {
            await Assertions.Expect(Titel).ToHaveAttributeAsync("readonly", "");
            await Assertions.Expect(Meldung).ToBeFocusedAsync();
        }

        await SchliesseMitEscapeAsync(inAllgemein: false);
        await seite.Keyboard.PressAsync("Escape");
        await seite.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.Wait });
    }

    private static Task AntworteAsync(IRoute route, int status, string code)
    {
        if (status == 0)
        {
            return route.AbortAsync("connectionfailed");
        }

        return route.FulfillAsync(new() { Status = status, ContentType = "application/json",
            Body = JsonSerializer.Serialize(new { fehler = code, slug = "belegt" }) });
    }

    public async Task SendeEinmalUndSchliesseWaehrendDerAnfrageAsync()
    {
        var angekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var versuche = 0;
        await seite.RouteAsync("**/api/boards/*/kopien", async route =>
        {
            Interlocked.Increment(ref versuche);
            angekommen.TrySetResult();
            await frei.Task;
            await route.ContinueAsync();
        });
        try
        {
            var senden = Dialog.GetByRole(AriaRole.Button, new() { Name = "Duplizieren", Exact = true });
            await senden.DblClickAsync();
            await angekommen.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var status = Dialog.GetByRole(AriaRole.Status);
            await Assertions.Expect(status).ToContainTextAsync("Board wird dupliziert …");
            await Assertions.Expect(status).ToContainTextAsync("Die Anfrage läuft nach dem Schließen weiter.");
            await Assertions.Expect(senden).ToHaveAttributeAsync("aria-disabled", "true");
            await Titel.PressAsync("Enter");
            await SchliesseMitEscapeAsync(inAllgemein: false);
        }
        finally
        {
            frei.TrySetResult();
        }

        await Assertions.Expect(seite.Locator("#boardsicht-titel")).ToHaveTextAsync("Vorlage Projekt (Kopie)");
        Assert.That(Volatile.Read(ref versuche), Is.EqualTo(1));
    }

    public Task SendeVorschlagAsync() => Titel.PressAsync("Enter");

    public async Task MeldetBelegteAdresseAsync(string adresse, string eingabe)
    {
        await Assertions.Expect(Meldung).ToHaveTextAsync($"Es gibt schon ein Board unter der Adresse {adresse}. Wähle einen anderen Titel.");
        await Assertions.Expect(Titel).ToHaveValueAsync(eingabe);
        await Assertions.Expect(Titel).ToBeFocusedAsync();
        await Assertions.Expect(Titel).ToHaveAttributeAsync("aria-invalid", "true");
    }

    public async Task SchliesseMitEscapeAsync(bool inAllgemein)
    {
        await seite.Keyboard.PressAsync("Escape");
        await Assertions.Expect(Dialog).ToBeHiddenAsync();
        var ausloeser = EinstiegImUmschalter;
        if (inAllgemein)
        {
            ausloeser = EinstiegInAllgemein;
        }

        await Assertions.Expect(ausloeser).ToBeFocusedAsync();
    }
}
