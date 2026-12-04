using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Oberflaeche;

internal static class Sendefokus
{
    internal static IEnumerable<TestCaseData> Sendefaelle() => Sendemaske.Sendefaelle();

    internal static IEnumerable<TestCaseData> Tabfaelle() => Sendemaske.Tabfaelle();

    internal static async Task PruefeFehlerantwortAsync(string weg, string ausloeser, int breite = 1120, bool dunkel = false)
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        if (weg == "Kürzel prüfen" || weg == "Kürzel wechseln")
        {
            await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        }

        await using var browser = await welt.ImBrowserAsync(weg != "API-Key anlegen", dunkel, breite);
        if (weg == "Passwortpflicht")
        {
            await welt.SitzungUnterPasswortpflichtAsync("erst");
            await browser.MeldeAbAsync();
            await browser.MeldeAnAsync("erst", Benutzer.BenutzerAnlegen.PasswortVonJb);
        }

        await browser.Sendemaske.PruefeFehlerantwortAsync(weg, ausloeser, anfrage => welt.SendeAsync(anfrage with { Cookie = welt.Superadmin }));
    }

    internal static async Task PruefeErneutVersuchenAsync(string ausloeser)
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await using var browser = await welt.ImBrowserAsync(true);
        await browser.Sendemaske.PruefeErneutVersuchenAsync(ausloeser);
    }

    internal static async Task PruefeKlassensperreAsync(bool dunkel)
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await using var browser = await welt.ImBrowserAsync(true, dunkel);
        await browser.Sendemaske.PruefeKlassenbedienungAsync();
    }

    internal static async Task PruefeKuerzelwechselAsync(bool benutzerverwaltung)
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        if (!benutzerverwaltung)
        {
            await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        }

        await using var browser = await welt.ImBrowserAsync(true);
        await browser.Sendemaske.PruefeKuerzelwechselAsync(benutzerverwaltung);
        var neu = await welt.PersonenMitKuerzelAsync("pko");
        Assert.That(neu, Has.Count.EqualTo(1));
    }

    internal static async Task PruefeKeyErfolgAsync()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await using var browser = await welt.ImBrowserAsync(false);
        await browser.Sendemaske.PruefeKeyErfolgAsync();
    }
}
