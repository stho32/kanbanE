using System.Diagnostics;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Sendemaske
{
    private const int AntwortverzoegerungMs = 1500;
    private const int ErsteFokusmessungMs = 100;
    private const int ZweiterSendeversuchMs = 300;
    private const int ZweiteFokusmessungMs = 1200;
    private const int KurzeAttributpruefungMs = 150;

    private sealed record Ausloesung(ILocator Ausloeser, string Knopf, bool MitTaste);

    private async Task PruefeAnfrageAsync(Weg weg, string absenden, int? status, Func<Task>? nebenbedienung = null,
        Func<Task>? pruefeGewaehltenFokus = null)
    {
        var start = new TaskCompletionSource<Stopwatch>(TaskCreationOptions.RunContinuationsAsynchronously);
        var anfragen = 0;
        Func<string, bool> passtZumPfad = url => new Uri(url).AbsolutePath == weg.Pfad;
        Func<IRoute, Task> halteAntwort = async route =>
        {
            if (route.Request.Method != weg.Methode)
            {
                await route.FallbackAsync();
                return;
            }
            Interlocked.Increment(ref anfragen);
            start.TrySetResult(Stopwatch.StartNew());
            await Task.Delay(AntwortverzoegerungMs);
            if (status.HasValue)
            {
                await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = "{}" });
            }
            else
            {
                await route.ContinueAsync();
            }
        };
        await seite.RouteAsync(passtZumPfad, halteAntwort);
        try
        {
            var antwort = await seite.RunAndWaitForResponseAsync(
                () => PruefeSendefensterAsync(weg, absenden, start.Task, nebenbedienung, pruefeGewaehltenFokus),
                response => passtZumPfad(response.Url) && response.Request.Method == weg.Methode,
                new() { Timeout = 12000 });
            if (status.HasValue)
            {
                Assert.That(antwort.Status, Is.EqualTo(status));
            }
            Assert.That(Volatile.Read(ref anfragen), Is.EqualTo(1), weg.Name);
        }
        finally
        {
            await seite.UnrouteAsync(passtZumPfad, halteAntwort);
        }
    }

    private async Task PruefeSendefensterAsync(Weg weg, string absenden, Task<Stopwatch> start, Func<Task>? nebenbedienung,
        Func<Task>? pruefeGewaehltenFokus)
    {
        var ausloesung = await LoeseAusAsync(weg, absenden);
        var messung = await start.WaitAsync(TimeSpan.FromSeconds(4));
        await WarteBisAsync(messung, ErsteFokusmessungMs);
        await PruefeFokusSofortAsync(ausloesung.Ausloeser, ErsteFokusmessungMs);
        await PruefeZugaenglicheSperreAsync(ausloesung);

        await WarteBisAsync(messung, ZweiterSendeversuchMs);
        await VersucheErneutZuSendenAsync(ausloesung, absenden);
        if (!weg.TabVerlaesstErlaubt)
        {
            await VersucheDenFokusZuVerlassenAsync(ausloesung);
        }
        if (nebenbedienung is not null)
        {
            await nebenbedienung();
        }

        await WarteBisAsync(messung, ZweiteFokusmessungMs);
        if (pruefeGewaehltenFokus is not null)
        {
            await pruefeGewaehltenFokus();
            return;
        }
        await PruefeFokusSofortAsync(ausloesung.Ausloeser, ZweiteFokusmessungMs);
    }

    private async Task<Ausloesung> LoeseAusAsync(Weg weg, string absenden)
    {
        var knopf = weg.Knopf;
        var legtNaechsteAn = absenden == Naechste || absenden == "Control+Shift+Enter";
        if (legtNaechsteAn)
        {
            knopf = "#aufgabe-naechste";
        }
        var mitTaste = absenden != Klick && absenden != Naechste;
        if (mitTaste)
        {
            var feld = seite.Locator(weg.Feld!);
            await feld.PressAsync(absenden, new() { Timeout = 3000 });
            return new Ausloesung(feld, knopf, true);
        }

        await KlickeAsync(knopf);
        return new Ausloesung(seite.Locator(knopf), knopf, false);
    }

    private async Task PruefeZugaenglicheSperreAsync(Ausloesung ausloesung)
    {
        var knopf = seite.Locator(ausloesung.Knopf);
        await Expect(knopf).ToHaveAttributeAsync("aria-disabled", "true", new() { Timeout = KurzeAttributpruefungMs });
        Assert.That(await knopf.EvaluateAsync<bool>("knopf => knopf.disabled"), Is.False);
        if (ausloesung.MitTaste)
        {
            // Ein Knopf als Auslöser (Enter auf „Erneut versuchen“) hat kein Schreibschutzmerkmal; er trägt die Sperre als aria-disabled.
            Assert.That(await ausloesung.Ausloeser.EvaluateAsync<bool>("feld => feld.localName === 'button' || feld.readOnly"), Is.True);
        }
    }

    private async Task VersucheErneutZuSendenAsync(Ausloesung ausloesung, string absenden)
    {
        await seite.Keyboard.PressAsync(Enter);
        if (ausloesung.MitTaste)
        {
            if (absenden != Enter)
            {
                await seite.Keyboard.PressAsync(absenden);
            }
            return;
        }
        await KlickeTrotzSperreAsync(ausloesung.Knopf);
    }

    // Während des Sendens hält der Baustein den Fokus am Auslöser; nur das nichtmodale Board-Popover darf mit Tab verlassen werden (PO #226).
    private async Task VersucheDenFokusZuVerlassenAsync(Ausloesung ausloesung)
    {
        foreach (var taste in new[] { "Tab", "Shift+Tab", "Tab", "Tab" })
        {
            await seite.Keyboard.PressAsync(taste);
            await PruefeFokusSofortAsync(ausloesung.Ausloeser, taste);
        }
    }

    private static Task PruefeFokusSofortAsync(ILocator ausloeser, int millisekunden) =>
        PruefeFokusSofortAsync(ausloeser, $"{millisekunden} ms");

    private static async Task PruefeFokusSofortAsync(ILocator ausloeser, string zeitpunkt)
    {
        var fremderFokus = await ausloeser.EvaluateAsync<string?>("e => e === document.activeElement ? null : document.activeElement.id || document.activeElement.tagName");
        Assert.That(fremderFokus, Is.Null, $"Fokus am Auslöser nach {zeitpunkt}");
    }

    private static Task WarteBisAsync(Stopwatch messung, int millisekunden) =>
        Task.Delay(Math.Max(0, millisekunden - (int)messung.ElapsedMilliseconds));
}
