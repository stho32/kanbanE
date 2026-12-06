using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Sendemaske
{
    // WCAG 2.4.3: Wechselt nach einer erfolgreichen Antwort die Ansicht, liegt der Fokus auf einem Ziel der neuen Ansicht.
    // Auf Touch geht das ohne Feld, damit die Bildschirmtastatur nicht aufspringt.
    private sealed record Erfolgsziel(string Weg, int Status, string Selektor, string Text);

    private static Erfolgsziel[] Erfolgsziele =>
    [
        new("19 Einrichtung", 200, "#schritt2-titel", "Ablageordner"),
        new("24 Eigenes Recht entziehen", 204, "#hinweis-titel", "Zugriff verloren"),
        new("25 Abmelden erneut", 204, "#abgemeldet", "Abgemeldet."),
        new("26 Passwortpflicht abmelden", 204, "#abgemeldet", "Abgemeldet.")
    ];

    internal static IEnumerable<TestCaseData> ErfolgsfokusFaelle()
    {
        foreach (var ziel in Erfolgsziele)
        {
            foreach (var breite in new[] { 375, 768 })
            {
                yield return new TestCaseData(ziel.Weg, breite).SetArgDisplayNames(ziel.Weg, $"{breite} px Touch");
            }
        }
    }

    internal Task StelleBreiteEinAsync(int breite) => seite.SetViewportSizeAsync(breite, 900);

    internal async Task PruefeFokusNachErfolgAsync(string name)
    {
        var weg = WeitereWege.Single(weg => weg.Sendeweg.Name == name).Sendeweg;
        var ziel = Erfolgsziele.Single(ziel => ziel.Weg == name);
        Assert.That(await seite.EvaluateAsync<bool>("() => matchMedia('(pointer: coarse)').matches"), Is.True, "Die Probe läuft auf Touch.");

        Func<string, bool> passtZumPfad = url => new Uri(url).AbsolutePath == weg.Pfad;
        Func<IRoute, Task> halteEchteAntwort = async route =>
        {
            if (route.Request.Method != weg.Methode)
            {
                await route.FallbackAsync();
                return;
            }
            await Task.Delay(AntwortverzoegerungMs);
            await route.ContinueAsync();
        };
        await seite.RouteAsync(passtZumPfad, halteEchteAntwort);
        try
        {
            var antwort = await seite.RunAndWaitForResponseAsync(
                () => LoeseAusAsync(weg, Klick),
                response => passtZumPfad(response.Url) && response.Request.Method == weg.Methode,
                new() { Timeout = 12000 });
            Assert.That(antwort.Status, Is.EqualTo(ziel.Status), name);
        }
        finally
        {
            await seite.UnrouteAsync(passtZumPfad, halteEchteAntwort);
        }

        var fokusziel = seite.Locator(ziel.Selektor);
        await Expect(fokusziel).ToBeFocusedAsync(new() { Timeout = 3000 });
        await Expect(fokusziel).ToContainTextAsync(ziel.Text);
        var oeffnetTastatur = await seite.EvaluateAsync<bool>(
            "() => document.activeElement.matches('input, textarea, select, [contenteditable]:not([contenteditable=false])')");
        Assert.That(oeffnetTastatur, Is.False, "Der Fokus liegt auf keinem Feld: die Bildschirmtastatur bleibt zu.");
        await Task.Delay(KurzeAttributpruefungMs * 4);
        await Expect(fokusziel).ToBeFocusedAsync(new() { Timeout = KurzeAttributpruefungMs });
    }
}
