using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    internal Sendemaske Sendemaske => new(_seite);
}

internal sealed partial class Sendemaske(IPage seite)
{
    private const string Klick = "Klick";
    private const string Enter = "Enter";
    private const string StrgEnter = "Control+Enter";
    private const string Naechste = "Anlegen und nächste";
    private const string NeuerName = "Neue Probe";

    private sealed record Weg(string Name, string Route, string Dialog, string Knopf, string Pfad, string Methode,
        string? Eingabetaste = null, string? Feld = null, bool TabVerlaesstErlaubt = false);

    private static Weg[] Wege =>
    [
        new("Benutzer anlegen", "benutzer", "#personen-anlegen-dialog", "#personen-anlegen", "/api/benutzer", "POST", Enter, "#personen-name"),
        new("Passwort neu setzen", "instanz/benutzer", "#benutzer-neusetzen-dialog", "#benutzer-neusetzen-senden", "/api/benutzer/jb/passwort", "PUT", Enter, "#benutzer-neues-passwort"),
        new("Person anlegen", "benutzer", "#personen-anlegen-dialog", "#personen-anlegen", "/api/personen", "POST", Enter, "#personen-name"),
        new("API-Key anlegen", "konto/keys", "#keys-formular", "#keys-anlegen", "/api/wer/keys", "POST", Enter, "#keys-name"),
        ..Pflegewege("Klasse", "klassen", "#klasse-formulardialog", "#klasse-entfernen-dialog", "#klasse-bezeichnung"),
        ..Pflegewege("Signal", "signale", "#signal-formulardialog", "#signal-entfernen-dialog", "#signal-bezeichnung"),
        ..Pflegewege("Anwendung", "anwendungen", "#anwendung-eingabedialog", "#anwendung-entfernendialog", "#anwendung-name"),
        new("Board anlegen", "board/entwicklung", "#board-anlegen", "#board-absenden", "/api/boards", "POST", Enter, "#board-titel", true),
        new("Neue Aufgabe", "board/entwicklung", "#aufgabe-neu-formular", "#aufgabe-anlegen", "/api/aufgaben", "POST", StrgEnter, "#aufgabe-titel"),
        new("Passwort ändern", "konto/passwort", "#passwort-aendern-formular", "#passwort-aendern-knopf", "/api/wer/passwort", "PUT", Enter, "#passwort-wiederholung"),
        new("Passwortpflicht", "", "#passwortpflicht-formular", "#pflicht-knopf", "/api/wer/passwort", "PUT", Enter, "#pflicht-wiederholung"),
        new("Kürzel prüfen", "personen", "#kuerzel-dialog", "#kuerzel-pruefen", "/api/personen/pk/kuerzel-folgen", "GET", Enter, "#kuerzel-neu"),
        new("Kürzel wechseln", "personen", "#kuerzel-dialog", "#kuerzel-aendern", "/api/personen/pk/kuerzel", "PUT"),
        new("Benutzer löschen", "instanz/benutzer", "#benutzer-loeschen-dialog", "#benutzer-loeschen-senden", "/api/benutzer/jb", "DELETE")
    ];

    private static Weg[] Pflegewege(string name, string register, string eingabe, string entfernen, string feld)
    {
        var pfad = "/api/" + register;
        var route = "instanz/" + register;
        return
        [
            new($"{name} anlegen", route, eingabe, $"{eingabe} [type=submit]", pfad, "POST", Enter, feld),
            new($"{name} ändern", route, eingabe, $"{eingabe} [type=submit]", $"{pfad}/probe", "PUT", Enter, feld),
            new($"{name} entfernen", route, entfernen, $"{entfernen} [type=submit]", $"{pfad}/probe", "DELETE")
        ];
    }

    internal static IEnumerable<TestCaseData> Sendefaelle()
    {
        foreach (var weg in Wege)
        {
            yield return Fall(weg, Klick);
            if (weg.Eingabetaste is not null)
            {
                yield return Fall(weg, weg.Eingabetaste);
            }
        }
        yield return Fall(Wege.Single(weg => weg.Name == "Neue Aufgabe"), Naechste);
        yield return Fall(Wege.Single(weg => weg.Name == "Neue Aufgabe"), "Control+Shift+Enter");
    }

    private static TestCaseData Fall(Weg weg, string ausloeser) =>
        new TestCaseData(weg.Name, ausloeser).SetArgDisplayNames(weg.Name, ausloeser);

    internal static IEnumerable<TestCaseData> Tabfaelle()
    {
        foreach (var name in new[] { "Neue Aufgabe", "Klasse ändern" })
        {
            foreach (var breite in new[] { 360, 1120 })
            {
                foreach (var dunkel in new[] { false, true })
                {
                    yield return new TestCaseData(name, Klick, breite, dunkel).SetArgDisplayNames(name, Klick, $"{breite} px", dunkel ? "dunkel" : "hell");
                }
            }
        }
    }

    internal async Task PruefeFehlerantwortAsync(string name, string absenden, Func<Apianfrage, Task<Apiantwort>> sende)
    {
        var weg = Wege.Single(weg => weg.Name == name);
        await BereiteMaskeVorAsync(weg, sende);
        await PruefeAnfrageAsync(weg, absenden, 500, Nebenbedienung(weg));
        var maske = seite.Locator(weg.Dialog);
        await Expect(maske.GetByRole(AriaRole.Alert).Filter(new() { Visible = true })).ToBeVisibleAsync();
        Assert.That(await maske.EvaluateAsync<bool>("maske => maske.contains(document.activeElement)"), Is.True, "Fokus nach Antwort 500");
    }

    private Func<Task>? Nebenbedienung(Weg weg) => weg.Name switch
    {
        "Neue Aufgabe" => PruefeAufgabenbedienungGesperrtAsync,
        "Passwort ändern" => PruefePasswortanzeigeGesperrtAsync,
        _ => null
    };

    private async Task PruefeAufgabenbedienungGesperrtAsync()
    {
        var naechste = seite.Locator("#aufgabe-naechste");
        await Expect(naechste).ToHaveAttributeAsync("aria-disabled", "true", new() { Timeout = KurzeAttributpruefungMs });
        await KlickeTrotzSperreAsync("#aufgabe-naechste");
        await KlickeTrotzSperreAsync("#aufgabe-abbrechen");
        await Expect(seite.Locator("#aufgabe-neu-formular")).ToBeVisibleAsync(new() { Timeout = KurzeAttributpruefungMs });
    }

    private async Task PruefePasswortanzeigeGesperrtAsync()
    {
        await KlickeTrotzSperreAsync("#passwort-aendern-formular [aria-controls=passwort-bisheriges]");
        await Expect(seite.Locator("#passwort-bisheriges")).ToHaveAttributeAsync("type", "password", new() { Timeout = 150 });
    }

    private async Task BereiteMaskeVorAsync(Weg weg, Func<Apianfrage, Task<Apiantwort>> sende)
    {
        var istPflegeregister = weg.Route.StartsWith("instanz/", StringComparison.Ordinal) && weg.Route != "instanz/benutzer";
        if (istPflegeregister)
        {
            await OeffnePflegeAsync(weg, sende);
            return;
        }

        if (weg.Route.Length > 0)
        {
            await OeffneRouteAsync(weg.Route);
        }

        await OeffneEinzelmaskeAsync(weg.Name);
    }

    private async Task OeffneEinzelmaskeAsync(string name)
    {
        switch (name)
        {
            case "Benutzer anlegen":
                var personen = new Personenmaske(seite);
                await personen.OeffneAnlegenAsync();
                await personen.FuelleAusAsync("neu", NeuerName, "human");
                await personen.Art("Mensch mit Anmeldung").CheckAsync();
                await personen.Feld("anmeldename").FillAsync("neu");
                await personen.Feld("passwort").FillAsync(BenutzerAnlegen.PasswortVonJb);
                break;
            case "Passwort neu setzen":
                await KlickeAsync("#benutzer-zeilen [data-kuerzel=jb] [data-aktion=passwort]");
                await FuelleAsync("#benutzer-neues-passwort", EigenesPasswort.Neu);
                break;
            case "Benutzer löschen":
                await KlickeAsync("#benutzer-zeilen [data-kuerzel=jb] [data-aktion=loeschen]");
                break;
            case "Person anlegen":
                await KlickeAsync("#personen-neu");
                await FuelleAsync("#personen-kuerzel", "neu");
                await FuelleAsync("#personen-name", NeuerName);
                break;
            case "API-Key anlegen":
                await KlickeAsync("#keys-neu");
                await FuelleAsync("#keys-name", "Laptop");
                break;
            case "Board anlegen":
                await new Boardumschalter(seite).OeffneAnlegenAsync(NeuerName);
                break;
            case "Neue Aufgabe":
                await KlickeAsync("#aufgabe-neu-knopf");
                await FuelleAsync("#aufgabe-titel", NeuerName);
                break;
            case "Passwort ändern":
                await FuellePasswortfelderAsync("passwort");
                break;
            case "Passwortpflicht":
                await FuellePasswortfelderAsync("pflicht");
                break;
            case "Kürzel prüfen":
                await OeffneKuerzelAsync(false);
                break;
            case "Kürzel wechseln":
                await OeffneKuerzelAsync(false);
                await KlickeAsync("#kuerzel-pruefen");
                await seite.Locator("#kuerzel-bestaetigen").CheckAsync();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(name), name, "Unbekannter Sendeweg");
        }
    }

    private async Task FuellePasswortfelderAsync(string praefix)
    {
        await FuelleAsync($"#{praefix}-bisheriges", BenutzerAnlegen.PasswortVonJb);
        await FuelleAsync($"#{praefix}-neues", EigenesPasswort.Neu);
        await FuelleAsync($"#{praefix}-wiederholung", EigenesPasswort.Neu);
    }

    private async Task OeffnePflegeAsync(Weg weg, Func<Apianfrage, Task<Apiantwort>> sende)
    {
        var register = weg.Route.Split('/')[1];
        var (name, praefix, inhalt) = register switch
        {
            "klassen" => ("Klasse", "klasse", """{"schluessel":"probe","bezeichnung":"Probe","farbe":"green"}"""),
            "signale" => ("Signal", "signal", """{"schluessel":"probe","bezeichnung":"Probe","farbe":"green"}"""),
            "anwendungen" => ("Anwendung", "anwendung", """{"kuerzel":"probe","name":"Probe"}"""),
            _ => throw new ArgumentOutOfRangeException(nameof(weg))
        };
        var legtAn = weg.Methode == "POST";
        if (legtAn)
        {
            await OeffneRouteAsync(weg.Route);
            await KlickeAsync($"#{praefix}-neu");
            await FuelleAsync($"#{praefix}-schluessel, #{praefix}-kuerzel", "neu");
            var waehltFarbe = register != "anwendungen";
            if (waehltFarbe)
            {
                await seite.Locator($"#{praefix}-farben [value=green]").CheckAsync(new() { Timeout = 6000 });
            }
        }
        else
        {
            var antwort = await sende(new Apianfrage(HttpMethod.Post, $"/api/{register}", inhalt, "application/json"));
            Assert.That(antwort.Status, Is.EqualTo(201));
            await OeffneRouteAsync(weg.Route);
            var aktion = "ändern";
            var entfernt = weg.Methode == "DELETE";
            if (entfernt)
            {
                aktion = "entfernen";
            }
            var liste = seite.Locator($"#{praefix}-zeilen");
            await liste.GetByRole(AriaRole.Button, new() { Name = $"{name} „Probe“ {aktion}", Exact = true }).ClickAsync(new() { Timeout = 6000 });
        }
        if (weg.Feld is not null)
        {
            await FuelleAsync(weg.Feld, NeuerName);
        }
    }

    private Task OeffneRouteAsync(string route) => seite.EvaluateAsync("route => location.hash = '/' + route", route);

    private Task KlickeAsync(string selektor) => seite.Locator(selektor).ClickAsync(new() { Timeout = 6000 });
    private Task KlickeTrotzSperreAsync(string selektor) => seite.Locator(selektor).ClickAsync(new() { Force = true, Timeout = 1000 });
    private Task FuelleAsync(string selektor, string text) => seite.Locator(selektor).FillAsync(text, new() { Timeout = 6000 });
}
