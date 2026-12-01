using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Signalansicht(IPage seite)
{
    private ILocator Liste => seite.Locator("#signale-liste");
    private ILocator Formular => seite.GetByRole(AriaRole.Dialog, new() { Name = "Signal anlegen" });

    public async Task OeffneUeberKontoAsync()
    {
        await WaehleKontoeintragAsync();
        await Expect(Liste).ToBeVisibleAsync();
    }

    private async Task WaehleKontoeintragAsync()
    {
        await seite.Locator("#kontoknopf").ClickAsync();
        await seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einstellungen der Instanz" })
            .ClickAsync(new() { Timeout = 4000 });
    }

    public async Task PruefeKeinenZugangAsync()
    {
        await seite.Locator("#kontoknopf").ClickAsync();
        await Expect(seite.GetByRole(AriaRole.Menuitem, new() { Name = "Passwort ändern" })).ToBeVisibleAsync();
        await Expect(seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einstellungen der Instanz" })).ToHaveCountAsync(0);
        await seite.EvaluateAsync("() => location.hash = '#/instanz/signale'");
        await Expect(seite).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/#?$"));
        await Expect(Liste).ToBeHiddenAsync();
    }

    public Task StellBreiteEinAsync(int breite) => seite.SetViewportSizeAsync(breite, 800);

    public async Task LegeAnAsync(string schluessel, string bezeichnung, string farbe)
    {
        await seite.GetByRole(AriaRole.Button, new() { Name = "+ Signal", Exact = true }).ClickAsync();
        await Expect(Formular.GetByLabel("Schlüssel", new() { Exact = true })).ToBeFocusedAsync();
        await Formular.GetByLabel("Schlüssel", new() { Exact = true }).FillAsync(schluessel);
        await Formular.GetByLabel("Bezeichnung", new() { Exact = true }).FillAsync(bezeichnung);
        await Expect(Formular.GetByRole(AriaRole.Radio)).ToHaveCountAsync(16);
        await Formular.GetByRole(AriaRole.Radio, new() { Name = farbe, Exact = true }).CheckAsync();
        await Formular.GetByRole(AriaRole.Button, new() { Name = "Signal anlegen", Exact = true }).ClickAsync();
    }

    public async Task PruefeReihenfolgeAsync(params string[] bezeichnungen)
    {
        await Expect(Liste.Locator("li [data-signalname]")).ToHaveTextAsync(bezeichnungen);
        var faellig = Zeile("Fällig");
        await Expect(faellig.GetByText("eingebaut", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(faellig.GetByRole(AriaRole.Button)).ToHaveCountAsync(0);
    }

    public async Task PruefeDoppelteBezeichnungUndBrichAbAsync(string bezeichnung)
    {
        var feld = Formular.GetByLabel("Bezeichnung", new() { Exact = true });
        await Expect(Formular.GetByText("Die Bezeichnung ist schon vergeben. Groß- und Kleinschreibung zählt nicht.")).ToBeVisibleAsync();
        await Expect(feld).ToHaveValueAsync(bezeichnung);
        await Expect(feld).ToBeFocusedAsync();
        await feld.PressAsync("Escape");
        await Expect(Formular).ToBeHiddenAsync();
        await Expect(seite.GetByRole(AriaRole.Button, new() { Name = "+ Signal", Exact = true })).ToBeFocusedAsync();
    }

    public async Task AendereAsync(string vorher, string schluessel, string bezeichnung, string farbe)
    {
        await Zeile(vorher).GetByRole(AriaRole.Button, new() { Name = "ändern" }).ClickAsync();
        var dialog = seite.GetByRole(AriaRole.Dialog, new() { Name = "Signal ändern" });
        var schluesselfeld = dialog.GetByLabel("Schlüssel", new() { Exact = true });
        var bezeichnungsfeld = dialog.GetByLabel("Bezeichnung", new() { Exact = true });
        await Expect(schluesselfeld).Not.ToBeEditableAsync();
        await Expect(schluesselfeld).ToHaveValueAsync(schluessel);
        await Expect(bezeichnungsfeld).ToBeFocusedAsync();
        await bezeichnungsfeld.FillAsync(bezeichnung);
        await dialog.GetByRole(AriaRole.Radio, new() { Name = farbe, Exact = true }).CheckAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Änderung speichern", Exact = true }).ClickAsync(new() { Timeout = 4000 });
        await Expect(Zeile(bezeichnung).GetByText(bezeichnung, new() { Exact = true })).ToBeFocusedAsync();
    }

    public async Task PruefeTextAsync(string bezeichnung)
    {
        await Expect(Zeile(bezeichnung).GetByText(bezeichnung, new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Zeile(bezeichnung).Locator("[data-signalname] b")).ToHaveCountAsync(0);
    }

    public async Task EntferneMitBestaetigungAsync(string bezeichnung)
    {
        await Zeile(bezeichnung).GetByRole(AriaRole.Button, new() { Name = "Entfernen" }).ClickAsync();
        var dialog = seite.GetByRole(AriaRole.Alertdialog);
        await Expect(dialog.GetByText("Karten, die es tragen, behalten es als Text ohne Farbe.", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(dialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen" })).ToBeFocusedAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Entfernen" }).ClickAsync();
        await Expect(Zeile(bezeichnung)).ToHaveCountAsync(0);
    }

    public async Task PruefeVerzoegertenLadefehlerUndWiederholungAsync()
    {
        const string signalweg = "**/api/signale";
        var antworte = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var angekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var erledigt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await seite.RouteAsync(signalweg, async route =>
        {
            angekommen.TrySetResult();
            await antworte.Task;
            try
            {
                await route.FulfillAsync(new() { Status = 503, Json = new { fehler = "Testantwort" } });
            }
            finally
            {
                erledigt.TrySetResult();
            }
        });

        try
        {
            await WaehleKontoeintragAsync();
            await angekommen.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await Expect(seite.GetByText("Signale werden geladen …", new() { Exact = true })).ToBeVisibleAsync();
            await Expect(Liste).ToBeHiddenAsync();
            antworte.SetResult();
            var erneut = seite.GetByRole(AriaRole.Button, new() { Name = "Erneut versuchen", Exact = true });
            await Expect(erneut).ToBeFocusedAsync();
            await erledigt.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await seite.UnrouteAsync(signalweg);
            await erneut.ClickAsync();
            await PruefeReihenfolgeAsync("Fällig");
        }
        finally
        {
            antworte.TrySetResult();
        }
    }

    public async Task PruefeSendendeAbweisungAsync()
    {
        var antworte = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var angekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var anfragen = 0;
        await seite.RouteAsync("**/api/signale", async route =>
        {
            if (route.Request.Method != "POST")
            {
                await route.ContinueAsync();
                return;
            }

            Interlocked.Increment(ref anfragen);
            angekommen.TrySetResult();
            await antworte.Task;
            await route.FulfillAsync(new() { Status = 403, Json = new { fehler = "recht.fehlt" } });
        });

        try
        {
            await LegeAnAsync("neu", "Verweigert", "Violett");
            await angekommen.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await Expect(Formular.GetByRole(AriaRole.Status)).ToHaveTextAsync("Signal wird angelegt …");
            await Expect(Formular.GetByRole(AriaRole.Button, new() { Name = "Wird angelegt …" })).ToBeDisabledAsync();
            var bezeichnung = Formular.GetByLabel("Bezeichnung", new() { Exact = true });
            await Expect(bezeichnung).ToHaveAttributeAsync("readonly", "");
            await bezeichnung.PressAsync("Enter");
            antworte.SetResult();

            await Expect(Formular).ToBeHiddenAsync();
            var meldung = seite.GetByText("Du darfst die Signale nicht mehr pflegen. Nur der Superadmin ändert sie. Die Liste bleibt zum Lesen.");
            await Expect(meldung).ToBeFocusedAsync();
            await PruefeReihenfolgeAsync("Ich habe Fragen", "Fällig");
            await Expect(seite.GetByRole(AriaRole.Button, new() { Name = "+ Signal", Exact = true })).ToHaveCountAsync(0);
            await Expect(Liste.GetByRole(AriaRole.Button)).ToHaveCountAsync(0);
            await Expect(seite.GetByText("Superadmin", new() { Exact = true }).And(seite.Locator("#signale-superadmin"))).ToBeHiddenAsync();
            Assert.That(Volatile.Read(ref anfragen), Is.EqualTo(1));
        }
        finally
        {
            antworte.TrySetResult();
        }
    }

    private ILocator Zeile(string bezeichnung) =>
        Liste.GetByRole(AriaRole.Listitem).Filter(new() { Has = seite.GetByText(bezeichnung, new() { Exact = true }) });
}
