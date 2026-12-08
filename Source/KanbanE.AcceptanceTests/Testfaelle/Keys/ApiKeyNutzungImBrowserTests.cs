using System.Globalization;
using KanbanE.AcceptanceTests.Testsprache.Keys;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Keys;

// Erwartet rot bis B1003/B1004: Die Maske zeichnet noch keine Nutzungswerte.
[TestFixture]
[Category("Akzeptanz")]
public sealed class ApiKeyNutzungImBrowserTests
{
    [TestCase("Europe/Berlin", "10:34", "16:02", false, 320)]
    [TestCase("Europe/Berlin", "10:34", "16:02", true, 320)]
    [TestCase("America/New_York", "04:34", "10:02", false, 320)]
    [TestCase("America/New_York", "04:34", "10:02", true, 320)]
    [TestCase("Europe/Berlin", "10:34", "16:02", true, 1120)]
    public async Task Wenn_die_Liste_kommt_dann_zeigt_sie_Ortszeit_Person_oder_nie_auch_auf_kleinem_Bildschirm(
        string zeitzone, string factoryUhrzeit, string altUhrzeit, bool dunkel, int breite)
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await using var browser = await keys.MeldeMiImBrowserAnAsync(dunkel, breite, zeitzone: zeitzone);
        var maske = browser.Keys;
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await maske.HalteListenantwortAsync("""
            {"keys":[
              {"id":"d5571e02-c013-467b-a302-1ae606701a10","name":"factory","angelegtAm":"2026-11-08T09:34:00Z",
               "zuletztBenutztAm":"2026-12-08T09:34:00Z","zuletztAls":{"kuerzel":"mi","art":"human"}},
              {"id":"d5571e02-c013-467b-a302-1ae606701a11","name":"sensor","angelegtAm":"2026-11-08T09:34:00Z",
               "zuletztBenutztAm":null,"zuletztAls":null},
              {"id":"d5571e02-c013-467b-a302-1ae606701a12","name":"alt","angelegtAm":"2026-11-08T09:34:00Z",
               "zuletztBenutztAm":"2026-12-01T15:02:00Z","zuletztAls":{"kuerzel":"<b>mi</b>","art":"human"},
               "widerrufenAm":"2026-12-02T09:34:00Z"}]}
            """, freigabe.Task);
        try
        {
            await maske.OeffneUeberKontomenueAsync();
            await Expect(maske.Laedt).ToBeVisibleAsync();
            await Expect(maske.Liste).ToBeHiddenAsync();
        }
        finally
        {
            freigabe.TrySetResult();
        }

        await Expect(maske.Nutzungszeit("factory")).ToHaveTextAsync($"08.12.2026, {factoryUhrzeit}");
        await Expect(maske.NutzendePerson("factory")).ToHaveTextAsync("mi Mensch");
        await Expect(maske.Nutzungszeit("sensor")).ToHaveTextAsync("nie");
        await Expect(maske.NutzendePerson("sensor")).ToHaveTextAsync("–");
        await Expect(maske.Nutzungszeit("alt")).ToHaveTextAsync($"01.12.2026, {altUhrzeit}");
        await Expect(maske.NutzendePerson("alt")).ToHaveTextAsync("<b>mi</b> Mensch");
        await Expect(maske.Nutzungszeile("alt")).ToHaveClassAsync("keys-widerrufen");
        Assert.That(await maske.ElementeAusServertextImWiderrufAsync(), Is.Zero);
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
        Assert.That(browser.Konsolenfehler, Is.Empty);
        var kontraste = await maske.MissNutzungskontrasteAsync();
        Assert.That(kontraste, Has.Length.EqualTo(8));
        Assert.That(kontraste.Select(wert => wert.Kontrast), Is.All.GreaterThanOrEqualTo(4.5));
    }

    [Test]
    public async Task Wenn_factory_am_echten_Programm_aufruft_dann_wechselt_die_Maske_von_nie_zur_Minute_des_Aufrufs()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        var factory = await keys.LegeKeyFuerMiAnAsync("factory");
        await keys.LegeKeyFuerMiAnAsync("sensor");
        const string zeitzone = "Europe/Berlin";
        await using var browser = await keys.MeldeMiImBrowserAnAsync(breite: 320, zeitzone: zeitzone);
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Nutzungszeit("factory")).ToHaveTextAsync("nie");

        var vorher = DateTimeOffset.UtcNow;
        await keys.DannGiltDerKeyAsync(factory.Bearer, true);
        var nachher = DateTimeOffset.UtcNow;
        await browser.NeuLadenAsync();

        await Expect(maske.NutzendePerson("factory")).ToHaveTextAsync("mi Mensch");
        await Expect(maske.Nutzungszeit("sensor")).ToHaveTextAsync("nie");
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zeitzone);
        Assert.That(await maske.Nutzungszeit("factory").InnerTextAsync(),
            Is.EqualTo(Ortsminute(vorher, zone)).Or.EqualTo(Ortsminute(nachher, zone)));
    }

    private static string Ortsminute(DateTimeOffset zeit, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(zeit, zone).ToString("dd.MM.yyyy, HH:mm", CultureInfo.InvariantCulture);
}
