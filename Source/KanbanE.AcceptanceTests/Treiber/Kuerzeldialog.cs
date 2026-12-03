using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Browser-Treiber des Bausteins „Kürzel ändern“ (B0621, B0625): Selektoren, Wege und Anfragezähler nur hier.
internal sealed partial class Kuerzeldialog(IPage seite)
{
    private int _pruefanfragen;
    private int _wechselanfragen;

    public ILocator Dialog => seite.GetByRole(AriaRole.Dialog, new() { Name = "Kürzel ändern" });
    public ILocator NeuesKuerzel => Dialog.GetByLabel("Neues Kürzel", new() { Exact = true });
    public ILocator FolgenPruefen => Dialog.GetByRole(AriaRole.Button, new() { Name = "Folgen prüfen", Exact = true });
    public ILocator KuerzelAendern => Dialog.GetByRole(AriaRole.Button, new() { Name = "Kürzel ändern", Exact = true });
    public ILocator Abbrechen => Dialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen", Exact = true });
    public ILocator ListeNeuLaden => Dialog.GetByRole(AriaRole.Button, new() { Name = "Liste neu laden", Exact = true });
    public ILocator Bestaetigung => Dialog.GetByLabel("Ich habe die Folgen gelesen und will das Kürzel ändern.", new() { Exact = true });
    public ILocator Folgenueberschrift => seite.Locator("#kuerzel-folgen-titel");
    public ILocator Folgensaetze => seite.Locator("#kuerzel-folgen-liste li");
    public ILocator Sperre => seite.Locator("#kuerzel-sperre");
    public ILocator Feldfehler => seite.Locator("#kuerzel-neu-fehler");
    public ILocator Dialogmeldung => seite.Locator("#kuerzel-dialogmeldung");
    public ILocator Personenzeile => seite.Locator("#kuerzel-person");

    public int Pruefanfragen => Volatile.Read(ref _pruefanfragen);

    public int Wechselanfragen => Volatile.Read(ref _wechselanfragen);

    public ILocator Folgen => seite.Locator("#kuerzel-folgen");

    public ILocator Zeilenaktion(string name) => seite.GetByRole(AriaRole.Button, new() { Name = $"Kürzel ändern · {name}", Exact = true });

    public ILocator ZeilenaktionDerPerson(string kuerzel) => seite.Locator($"#personen-zeilen button[data-kuerzel='{kuerzel}']");

    public ILocator AlleZeilenaktionen => seite.Locator("#personen-zeilen button[data-kuerzel]");

    public ILocator Aktionsspaltenkopf => seite.Locator("#personen-aktionen-kopf");

    public ILocator HinweisBeimAnlegenEinerPerson => seite.Locator("#personen-kuerzel-hilfe");

    public ILocator HinweisBeimAnlegenEinesBenutzers => seite.Locator("#benutzer-kuerzel-hilfe");

    public void ZaehleAnfragen()
    {
        seite.Request += (_, anfrage) =>
        {
            var istPruefung = anfrage.Method == "GET" && anfrage.Url.Contains("/kuerzel-folgen?", StringComparison.Ordinal);
            var istWechsel = anfrage.Method == "PUT" && Wechselweg().IsMatch(anfrage.Url);
            if (istPruefung)
            {
                Interlocked.Increment(ref _pruefanfragen);
            }

            if (istWechsel)
            {
                Interlocked.Increment(ref _wechselanfragen);
            }
        };
    }

    // Hält jede Antwort des Wechsels um die genannte Zeit zurück (verzögerter Server für Doppelklick und späte Antworten).
    public Task VerzoegereWechselAsync(int millisekunden) =>
        seite.RouteAsync(Wechselweg(), async route =>
        {
            await Task.Delay(millisekunden);
            await route.ContinueAsync();
        });

    public Task BrichWechselAbAsync() => seite.RouteAsync(Wechselweg(), route => route.AbortAsync());

    public async Task PruefeFolgenAsync(string neu)
    {
        await NeuesKuerzel.FillAsync(neu);
        await FolgenPruefen.ClickAsync();
    }

    // Zwei Klicks in derselben Aufgabe des Browsers: ein Doppelklick der Maus trifft nach der Layoutverschiebung durch die
    // Statuszeile oft nicht mehr denselben Knopf und beweist darum keine Sendesperre.
    public Task KlickeKuerzelAendernZweimalSofortAsync() =>
        KuerzelAendern.EvaluateAsync("knopf => { knopf.click(); knopf.click(); }");

    public Task<string?> FokussiertesElementAsync() =>
        seite.EvaluateAsync<string?>("() => document.activeElement === null ? null : (document.activeElement.id || document.activeElement.getAttribute('aria-label') || document.activeElement.tagName)");

    public Task<bool> IstFokusSichtbarAsync() => seite.EvaluateAsync<bool>("() => document.activeElement !== document.body && document.activeElement.matches(':focus-visible')");

    public Task<object?> FremdtextAusgefuehrtAsync() => seite.EvaluateAsync<object?>("() => window.__x");

    [GeneratedRegex(@"/api/personen/[^/?]+/kuerzel$")]
    private static partial Regex Wechselweg();
}
