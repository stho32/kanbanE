using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

// Zeilenaktion und Dialog „Anmeldung einrichten“ auf der Seite „Benutzer“ (R00059, I0206, Artboard D0015): Selektoren und Wege nur hier.
internal sealed class Einrichtungsmaske(IPage seite)
{
    private static readonly Regex Einrichtungsweg = new("/api/personen/[^/]+/anmeldung$");

    public ILocator Dialog => seite.Locator("#einrichten-dialog");
    public ILocator Titel => seite.Locator("#einrichten-titel");
    public ILocator Person => seite.Locator("#einrichten-person");
    public ILocator Wechselhinweis => seite.Locator("#einrichten-wechsel");
    public ILocator Anmeldename => seite.Locator("#einrichten-anmeldename");
    public ILocator AnmeldenameFehler => seite.Locator("#einrichten-anmeldename-fehler");
    public ILocator Passwort => seite.Locator("#einrichten-passwort");
    public ILocator PasswortHilfe => seite.Locator("#einrichten-passwort-hilfe");
    public ILocator PasswortFehler => seite.Locator("#einrichten-passwort-fehler");
    public ILocator Meldung => seite.Locator("#einrichten-meldung");
    public ILocator Sendestatus => seite.Locator("#einrichten-sendestatus");
    public ILocator EinrichtenKnopf => seite.Locator("#einrichten-senden");
    public ILocator AbbrechenKnopf => seite.Locator("#einrichten-abbrechen");
    public ILocator VorschlagKnopf => seite.Locator("#einrichten-vorschlag-erzeugen");
    public ILocator KopierenKnopf => seite.Locator("#einrichten-vorschlag-kopieren");
    public ILocator Vorschlagsstatus => seite.Locator("#einrichten-vorschlag-status");

    public ILocator Aktion(string kuerzel) => seite.Locator($"#personen-zeilen button[data-aktion=einrichten][data-kuerzel='{kuerzel}']");

    public ILocator AlleAktionen => seite.Locator("#personen-zeilen button[data-aktion=einrichten]");

    public async Task<IReadOnlyList<string>> KuerzelMitAktionAsync() =>
        await AlleAktionen.EvaluateAllAsync<string[]>("knoepfe => knoepfe.map(knopf => knopf.dataset.kuerzel)");

    public async Task OeffneAsync(string kuerzel)
    {
        await Aktion(kuerzel).ClickAsync();
        await Expect(Dialog).ToBeVisibleAsync();
    }

    public async Task FuelleAusAsync(string anmeldename, string passwort)
    {
        await Anmeldename.FillAsync(anmeldename);
        await Passwort.FillAsync(passwort);
    }

    // Die Anfragen des Wegs, in der Reihenfolge, wie sie die Seite sendet; der Körper erscheint nur hier, nie in einer Adresse.
    public async Task<List<string>> SammleAnfragenAsync(Func<Task> handlung)
    {
        var anfragen = new List<string>();
        void Merke(object? _, IRequest anfrage)
        {
            if (anfrage.Method == "POST" && Einrichtungsweg.IsMatch(anfrage.Url))
            {
                anfragen.Add(anfrage.PostData ?? "");
            }
        }

        seite.Request += Merke;
        try
        {
            await handlung();
            await seite.WaitForTimeoutAsync(400);
        }
        finally
        {
            seite.Request -= Merke;
        }

        return anfragen;
    }

    public Task VerzoegereAntwortAsync(int millisekunden) => seite.RouteAsync(Einrichtungsweg, async route =>
    {
        await Task.Delay(millisekunden);
        await route.ContinueAsync();
    });

    public Task BeantworteAsync(int status, string inhalt) => seite.RouteAsync(Einrichtungsweg, route =>
        route.FulfillAsync(new RouteFulfillOptions { Status = status, ContentType = "application/json", Body = inhalt }));

    public Task BrichAbAsync() => seite.RouteAsync(Einrichtungsweg, route => route.AbortAsync());

    public Task EntferneRoutenAsync() => seite.UnrouteAsync(Einrichtungsweg);

    public Task<string> FokusKuerzelAsync() => seite.EvaluateAsync<string>("() => document.activeElement?.dataset?.kuerzel ?? ''");

    public Task<string> FokusAktionAsync() => seite.EvaluateAsync<string>("() => document.activeElement?.dataset?.aktion ?? ''");

    public Task<string> FokusIdAsync() => seite.EvaluateAsync<string>("() => document.activeElement?.id ?? ''");
}
