using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

public enum Behaelter
{
    Kontomenue,
    Boardpopover
}

public enum Behaelterweg
{
    BleibtOffen,
    Tab,
    KlickDaneben,
    Schaltflaeche,
    Escape
}

public enum Passwortausgang
{
    Geaendert,
    BisherigesFalsch,
    RegelverstossAmServer,
    Netzabbruch,
    Serverfehler,
    SitzungAbgelaufen
}

internal static class Passwortausgangsklasse
{
    public static Passwortausgang Fuer(Passwortausgang ausgang) => ausgang switch
    {
        Passwortausgang.Netzabbruch or Passwortausgang.Serverfehler => Passwortausgang.Netzabbruch,
        Passwortausgang.Geaendert or Passwortausgang.BisherigesFalsch
            or Passwortausgang.RegelverstossAmServer or Passwortausgang.SitzungAbgelaufen => ausgang,
        _ => throw new ArgumentOutOfRangeException(nameof(ausgang), ausgang, "Passwortausgang ohne Klasse.")
    };
}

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
        await Assertions.Expect(_seite.Locator("#passwort-erfolg").GetByText("Andere Geräte wurden abgemeldet.")).ToBeVisibleAsync();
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
        await Assertions.Expect(_seite.Locator("#passwort-ausfall").GetByText("Die Passwortänderung hat nicht geklappt.")).ToBeVisibleAsync();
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

    public async Task SendeUndOeffneDenBehaelterAsync(Behaelter behaelter, Behaelterweg weg, Passwortausgang ausgang)
    {
        var gestartet = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await _seite.RouteAsync($"**{PasswortaenderungApi.Pfad}", async route =>
        {
            gestartet.TrySetResult();
            await frei.Task;
            await BeendePasswortanfrageAsync(route, ausgang);
        });
        try
        {
            await SendePasswortaenderungAsync();
            await gestartet.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await PruefeAenderungSendetAsync();
            await OeffneBehaelterAsync(behaelter);
            await SchliesseBehaelterAsync(behaelter, weg);
            FokusVorDemAusgang = await FokusKennungAsync();
            FokusLagImKopf = await FokusLiegtImKopfAsync();
            frei.TrySetResult();
            await WarteAufAusgangAsync(ausgang);
        }
        finally
        {
            frei.TrySetResult();
        }
    }

    public string FokusVorDemAusgang { get; private set; } = "";

    public bool FokusLagImKopf { get; private set; }

    public Task<string> FokusKennungAsync() => _seite.EvaluateAsync<string>("() => document.activeElement.id || document.activeElement.tagName");

    private Task<bool> FokusLiegtImKopfAsync() => _seite.EvaluateAsync<bool>("() => document.activeElement.closest('header.kz') !== null");

    public async Task PruefeFokusBleibtAmKopfAsync()
    {
        Assert.That(await FokusKennungAsync(), Is.EqualTo(FokusVorDemAusgang), "Der Ausgang hat den Fokus aus dem Kopf geholt");
    }

    public Task PruefeAnsageAsync(string text) => Assertions.Expect(_seite.Locator("#ansage")).ToHaveTextAsync(text);

    public async Task SendeUndWechsleWaehrendDerAnfrageDieRouteAsync(string hash)
    {
        var gestartet = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await _seite.RouteAsync($"**{PasswortaenderungApi.Pfad}", async route =>
        {
            gestartet.TrySetResult();
            await frei.Task;
            await route.ContinueAsync();
        });
        try
        {
            await SendePasswortaenderungAsync();
            await gestartet.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await _seite.EvaluateAsync("hash => { window.location.hash = hash; }", hash);
            await Assertions.Expect(_seite.Locator("#board-bereich")).ToBeVisibleAsync();
        }
        finally
        {
            frei.TrySetResult();
        }
    }

    public Task LasseDieAenderungMitAbgelaufenerSitzungBeantwortenAsync() =>
        _seite.RouteAsync($"**{PasswortaenderungApi.Pfad}", route => BeendePasswortanfrageAsync(route, Passwortausgang.SitzungAbgelaufen));

    public async Task TabbeAusDemKontomenueHinausAsync()
    {
        await OeffneKontomenueAsync();
        var eintraege = _seite.Locator("#kontomenue [role=menuitem]:visible:not(:disabled)");
        var kennungen = await eintraege.EvaluateAllAsync<string[]>("eintraege => eintraege.map(eintrag => eintrag.id)");
        var pflichtfolge = new[] { "passwort-aendern-link", "personen-link", "keys-link", "anzeige-oeffnen", "abmelden" };
        Assert.That(kennungen.Where(pflichtfolge.Contains), Is.EqualTo(pflichtfolge));
        Assert.That(kennungen[0], Is.EqualTo("passwort-aendern-link"));
        Assert.That(kennungen[^1], Is.EqualTo("abmelden"));
        foreach (var eintrag in await eintraege.AllAsync())
        {
            await Assertions.Expect(eintrag).ToBeFocusedAsync();
            await _seite.Keyboard.PressAsync("Tab");
        }
    }

    public async Task PruefeKontomenueGeschlossenAsync()
    {
        await Assertions.Expect(_seite.Locator("#kontomenue")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator("#kontoknopf")).ToHaveAttributeAsync("aria-expanded", "false");
    }

    public Task PruefeFokusAufAsync(string auswahl) => Assertions.Expect(_seite.Locator(auswahl)).ToBeFocusedAsync();

    public async Task PruefeAusgangAngesagtAsync(string text)
    {
        await Assertions.Expect(_seite.Locator("#passwort-sendeansage")).ToHaveTextAsync(text);
    }

    public async Task PruefeAnmeldeseiteOhneKontoAsync()
    {
        await Assertions.Expect(_seite.Locator("#anmelden")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#konto")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator("#kontomenue")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator("#board-popover")).ToBeHiddenAsync();
    }

    public async Task<bool> IstBehaelterOffenAsync(Behaelter behaelter)
    {
        var knopf = behaelter == Behaelter.Kontomenue ? "#kontoknopf" : "#board-umschalter";
        return await _seite.Locator(knopf).GetAttributeAsync("aria-expanded") == "true";
    }

    public async Task SchliesseOffeneBehaelterAsync()
    {
        foreach (var behaelter in new[] { Behaelter.Kontomenue, Behaelter.Boardpopover })
        {
            if (await IstBehaelterOffenAsync(behaelter))
            {
                await _seite.Keyboard.PressAsync("Escape");
                await Assertions.Expect(_seite.Locator(behaelter == Behaelter.Kontomenue ? "#kontomenue" : "#board-popover")).ToBeHiddenAsync();
            }
        }
    }

    public async Task PruefeAusgangNichtVerdecktAsync(string auswahl)
    {
        await Assertions.Expect(_seite.Locator(auswahl)).ToBeVisibleAsync();
        Assert.That(await TrifftMittelpunktAsync(auswahl), Is.True, $"{auswahl} ist verdeckt");
    }

    public async Task PruefeKontomenueFokuszieleAsync()
    {
        await OeffneKontomenueAsync();
        await Assertions.Expect(_seite.Locator("#passwort-aendern-link")).ToBeFocusedAsync();
        foreach (var auswahl in new[] { "#passwort-aendern-link", "#keys-link", "#abmelden" })
        {
            await Assertions.Expect(_seite.Locator(auswahl)).ToBeVisibleAsync();
            Assert.That(await TrifftMittelpunktAsync(auswahl), Is.True, $"{auswahl} ist verdeckt");
        }
    }

    public async Task PruefeEingabenOhneKontoAsync(string bisheriges, string neues, string wiederholung)
    {
        await Assertions.Expect(_seite.Locator("#passwort-bisheriges")).ToHaveValueAsync(bisheriges);
        await Assertions.Expect(_seite.Locator("#passwort-neues")).ToHaveValueAsync(neues);
        await Assertions.Expect(_seite.Locator("#passwort-wiederholung")).ToHaveValueAsync(wiederholung);
    }

    private Task<bool> TrifftMittelpunktAsync(string auswahl) => _seite.Locator(auswahl).EvaluateAsync<bool>("""
        element => {
            const rect = element.getBoundingClientRect();
            const ziel = document.elementFromPoint(rect.left + rect.width / 2, rect.top + rect.height / 2);
            return ziel !== null && element.contains(ziel);
        }
        """);

    private async Task OeffneBehaelterAsync(Behaelter behaelter)
    {
        if (behaelter == Behaelter.Kontomenue)
        {
            await OeffneKontomenueAsync();
            await Assertions.Expect(_seite.Locator("#passwort-aendern-link")).ToBeFocusedAsync();
            return;
        }

        await _seite.Locator("#board-umschalter").ClickAsync();
        await Assertions.Expect(_seite.Locator("#board-popover")).ToBeVisibleAsync();
    }

    private async Task SchliesseBehaelterAsync(Behaelter behaelter, Behaelterweg weg)
    {
        var knopf = behaelter == Behaelter.Kontomenue ? "#kontoknopf" : "#board-umschalter";
        switch (weg)
        {
            case Behaelterweg.Tab:
                await _seite.Keyboard.PressAsync("Tab");
                break;
            case Behaelterweg.KlickDaneben:
                await _seite.Mouse.ClickAsync(2, 798);
                break;
            case Behaelterweg.Schaltflaeche:
                await _seite.Locator(knopf).ClickAsync();
                break;
            case Behaelterweg.Escape:
                await _seite.Keyboard.PressAsync("Escape");
                break;
        }
    }

    private static async Task BeendePasswortanfrageAsync(IRoute route, Passwortausgang ausgang)
    {
        switch (ausgang)
        {
            case Passwortausgang.Netzabbruch:
                await route.AbortAsync("connectionfailed");
                break;
            case Passwortausgang.Serverfehler:
                await route.FulfillAsync(new() { Status = 503 });
                break;
            case Passwortausgang.RegelverstossAmServer:
                await route.FulfillAsync(new() { Status = 400, ContentType = "application/json", Body = "{\"fehler\":\"passwort.zu-kurz\"}" });
                break;
            case Passwortausgang.SitzungAbgelaufen:
                await route.FulfillAsync(new() { Status = 401, ContentType = "application/json", Body = "{\"fehler\":\"anmeldung.erforderlich\"}" });
                break;
            default:
                await route.ContinueAsync();
                break;
        }
    }

    private async Task WarteAufAusgangAsync(Passwortausgang ausgang)
    {
        var zustand = ausgang switch
        {
            Passwortausgang.Geaendert => "passwort-geaendert",
            Passwortausgang.BisherigesFalsch => "passwort-bisheriges-falsch",
            Passwortausgang.RegelverstossAmServer => "passwort-zu-kurz",
            Passwortausgang.SitzungAbgelaufen => "anmelden",
            _ => "passwort-nicht-geklappt"
        };
        await WarteAufPasswortzustandAsync(zustand);
    }
}
