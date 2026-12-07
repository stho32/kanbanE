using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Einzelne Teilaufgabe im Aufgabenfenster entfernen und rückgängig machen (R00089 K10–K13, Artboard D0011 #teilaufgaben-einzeln-*):
// kennt als einziger die Selektoren des Zeilenmenüs und des Entfernt-Hinweises sowie die Wortlaute der Knöpfe.
internal sealed partial class Teilaufgabenabschnitt
{
    private int _browserdialoge;

    private ILocator Hinweisgruppe => Abschnitt.Locator(".teilaufgaben-entfernt");

    private ILocator Hinweisstatus => Abschnitt.Locator(".teilaufgaben-entfernt [role=status]");

    private ILocator Rueckgaengig => Abschnitt.GetByRole(AriaRole.Button, new() { Name = "Rückgängig", Exact = true });

    private ILocator Hinweisschliessen => Abschnitt.GetByRole(AriaRole.Button, new() { Name = "Hinweis schließen", Exact = true });

    // Jede Rückfrage des Browsers (confirm, alert, beforeunload) wird gezählt und weggedrückt.
    public void ZaehleBrowserdialoge() => seite.Dialog += (_, dialog) =>
    {
        Interlocked.Increment(ref _browserdialoge);
        _ = dialog.DismissAsync();
    };

    public int Browserdialoge => Volatile.Read(ref _browserdialoge);

    public async Task OeffneDasZeilenmenueAsync(string text)
    {
        if (await ZeileMit(text).Locator(".teilaufgaben-ordnen").CountAsync() == 0)
        {
            await ZeileMit(text).Locator(".teilaufgaben-griff").ClickAsync();
        }

        await Assertions.Expect(ZeileMit(text).Locator(".teilaufgaben-ordnen")).ToBeVisibleAsync();
    }

    public async Task WaehleEntfernenAsync(string text)
    {
        await OeffneDasZeilenmenueAsync(text);
        await ZeileMit(text).Locator(".teilaufgaben-entfernen").ClickAsync();
    }

    public async Task WaehleEntfernenBeiAnfangAsync(string anfang)
    {
        await ZeileMitAnfang(anfang).Locator(".teilaufgaben-griff").ClickAsync();
        await ZeileMitAnfang(anfang).Locator(".teilaufgaben-entfernen").ClickAsync();
    }

    // Menü öffnen (Enter am Griff), mit Pfeil unten in die Einträge, Entfernen ist der dritte, Enter wählt.
    public async Task WaehleEntfernenPerTastaturAsync(string text)
    {
        await FokussiereGriffAsync(text);
        await seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(ZeileMit(text).Locator(".teilaufgaben-ordnen")).ToBeVisibleAsync();
        for (var schritt = 0; schritt < 3; schritt++)
        {
            await seite.Keyboard.PressAsync("ArrowDown");
        }

        await Assertions.Expect(ZeileMit(text).Locator(".teilaufgaben-entfernen")).ToBeFocusedAsync();
        await seite.Keyboard.PressAsync("Enter");
    }

    public async Task MenuebietetEntfernenAnAsync(string text, bool angeboten)
    {
        await OeffneDasZeilenmenueAsync(text);
        var erwartet = 0;
        if (angeboten)
        {
            erwartet = 1;
        }

        await Assertions.Expect(ZeileMit(text).Locator(".teilaufgaben-entfernen")).ToHaveCountAsync(erwartet);
    }

    public async Task EntfernenFehltImGanzenAbschnittAsync()
    {
        await Assertions.Expect(Abschnitt.Locator(".teilaufgaben-entfernen")).ToHaveCountAsync(0);
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Button, new() { NameRegex = new Regex(@"entfernen( \(\d+\))?$", RegexOptions.IgnoreCase) })).ToHaveCountAsync(0);
        await Assertions.Expect(Abschnitt.Locator(".teilaufgaben-griff")).ToHaveCountAsync(0);
    }

    public async Task MenueIstGeschlossenAsync() => await Assertions.Expect(Abschnitt.Locator(".teilaufgaben-ordnen")).ToHaveCountAsync(0);

    public IReadOnlyList<string> Loeschanfragen() => _adressen.Where(adresse => adresse.StartsWith("DELETE ", StringComparison.Ordinal)).ToArray();

    public IReadOnlyList<string?> Wiederherstellkoerper() => _anfragen
        .Where(anfrage => anfrage.Methode == "POST" && anfrage.Pfad.EndsWith("/teilaufgaben/wiederherstellen", StringComparison.Ordinal))
        .Select(anfrage => anfrage.Koerper).ToArray();

    public IReadOnlyList<string> Anlegeanfragen() => _anfragen
        .Where(anfrage => anfrage.Methode == "POST" && !anfrage.Pfad.EndsWith("/wiederherstellen", StringComparison.Ordinal)).Select(anfrage => anfrage.Pfad).ToArray();

    public IReadOnlyList<string> Schreibadressen() => _adressen.Where(adresse => !adresse.StartsWith("GET ", StringComparison.Ordinal)).ToArray();

    // Der Hinweis „… entfernt.“: sichtbarer Text (gekürzt), zugänglicher Name (voll), Status-Rolle, beide Knöpfe.
    public async Task ZeigtEntferntHinweisAsync(string sichtbarerText, string? zugaenglicherName = null)
    {
        await Assertions.Expect(Hinweisgruppe).ToHaveCountAsync(1);
        await Assertions.Expect(Hinweisstatus).ToHaveCountAsync(1);
        await Assertions.Expect(Hinweisgruppe.Locator(".teilaufgaben-entfernt-text")).ToHaveTextAsync(sichtbarerText);
        await Assertions.Expect(Hinweisstatus).ToHaveAttributeAsync("aria-label", zugaenglicherName ?? sichtbarerText);
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Status, new() { Name = zugaenglicherName ?? sichtbarerText, Exact = true })).ToHaveCountAsync(1);
        await Assertions.Expect(Rueckgaengig).ToBeVisibleAsync();
        await Assertions.Expect(Hinweisschliessen).ToBeVisibleAsync();
    }

    public async Task<string> SichtbarerHinweistextAsync() => await Hinweisgruppe.Locator(".teilaufgaben-entfernt-text").TextContentAsync() ?? "";

    public async Task ZeigtKeinenEntferntHinweisAsync() => await Assertions.Expect(Hinweisgruppe).ToHaveCountAsync(0);

    public async Task<int> AnzahlEntferntHinweiseAsync() => await Hinweisgruppe.CountAsync();

    public Task KlickeRueckgaengigAsync() => Rueckgaengig.ClickAsync();

    public Task DoppelklickeRueckgaengigAsync() => Rueckgaengig.ClickAsync(new() { ClickCount = 2 });

    public Task KlickeHinweisSchliessenAsync() => Hinweisschliessen.ClickAsync();

    public Task FokussiereRueckgaengigAsync() => Rueckgaengig.FocusAsync();

    public async Task RueckgaengigIstFokussiertAsync() => await Assertions.Expect(Rueckgaengig).ToBeFocusedAsync();

    public async Task HinweisHatKeinenFokusAsync() => await Assertions.Expect(Hinweisgruppe.Locator(":focus")).ToHaveCountAsync(0);

    // Der Hinweis liegt in der Tab-Reihenfolge: beide Knöpfe nehmen den Fokus per Tab, erst Rückgängig, dann Hinweis schließen.
    public async Task HinweisIstPerTabErreichbarAsync()
    {
        await Rueckgaengig.FocusAsync();
        await seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(Hinweisschliessen).ToBeFocusedAsync();
    }

    public async Task ZeigtAbweisungAsync(string text) =>
        await Assertions.Expect(Abschnitt.Locator("[role=alert]").Filter(new() { HasText = text })).ToHaveCountAsync(1);

    public async Task ZeigtKeineAbweisungAsync() => await Assertions.Expect(Abschnitt.Locator("[role=alert]")).ToHaveCountAsync(0);

    public async Task<string> AusfuehrungsfehlerImHinweisAsync() => await Hinweisgruppe.EvaluateAsync<string>(
        "gruppe => gruppe.querySelectorAll('img, script, svg, a, iframe').length + ' Elemente, window.__x=' + String(window.__x)");

    public async Task FokusLiegtImAbschnittAsync() =>
        await Assertions.Expect(Abschnitt.Locator(":focus")).ToHaveCountAsync(1);

    // Das Feld „Neue Teilaufgabe“ wird mit Text gefüllt, ohne dass der Fokus dorthin geht (für „gehaltene Taste“ und „Eingabe läuft“).
    public Task FuelleDasFeldOhneFokusAsync(string text) => Eingabe.EvaluateAsync("(feld, wert) => { feld.value = wert; }", text);

    public async Task HalteTasteGedruecktAsync(string taste, int wiederholungen)
    {
        for (var druck = 0; druck < wiederholungen; druck++)
        {
            await seite.Keyboard.DownAsync(taste);
        }

        await seite.Keyboard.UpAsync(taste);
    }

    public async Task<bool> EditorIstOffenAsync() => await Abschnitt.Locator(".teilaufgaben-editor").CountAsync() > 0;

    public async Task KeinSpeichernAmEntwurfAsync() =>
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Button, new() { Name = "Speichern", Exact = true })).ToHaveCountAsync(0);

    public async Task ZeigtZaehlerlosenEntwurfAsync(string text)
    {
        await Assertions.Expect(Editorfeld).ToHaveValueAsync(text);
        await Assertions.Expect(Editorfeld).ToHaveAttributeAsync("readonly", "");
    }
}
