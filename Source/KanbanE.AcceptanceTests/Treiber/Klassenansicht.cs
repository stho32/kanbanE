using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Klassenansicht(IPage seite)
{
    private ILocator Liste => seite.Locator("#klassen-liste");
    private ILocator Formular => seite.GetByRole(AriaRole.Dialog, new() { Name = "Klasse anlegen" });
    private ILocator NeueKlasse => seite.GetByRole(AriaRole.Button, new() { Name = "+ Klasse", Exact = true });
    private ILocator Formulardialog => seite.Locator("#klasse-formulardialog");
    private ILocator Hexfeld => Formular.GetByLabel("Eigene Farbe als Hex-Wert");

    public Task StellBreiteEinAsync(int breite) => seite.SetViewportSizeAsync(breite, 800);

    public async Task OeffneUeberKontoAsync()
    {
        await seite.Locator("#kontoknopf").ClickAsync();
        await seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einstellungen der Instanz" }).ClickAsync();
        await Expect(seite.GetByRole(AriaRole.Heading, new() { Name = "Signale", Exact = true })).ToBeVisibleAsync();
        var auswahl = seite.Locator("#signale-bereich");
        if (await auswahl.IsVisibleAsync())
        {
            await auswahl.SelectOptionAsync("#/instanz/klassen");
        }
        else
        {
            await seite.GetByRole(AriaRole.Link, new() { Name = "Klassen-Vorgabe", Exact = true }).ClickAsync(new() { Timeout = 4000 });
        }

        await Expect(Liste).ToBeVisibleAsync(new() { Timeout = BrowserLesefrist.KlassenlisteInMillisekunden });
    }

    public async Task LegeAnAsync(string schluessel, string bezeichnung, string farbe)
    {
        await NeueKlasse.ClickAsync();
        var schluesselfeld = Formular.GetByLabel("Schlüssel", new() { Exact = true });
        await Expect(schluesselfeld).ToBeFocusedAsync();
        await schluesselfeld.FillAsync(schluessel);
        await Formular.GetByLabel("Bezeichnung", new() { Exact = true }).FillAsync(bezeichnung);
        await Expect(Formular.GetByRole(AriaRole.Radio)).ToHaveCountAsync(17);
        if (farbe.StartsWith('#'))
        {
            await Hexfeld.FillAsync(farbe);
            await Expect(Formular.GetByRole(AriaRole.Radio, new() { Name = "Eigene Farbe" })).ToBeCheckedAsync();
        }
        else
        {
            await Formular.GetByRole(AriaRole.Radio, new() { Name = farbe, Exact = true }).CheckAsync();
        }

        await Formular.GetByRole(AriaRole.Button, new() { Name = "Klasse anlegen", Exact = true }).ClickAsync();
    }

    public async Task LegeMitEnterAnAsync(string schluessel, string bezeichnung)
    {
        await NeueKlasse.ClickAsync();
        await Formular.GetByLabel("Schlüssel", new() { Exact = true }).FillAsync(schluessel);
        var feld = Formular.GetByLabel("Bezeichnung", new() { Exact = true });
        await feld.FillAsync(bezeichnung);
        await feld.PressAsync("Enter");
    }

    public async Task PruefeReihenfolgeUndVorschauAsync(params string[] bezeichnungen)
    {
        await Expect(Liste.Locator("[data-klassename]")).ToHaveTextAsync(bezeichnungen);
        await Expect(Liste.Locator(".klasse-farbpunkt[style]")).ToHaveCountAsync(bezeichnungen.Length);
        await Expect(Liste.Locator(".klasse-vorschau[data-theme=light]")).ToHaveCountAsync(bezeichnungen.Length);
        await Expect(Liste.Locator(".klasse-vorschau[data-theme=dark]")).ToHaveCountAsync(bezeichnungen.Length);
    }

    public async Task PruefeEigeneVorschauAsync(string bezeichnung, string farbe)
    {
        var zeile = Zeile(bezeichnung);
        var hell = zeile.Locator(".klasse-vorschau[data-theme=light]");
        var dunkel = zeile.Locator(".klasse-vorschau[data-theme=dark]");
        var helleFlaeche = await hell.EvaluateAsync<string>("karte => getComputedStyle(karte).backgroundColor");
        var dunkleFlaeche = await dunkel.EvaluateAsync<string>("karte => getComputedStyle(karte).backgroundColor");
        var linie = await dunkel.EvaluateAsync<string>("karte => karte.style.getPropertyValue('--klasse-linie')");
        Assert.That(linie, Is.EqualTo(farbe));
        Assert.That(helleFlaeche, Is.Not.EqualTo(dunkleFlaeche));
    }

    public Task<string[]> VorschaufarbenAsync(string name, bool dunkel)
    {
        var thema = "light";
        if (dunkel)
        {
            thema = "dark";
        }

        var vorschau = Zeile(name).Locator($".klasse-vorschau[data-theme={thema}]");
        return vorschau.EvaluateAsync<string[]>(
            "karte => { const stil = getComputedStyle(karte); return [stil.backgroundColor, stil.borderInlineStartColor]; }");
    }

    public async Task PruefeFormfehlerUndBrichAbAsync(string farbe)
    {
        await Expect(Formular.GetByText("Die Farbe ist ungültig. Erlaubt ist ein Palettenname oder # mit sechs Hexziffern, zum Beispiel #b04a8c.",
            new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Hexfeld).ToHaveValueAsync(farbe);
        await Expect(Hexfeld).ToBeFocusedAsync();
        await Hexfeld.PressAsync("Escape");
        await Expect(Formular).ToBeHiddenAsync();
        await Expect(NeueKlasse).ToBeFocusedAsync();
    }

    public async Task PruefeTextAsync(string bezeichnung)
    {
        var name = Zeile(bezeichnung).Locator("[data-klassename]");
        await Expect(name).ToHaveTextAsync(bezeichnung);
        await Expect(name.Locator("b")).ToHaveCountAsync(0);
    }

    public async Task EntferneMitBestaetigungAsync(string bezeichnung)
    {
        await Zeile(bezeichnung).GetByRole(AriaRole.Button, new() { Name = "Entfernen" }).ClickAsync();
        var dialog = seite.GetByRole(AriaRole.Alertdialog);
        await Expect(dialog.GetByText("auf Boards ohne eigene Klassen als Text ohne Farbe")).ToBeVisibleAsync();
        await Expect(dialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen" })).ToBeFocusedAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Entfernen" }).ClickAsync();
        await Expect(Zeile(bezeichnung)).ToHaveCountAsync(0);
    }

    public async Task PruefeDieFarbgrenzeBeiEinerAntwortAsync()
    {
        await seite.RouteAsync("**/api/klassen", antwort => antwort.FulfillAsync(new()
        {
            Status = 200,
            Json = new
            {
                klassen = new[]
                {
                    new { schluessel = "gueltig", bezeichnung = "Gültig", farbe = "#b04a8c" },
                    new { schluessel = "ungueltig", bezeichnung = "Ungültig", farbe = "#12345" },
                    new { schluessel = "name-mit-css", bezeichnung = "Ungültig Name CSS", farbe = "red;background:url(x)" },
                    new { schluessel = "name-mit-farbe", bezeichnung = "Ungültig Name Farbe", farbe = "blue;color:red" },
                    new { schluessel = "name-mit-leerzeichen", bezeichnung = "Ungültig Name Leerzeichen", farbe = "red " }
                }
            }
        }));
        await OeffneUeberKontoAsync();

        await Expect(Zeile("Gültig").Locator("[style]")).ToHaveCountAsync(3);
        await Expect(Zeile("Ungültig").Locator(".klasse-vorschau")).ToHaveCountAsync(2);
        await Expect(Zeile("Ungültig").Locator("[style]")).ToHaveCountAsync(0);
        foreach (var bezeichnung in new[] { "Ungültig Name CSS", "Ungültig Name Farbe", "Ungültig Name Leerzeichen" })
        {
            await Expect(Zeile(bezeichnung).Locator(".klasse-vorschau")).ToHaveCountAsync(2);
            await Expect(Zeile(bezeichnung).Locator("[style]")).ToHaveCountAsync(0);
        }
    }

    public async Task PruefeVerzoegertenRechtsverlustAsync()
    {
        var angekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var antworte = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var anfragen = 0;
        await seite.RouteAsync("**/api/klassen", async route =>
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
            await LegeAnAsync("neu", "Nicht gespeichert", "Rot");
            await angekommen.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await Expect(Formular.GetByRole(AriaRole.Status)).ToHaveTextAsync("Klasse wird angelegt …");
            await Expect(Formular.GetByRole(AriaRole.Button, new() { Name = "Wird angelegt …" })).ToBeDisabledAsync();
            var bezeichnung = Formular.GetByLabel("Bezeichnung", new() { Exact = true });
            await Expect(bezeichnung).ToHaveAttributeAsync("readonly", "");
            await bezeichnung.PressAsync("Enter");
            antworte.SetResult();

            await Expect(Formular).ToBeHiddenAsync();
            await Expect(seite.GetByText("Du darfst die Klassen-Vorgabe nicht mehr pflegen. Nur der Superadmin ändert sie. Die Liste bleibt zum Lesen.",
                new() { Exact = true })).ToBeFocusedAsync();
            await PruefeReihenfolgeUndVorschauAsync("Fehler");
            await Expect(NeueKlasse).ToHaveCountAsync(0);
            await Expect(Liste.GetByRole(AriaRole.Button)).ToHaveCountAsync(0);
            await Expect(seite.Locator("#signale-superadmin")).ToBeHiddenAsync();
            Assert.That(Volatile.Read(ref anfragen), Is.EqualTo(1));
        }
        finally
        {
            antworte.TrySetResult();
        }
    }

    public async Task AendereNurDieFarbeAsync(string bezeichnung, string farbe)
    {
        await Zeile(bezeichnung).GetByRole(AriaRole.Button, new() { Name = $"Klasse „{bezeichnung}“ ändern", Exact = true }).ClickAsync();
        await Expect(Formulardialog).ToBeVisibleAsync();
        await Expect(Formulardialog.GetByLabel("Bezeichnung", new() { Exact = true })).ToHaveValueAsync(bezeichnung);
        await Formulardialog.GetByRole(AriaRole.Radio, new() { Name = farbe, Exact = true }).CheckAsync();
        await Formulardialog.GetByRole(AriaRole.Button, new() { Name = "Änderung speichern", Exact = true }).ClickAsync();
    }

    public Task PruefeBezeichnungsfehlerAmFeldAsync(string bezeichnung) =>
        PruefeBezeichnungsfehlerAmFeldAsync(bezeichnung, "Die Bezeichnung braucht 1 bis 60 Zeichen ohne Steuer- und Zeilenumbruchzeichen.");

    public async Task PruefeBezeichnungsfehlerAmFeldAsync(string bezeichnung, string text)
    {
        var feld = Formulardialog.GetByLabel("Bezeichnung", new() { Exact = true });
        await Expect(seite.Locator("#klasse-bezeichnung-fehler")).ToHaveTextAsync(text);
        // Leere Ansagebereiche der Seite (Board-Kopie, R00105) sagen nichts an; gezählt wird, was eine Meldung trägt.
        var ansage = seite.GetByRole(AriaRole.Alert).Filter(new() { HasTextRegex = new System.Text.RegularExpressions.Regex(@"\S") });
        await Expect(ansage, "genau ein sichtbarer Alert mit Meldung, dem Feld zugeordnet (WCAG 4.1.3)").ToHaveCountAsync(1);
        await Expect(ansage).ToHaveTextAsync(text);
        await Expect(ansage).ToHaveIdAsync("klasse-bezeichnung-fehler");
        await Expect(feld).ToHaveAttributeAsync("aria-describedby", new System.Text.RegularExpressions.Regex("klasse-bezeichnung-fehler"));
        await Expect(feld).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(feld).ToBeFocusedAsync();
        await Expect(feld).ToHaveValueAsync(bezeichnung);
    }

    public async Task SpeichereDieBezeichnungAsync(string bezeichnung)
    {
        await Formulardialog.GetByLabel("Bezeichnung", new() { Exact = true }).FillAsync(bezeichnung);
        await Formulardialog.GetByRole(AriaRole.Button, new() { Name = "Änderung speichern", Exact = true }).ClickAsync();
        await Expect(Formulardialog).ToBeHiddenAsync();
    }

    private ILocator Zeile(string bezeichnung) => Liste.GetByRole(AriaRole.Listitem)
        .Filter(new() { Has = seite.GetByText(bezeichnung, new() { Exact = true }) });
}
