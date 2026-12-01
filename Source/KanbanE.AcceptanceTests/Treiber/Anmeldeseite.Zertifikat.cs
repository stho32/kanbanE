using System.Net;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    private const string Zertifikatlink = "Stammzertifikat herunterladen";
    private const string Anmeldenamefeld = "#anmeldename-anmeldung";

    public async Task PruefeZertifikatdownloadAsync(string zustand, byte[] erwartet)
    {
        const int schmaleBreite = 320;
        const int fensterhoehe = 800;
        await _seite.SetViewportSizeAsync(schmaleBreite, fensterhoehe);
        await OeffneAsync("/");
        var sendeantwort = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            await StelleAnmeldezustandHerAsync(zustand, sendeantwort.Task);
            var link = await FokussiereZertifikatlinkPerTabAsync();
            var breite = await _seite.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
            Assert.That(breite, Is.EqualTo(new[] { schmaleBreite, schmaleBreite }));

            var download = await _seite.RunAndWaitForDownloadAsync(() => _seite.Keyboard.PressAsync("Enter"));
            Assert.That(download.SuggestedFilename, Is.EqualTo("kanbanE-ca.pem"));
            Assert.That(await download.FailureAsync(), Is.Null);
            var datei = await File.ReadAllBytesAsync(await download.PathAsync());
            Assert.That(datei, Is.EqualTo(erwartet));
            Assert.That(await link.IsVisibleAsync(), Is.True);
        }
        finally
        {
            sendeantwort.TrySetResult();
            await HebeAbfangenAufAsync();
        }
    }

    public async Task PruefeFehlgeschlagenenZertifikatdownloadAsync(Action entferneZertifikat, Func<Task> warteAufAbweisung)
    {
        const string eingabe = "name-vor-dem-download";
        await OeffneAsync("/");
        var adresseVorher = _seite.Url;
        await _seite.Locator(Anmeldenamefeld).FillAsync(eingabe);
        var link = _seite.GetByRole(AriaRole.Link, new() { Name = Zertifikatlink, Exact = true });
        Assert.That(await link.CountAsync(), Is.EqualTo(1));
        entferneZertifikat();

        await link.ClickAsync();
        await warteAufAbweisung();
        Assert.That(_seite.Url, Is.EqualTo(adresseVorher));
        Assert.That(await FormularAsync(), Is.EqualTo(new Anmeldeformular(eingabe, "", true)));
    }

    private async Task StelleAnmeldezustandHerAsync(string zustand, Task sendeantwort)
    {
        switch (zustand)
        {
            case "leer":
                await WarteAufEinenDerZustaendeAsync(["anmelden"]);
                return;
            case "sendet":
                await _seite.RouteAsync($"**{Sitzungspfad}", async route =>
                {
                    await sendeantwort;
                    await route.FulfillAsync(new() { Status = (int)HttpStatusCode.ServiceUnavailable });
                });
                await _seite.Locator(Anmeldenamefeld).FillAsync("zertifikat-probe");
                await Passwortfeld().FillAsync("kein-echtes-passwort");
                await _seite.Locator($"{Formular} button[type=submit]").ClickAsync();
                break;
            case "fehlgeschlagen":
                await MeldeAnAsync("zertifikat-probe", "kein-echtes-passwort");
                break;
            case "nicht-geklappt":
                await LasseAnmeldenMitAntwortAsync((int)HttpStatusCode.ServiceUnavailable, "{}", "1");
                await MeldeAnAsync("zertifikat-probe", "kein-echtes-passwort");
                break;
            case "wartezeit":
                await LasseAnmeldenMitAntwortAsync((int)HttpStatusCode.TooManyRequests, """{"fehler":"anmeldung.warten","wartezeitSekunden":30}""", "30");
                await MeldeAnAsync("zertifikat-probe", "kein-echtes-passwort");
                break;
            case "abgemeldet":
                await MeldeAnAsync("superadmin", SuperadminFestlegen.Beispielpasswort);
                Assert.That(await _seite.GetByRole(AriaRole.Link, new() { Name = Zertifikatlink, Exact = true }).IsVisibleAsync(), Is.False);
                await MeldeAbAsync();
                await WarteAufEinenDerZustaendeAsync(["abgemeldet"]);
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(zustand));
        }
        await WarteAufEinenDerZustaendeAsync(["anmelden-" + zustand]);
    }

    private async Task<ILocator> FokussiereZertifikatlinkPerTabAsync()
    {
        var link = _seite.GetByRole(AriaRole.Link, new() { Name = Zertifikatlink, Exact = true });
        Assert.That(await link.CountAsync(), Is.EqualTo(1));
        await _seite.Locator(Anmeldenamefeld).FocusAsync();
        const int tabObergrenzeImFormular = 6;
        for (var schritt = 0; schritt < tabObergrenzeImFormular && await FokussiertesElementAsync() != Zertifikatlink; schritt++)
        {
            await _seite.Keyboard.PressAsync("Tab");
        }
        Assert.That(await link.EvaluateAsync<bool>("el => el.matches(':focus-visible') && getComputedStyle(el).outlineWidth === '2px' && getComputedStyle(el).outlineStyle === 'solid'"), Is.True);
        return link;
    }
}
