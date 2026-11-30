using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Testfaelle;

[TestFixture]
[Category("Browser")]
public class BrowserTreiberTests
{
    [Test]
    public async Task Wenn_eine_antwort_waehrend_der_aufzaehlung_eintrifft_dann_bleibt_die_auswertung_stabil()
    {
        const string startadresse = "https://antworten.test/";
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        await using var kontext = await browser.NewContextAsync();
        var seite = await kontext.NewPageAsync();
        await seite.RouteAsync(startadresse + "**", route => route.FulfillAsync(new RouteFulfillOptions
        {
            ContentType = "text/html",
            Body = "<link rel=\"icon\" href=\"data:,\">"
        }));
        var dateien = BrowserTreiber.BeobachteDateien(seite);
        await seite.GotoAsync(startadresse);
        using var aufzaehlung = dateien.Momentaufnahme().Select(datei => datei.Url).GetEnumerator();
        Assert.That(aufzaehlung.MoveNext(), Is.True);
        Assert.That(aufzaehlung.Current, Is.EqualTo(startadresse));

        const string spaeteAdresse = startadresse + "spaet";
        await seite.RunAndWaitForResponseAsync(
            () => seite.EvaluateAsync("adresse => fetch(adresse).then(() => true)", spaeteAdresse),
            spaeteAdresse);

        Assert.That(dateien.Momentaufnahme().Select(datei => datei.Url), Is.EqualTo(new[] { startadresse, spaeteAdresse }));
        Assert.That(aufzaehlung.MoveNext(), Is.False);
    }
}
