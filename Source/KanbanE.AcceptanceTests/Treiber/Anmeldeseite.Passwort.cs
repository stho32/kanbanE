using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    private const string Passwortformular = "#passwort-aendern-formular";
    private int _aenderungsanfragen;

    public int Aenderungsanfragen => Volatile.Read(ref _aenderungsanfragen);

    public async Task OeffnePasswortaenderungAsync()
    {
        await OeffneKontomenueAsync();
        var eintrag = _seite.GetByRole(AriaRole.Menuitem, new() { Name = "Passwort ändern" });
        await Assertions.Expect(eintrag).ToBeFocusedAsync(new() { Timeout = 3000 });
        await _seite.Keyboard.PressAsync("Enter");
        await WarteAufPasswortzustandAsync("passwort-eingabe");
        await Assertions.Expect(_seite.GetByRole(AriaRole.Heading, new() { Name = "Passwort ändern" })).ToBeFocusedAsync();
    }

    public async Task TippePasswoerterAsync(string bisheriges, string neues, string wiederholung)
    {
        await KorrigiereBisherigesAsync(bisheriges);
        await _seite.Locator("#passwort-neues").FillAsync(neues);
        await _seite.Locator("#passwort-wiederholung").FillAsync(wiederholung);
    }

    public Task KorrigiereBisherigesAsync(string bisheriges) => _seite.Locator("#passwort-bisheriges").FillAsync(bisheriges);

    public Task SendePasswortaenderungAsync() => _seite.Locator($"{Passwortformular} button[type=submit]").ClickAsync();

    public Task WarteAufPasswortzustandAsync(string zustand) => WarteAufEinenDerZustaendeAsync([zustand]);

    public async Task PruefePassworteingabenAsync(string bisheriges, string neues, string wiederholung)
    {
        await Assertions.Expect(_seite.Locator("#passwort-bisheriges")).ToHaveValueAsync(bisheriges);
        await Assertions.Expect(_seite.Locator("#passwort-neues")).ToHaveValueAsync(neues);
        await Assertions.Expect(_seite.Locator("#passwort-wiederholung")).ToHaveValueAsync(wiederholung);
        await PruefeMiImKontoAsync();
    }

    public async Task PruefePasswortfehlerAsync(string feld, string meldung)
    {
        var eingabe = _seite.Locator($"#passwort-{feld}");
        await Assertions.Expect(eingabe).ToBeFocusedAsync();
        await Assertions.Expect(eingabe).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(eingabe).ToHaveAccessibleDescriptionAsync(new System.Text.RegularExpressions.Regex(meldung));
    }

    public async Task PruefePassworterfolgAsync()
    {
        await WarteAufPasswortzustandAsync("passwort-geaendert");
        await Assertions.Expect(_seite.GetByText("Andere Geräte wurden abgemeldet.")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator(Passwortformular)).ToBeHiddenAsync();
        await PruefeMiImKontoAsync();
    }

    public async Task PruefeAenderungSendetAsync()
    {
        await WarteAufPasswortzustandAsync("passwort-sendet");
        await Assertions.Expect(_seite.Locator(Passwortformular)).ToHaveAttributeAsync("aria-busy", "true");
        await Assertions.Expect(_seite.Locator($"{Passwortformular} button[type=submit]")).ToBeDisabledAsync();
        await Assertions.Expect(_seite.Locator("#passwort-bisheriges")).Not.ToBeEditableAsync();
    }

    public async Task PruefePasswortausfallAsync()
    {
        await WarteAufPasswortzustandAsync("passwort-nicht-geklappt");
        await Assertions.Expect(_seite.GetByText("Die Passwortänderung hat nicht geklappt.")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator($"{Passwortformular} button[type=submit]")).ToBeEnabledAsync();
    }

    public Task BeobachtePasswortaenderungAsync(Task freigabe, string? ausfall = null) =>
        _seite.RouteAsync($"**{PasswortaenderungApi.Pfad}", async route =>
        {
            Interlocked.Increment(ref _aenderungsanfragen);
            await freigabe;
            switch (ausfall)
            {
                case "503": await route.FulfillAsync(new() { Status = 503 }); break;
                case "Abbruch": await route.AbortAsync(); break;
                default: await route.ContinueAsync(); break;
            }
        });

    private async Task PruefeMiImKontoAsync()
    {
        await Assertions.Expect(_seite.Locator("#kontoname")).ToHaveTextAsync("mi");
        await Assertions.Expect(_seite.Locator("#anmelden")).ToBeHiddenAsync();
    }
}
