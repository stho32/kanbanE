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
        await OeffneAusOffenemUmschalterAsync();
    }

    public async Task OeffneAusOffenemUmschalterAsync()
    {
        await Assertions.Expect(EinstiegImUmschalter).ToBeVisibleAsync();
        await EinstiegImUmschalter.ClickAsync();
    }

    public async Task OeffneMitTastaturAsync(int breite)
    {
        await seite.SetViewportSizeAsync(breite, 740);
        await Umschalter.PressAsync("Enter");
        var anlegen = seite.GetByRole(AriaRole.Button, new() { Name = "Board anlegen", Exact = true });
        await Assertions.Expect(seite.GetByRole(AriaRole.Combobox, new() { Name = "Board suchen" })).ToBeFocusedAsync();
        await seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(anlegen).ToBeFocusedAsync();
        await seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(EinstiegImUmschalter).ToBeFocusedAsync();
        await seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Titel).ToBeFocusedAsync();
    }

    public async Task PruefeTabkreisUndBreiteAsync()
    {
        var abbrechen = Dialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen", Exact = true });
        var senden = Dialog.GetByRole(AriaRole.Button, new() { Name = "Duplizieren", Exact = true });
        await seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(abbrechen).ToBeFocusedAsync();
        await seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(senden).ToBeFocusedAsync();
        await seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(Titel).ToBeFocusedAsync();
        await seite.Keyboard.PressAsync("Shift+Tab");
        await Assertions.Expect(senden).ToBeFocusedAsync();
        await seite.Keyboard.PressAsync("Tab");
        var passt = await Dialog.EvaluateAsync<bool>("dialog => dialog.scrollWidth <= dialog.clientWidth && dialog.getBoundingClientRect().width <= window.innerWidth");
        Assert.That(passt, Is.True, "Der Dialog passt waagerecht in den Viewport.");
    }

    public async Task ZeigtVorlageNurAlsTextAsync(string vorlage)
    {
        await Assertions.Expect(Dialog.Locator("#board-kopie-vorlage")).ToHaveTextAsync(vorlage);
        await Assertions.Expect(Dialog.Locator("img")).ToHaveCountAsync(0);
    }

    public async Task ZeigtKopieNurAlsTextAsync(string titel)
    {
        var ueberschrift = seite.Locator("#boardsicht-titel");
        await Assertions.Expect(ueberschrift).ToHaveTextAsync(titel);
        await Assertions.Expect(ueberschrift.Locator("img")).ToHaveCountAsync(0);
        Assert.That(await seite.EvaluateAsync<bool>("() => typeof window.__x === 'undefined'"), Is.True);
    }

    public Task AendereTitelAsync(string titel) => Titel.FillAsync(titel);

    public async Task OeffneInAllgemeinAsync()
    {
        await seite.Locator("#hauptnavigation button:visible").ClickAsync();
        await seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einrichten, Kürzel g dann e" }).ClickAsync();
        await OeffneVonAllgemeinAusAsync();
    }

    public Task OeffneVonAllgemeinAusAsync() => EinstiegInAllgemein.ClickAsync();

    public async Task WarteBeimOeffnenAufDenStromAsync(Func<Task> oeffne)
    {
        var antwort = seite.WaitForResponseAsync(antwort => antwort.Status == 200 &&
            new Uri(antwort.Url).AbsolutePath == "/api/ereignisse");
        await oeffne();
        await antwort;
    }


    public async Task SchlaegtMarkiertenTitelVorAsync(string vorschlag)
    {
        await Assertions.Expect(Titel).ToBeFocusedAsync();
        await Assertions.Expect(Titel).ToHaveValueAsync(vorschlag);
        var auswahl = await Titel.EvaluateAsync<string>("feld => feld.value.slice(feld.selectionStart, feld.selectionEnd)");
        Assert.That(auswahl, Is.EqualTo(vorschlag));
        await Assertions.Expect(Dialog.GetByText("Wird übernommen", new() { Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(Dialog.GetByText("Wird nicht übernommen", new() { Exact = true })).ToBeVisibleAsync();
        var listen = Dialog.GetByRole(AriaRole.List);
        await Assertions.Expect(listen).ToHaveCountAsync(2);
        await Assertions.Expect(listen.Nth(0).GetByRole(AriaRole.Listitem)).ToHaveTextAsync([
            "Aktive Spalten", "Info-Text", "Vorgabe „Transkripte erfassen“"]);
        await Assertions.Expect(listen.Nth(1).GetByRole(AriaRole.Listitem)).ToHaveTextAsync([
            "Aufgaben", "Rechte anderer", "Verlauf", "Zuordnung zum Nummernkreis der Vorlage"]);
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

        await seite.Keyboard.PressAsync("Escape");
        await Assertions.Expect(seite.Locator("#board-popover")).ToBeHiddenAsync();
    }

    public async Task SchliesseInAllgemeinZweimalOhnePostUndBestaetigeDanachAsync()
    {
        var postAnzahl = 0;
        await seite.RouteAsync("**/api/boards/*/kopien", async route =>
        {
            Interlocked.Increment(ref postAnzahl);
            await route.ContinueAsync();
        });
        await SchliesseMitEscapeAsync(inAllgemein: true);
        await OeffneVonAllgemeinAusAsync();
        var abbrechen = Dialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen", Exact = true });
        await abbrechen.ClickAsync();
        await Assertions.Expect(Dialog).ToBeHiddenAsync();
        await Assertions.Expect(EinstiegInAllgemein).ToBeFocusedAsync();
        await seite.EvaluateAsync("async () => { await fetch('/api/instanz'); }");
        Assert.That(Volatile.Read(ref postAnzahl), Is.Zero);
        await OeffneVonAllgemeinAusAsync();
        await SendeVorschlagAsync();
        await Assertions.Expect(seite.Locator("#boardsicht-titel")).ToHaveTextAsync("Vorlage Projekt (Kopie)");
        Assert.That(Volatile.Read(ref postAnzahl), Is.EqualTo(1));
    }

    public async Task SchliesstNachRechteverlustZumUmschalterAsync(bool inAllgemein)
    {
        var zeile = "#board-duplizieren";
        if (inAllgemein)
        {
            zeile = "#allgemein-duplizierzeile";
        }

        await Assertions.Expect(seite.Locator(zeile + "[hidden]")).ToHaveCountAsync(1);
        await seite.Keyboard.PressAsync("Escape");
        await Assertions.Expect(Dialog).ToBeHiddenAsync();
        await Assertions.Expect(Umschalter).ToBeFocusedAsync();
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

    public async Task SendeEinmalUndSchliesseWaehrendDerAnfrageAsync(bool ueberSchliessen)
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
            if (ueberSchliessen)
            {
                await Dialog.GetByRole(AriaRole.Button, new() { Name = "Schließen", Exact = true }).ClickAsync();
                await Assertions.Expect(Dialog).ToBeHiddenAsync();
                await Assertions.Expect(EinstiegImUmschalter).ToBeFocusedAsync();
            }
            else
            {
                await SchliesseMitEscapeAsync(inAllgemein: false);
            }
        }
        finally
        {
            frei.TrySetResult();
        }

        await Assertions.Expect(seite.Locator("#boardsicht-titel")).ToHaveTextAsync("Vorlage Projekt (Kopie)");
        await seite.EvaluateAsync("async () => { await fetch('/api/instanz'); }");
        Assert.That(Volatile.Read(ref versuche), Is.EqualTo(1));
    }

    public async Task ZeigtZentraleAbweisungAsync(int status, string code, string meldung)
    {
        await seite.RouteAsync("**/api/boards/*/kopien", route => AntworteAsync(route, status, code));
        await OeffneImUmschalterAsync();
        await SendeVorschlagAsync();
        await Assertions.Expect(Dialog).ToBeHiddenAsync();
        await Assertions.Expect(seite.GetByText(meldung, new() { Exact = true })).ToBeVisibleAsync();
    }

    public async Task VersucheNurVonHandNochEinmalAsync(bool netz)
    {
        var versuche = 0;
        await seite.RouteAsync("**/api/boards/*/kopien", route =>
        {
            if (Interlocked.Increment(ref versuche) > 1) return route.ContinueAsync();
            if (netz) return route.AbortAsync("connectionfailed");
            return AntworteAsync(route, 502, "");
        });
        await OeffneImUmschalterAsync();
        await SendeVorschlagAsync();
        var erneut = Dialog.GetByRole(AriaRole.Button, new() { Name = "Erneut versuchen", Exact = true });
        await Assertions.Expect(erneut).ToBeFocusedAsync();
        await seite.EvaluateAsync("async () => { await fetch('/api/instanz'); }");
        Assert.That(Volatile.Read(ref versuche), Is.EqualTo(1), "Kein automatischer weiterer POST");
        await erneut.ClickAsync();
        await Assertions.Expect(seite.Locator("#boardsicht-titel")).ToHaveTextAsync("Vorlage Projekt (Kopie)");
        Assert.That(Volatile.Read(ref versuche), Is.EqualTo(2));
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
