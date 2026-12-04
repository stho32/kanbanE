using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    internal async Task PruefeAlleFeldmeldungenSindAlertsAsync()
    {
        var meldungen = await _seite.EvaluateAsync<string[][]>("""
            () => {
              const feldmeldungen = new Set(document.querySelectorAll('.fehlertext,.fehler-text,.signal-feldfehler'));
              for (const feld of document.querySelectorAll('input[aria-describedby],select[aria-describedby],textarea[aria-describedby]')) {
                for (const id of feld.getAttribute('aria-describedby').split(/\s+/)) {
                  if (id.endsWith('-fehler')) feldmeldungen.add(document.getElementById(id));
                }
              }
              return Array.from(feldmeldungen, e => e ? [e.id, e.getAttribute('role') || ''] : ['fehlt', '']);
            }
            """);
        Assert.That(meldungen, Is.Not.Empty);
        var ohneAlert = meldungen.Where(meldung => meldung[1] != "alert");
        Assert.That(ohneAlert.Select(meldung => meldung[0]), Is.Empty);
    }

    internal async Task FuelleAufgabenangabenAsync(string titel, string zustaendige)
    {
        await _seite.Locator("#aufgabe-titel").FillAsync(titel);
        await _seite.Locator("#aufgabe-zustaendige").FillAsync(zustaendige);
    }

    internal Task PruefeAufgabenfeldansageAsync(string titel, string meldung)
    {
        var feld = "#aufgabe-zustaendige";
        if (string.IsNullOrWhiteSpace(titel))
        {
            feld = "#aufgabe-titel";
        }
        return PruefeFeldansageAsync(feld, meldung, true);
    }

    internal async Task PruefePasswortfeldansageAsync(string meldung, bool fokusAmFeld)
    {
        var formular = _seite.Locator(Passwortformular);
        var feld = formular.Locator("input[aria-invalid=true]");
        await Expect(feld).ToHaveCountAsync(1, new() { Timeout = 3000 });
        await PruefeFeldansageAsync(feld, meldung, fokusAmFeld);
        await Expect(_seite.Locator("#passwort-sendeansage")).ToHaveTextAsync("");
    }

    private Task PruefeFeldansageAsync(string feld, string meldung, bool fokusAmFeld) =>
        PruefeFeldansageAsync(_seite.Locator(feld), meldung, fokusAmFeld);

    private async Task PruefeFeldansageAsync(ILocator feld, string meldung, bool fokusAmFeld)
    {
        await Expect(feld).ToHaveAccessibleDescriptionAsync(new Regex(Regex.Escape(meldung)), new() { Timeout = 3000 });
        if (fokusAmFeld)
        {
            await Expect(feld).ToBeFocusedAsync();
        }
        var ansagen = _seite.Locator("[role=alert],[role=status],[aria-live]").Filter(new() { HasTextRegex = new Regex($"^{Regex.Escape(meldung)}$"), Visible = true });
        await Expect(ansagen).ToHaveCountAsync(1, new() { Timeout = 1000 });
        await Expect(ansagen).ToHaveAttributeAsync("role", "alert", new() { Timeout = 1000 });
    }
}
