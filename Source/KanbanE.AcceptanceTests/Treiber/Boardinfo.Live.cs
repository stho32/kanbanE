using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Boardinfo
{
    public async Task ZeigtCreditsMitTabelleUndBearbeitungAsync()
    {
        await ZeigtUeberschriftUndLinkAsync("Credits", "Limits");
        await Assertions.Expect(Bereich.GetByRole(AriaRole.Cell, new() { Name = "12", Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(Bereich.Locator("#info-fuss"))
            .ToContainTextAsync(new System.Text.RegularExpressions.Regex(@"mi · .*\d{1,2}:\d{2}"));
    }

    public Task ZeigtKeinBearbeitenAsync() =>
        Assertions.Expect(Bereich.GetByRole(AriaRole.Button, new() { Name = "Bearbeiten", Exact = true })).ToBeHiddenAsync();

    public async Task<InfoSeitenbeobachtung> NachEinemStromabrissAsync(Func<Task> waehrendDesAbrisses)
    {
        const string strompfad = "**/api/ereignisse?board=*";
        var erneuteAnfrage = new TaskCompletionSource<IRoute>(TaskCreationOptions.RunContinuationsAsynchronously);
        var anfragen = 0;
        async Task FangeStromAsync(IRoute anfrage)
        {
            if (Interlocked.Increment(ref anfragen) == 1)
            {
                await anfrage.FulfillAsync(new() { Status = 200, ContentType = "text/event-stream", Body = "retry: 2000\n\n" });
                return;
            }

            erneuteAnfrage.TrySetResult(anfrage);
        }

        await seite.RouteAsync(strompfad, FangeStromAsync);
        try
        {
            await seite.ReloadAsync();
            var wiederverbindung = await erneuteAnfrage.Task.WaitAsync(TimeSpan.FromSeconds(8));
            await waehrendDesAbrisses();
            var beobachtung = new InfoSeitenbeobachtung(seite);
            try
            {
                await wiederverbindung.ContinueAsync();
                return beobachtung;
            }
            catch
            {
                beobachtung.Dispose();
                throw;
            }
        }
        finally
        {
            await seite.UnrouteAsync(strompfad, FangeStromAsync);
        }
    }

    // Hält die nächste Lesung des Info-Stands an und beantwortet sie mit einem veralteten Stand; alle weiteren Lesungen gehen zum Server.
    public async Task<AngehalteneLesung> HalteDieNaechsteLesungAnAsync()
    {
        var lesung = new AngehalteneLesung(seite);
        await lesung.StarteAsync();
        return lesung;
    }

    // Wortlaut des Artboards D0007 (#info-leer); wer nicht bearbeiten darf, liest nur den ersten Satz.
    private const string LeerzustandMitBearbeiten = "Noch kein Text. „Bearbeiten“ füllt den Bereich — oder ein Skript setzt ihn über die API.";
    private const string LeerzustandNurLesen = "Noch kein Text.";

    public async Task ZeigtDenLeerenBereichAsync(bool darfBearbeiten)
    {
        var wortlaut = darfBearbeiten ? LeerzustandMitBearbeiten : LeerzustandNurLesen;
        await Assertions.Expect(Bereich.Locator("#info-inhalt")).ToHaveTextAsync(wortlaut);
        await Assertions.Expect(Knopf).ToHaveAccessibleNameAsync("Info");
    }

    public Task BleibtAusgeblendetAsync() => Assertions.Expect(Knopf).ToHaveAttributeAsync("aria-expanded", "false");

    public Task WarteAufWeckrufanzeigeAsync(bool istAusgeblendet, string text) => seite.EvaluateAsync("""
        ({istAusgeblendet, text}) => new Promise(aufgeloest => {
            const beobachter = new MutationObserver(pruefe);
            beobachter.observe(document.body, {subtree:true, childList:true, attributes:true, characterData:true});
            function pruefe() {
                const knopf = document.getElementById("info-knopf");
                const bereich = document.getElementById("info-bereich");
                const angekommen = istAusgeblendet
                    ? bereich.hidden && knopf.getAttribute("aria-label") === "Info, Text vorhanden"
                    : !bereich.hidden && document.getElementById("info-inhalt").textContent.includes(text)
                        && document.getElementById("info-fuss").textContent.includes("st · ");
                if (!angekommen) return;
                beobachter.disconnect();
                aufgeloest();
            }
            pruefe();
        })
        """, new { istAusgeblendet, text });

    public async Task<InfoSeitenbeobachtung> BeobachteNachlesenAsync()
    {
        var beobachtung = new InfoSeitenbeobachtung(seite);
        await Assertions.Expect(Knopf).ToHaveAccessibleNameAsync("Info");
        return beobachtung;
    }

    public async Task ZeigtLivehinweisUndBehaeltEntwurfAsync(string entwurf)
    {
        var hinweis = Bereich.Locator("#info-live-hinweis");
        await Assertions.Expect(hinweis).ToContainTextAsync(new System.Text.RegularExpressions.Regex(@"Inzwischen geändert von mi · .*\d{1,2}:\d{2}"));
        await Assertions.Expect(hinweis).ToContainTextAsync("Dein Entwurf bleibt stehen.");
        await Assertions.Expect(Feld).ToHaveValueAsync(entwurf);
        await Assertions.Expect(Feld).ToBeFocusedAsync();
    }

    public async Task LadeNeuenTextUndPruefeKopieAsync(string neuerText, string entwurf)
    {
        await Bereich.GetByRole(AriaRole.Button, new() { Name = "Neuen Text laden", Exact = true }).ClickAsync();
        await Assertions.Expect(Feld).ToHaveValueAsync(neuerText);
        var kopie = Bereich.GetByRole(AriaRole.Group, new() { Name = "Dein Entwurf (Kopie)" });
        await Assertions.Expect(kopie).ToContainTextAsync(entwurf);
        await kopie.GetByRole(AriaRole.Button, new() { Name = "Kopie verwerfen", Exact = true }).ClickAsync();
        await Assertions.Expect(kopie).ToBeHiddenAsync();
    }

    public async Task SpeichereEigeneFassungNachTaktpauseAsync(string entwurf)
    {
        // Der vorangegangene API-Schreibvorgang reserviert den Takt für eine Sekunde.
        await Task.Delay(TimeSpan.FromSeconds(1));
        await Bereich.GetByRole(AriaRole.Button, new() { Name = "Meine Fassung speichern", Exact = true }).ClickAsync();
        await Assertions.Expect(Feld).ToBeHiddenAsync();
        await ZeigtTextAsync(entwurf);
    }

    public async Task PruefeZaehlerUndVerwirfEntwurfAsync(bool mitEscape)
    {
        await BeginneEntwurfAsync("😀");
        await Assertions.Expect(Bereich.Locator("#info-zaehler")).ToHaveTextAsync("1 / 10 000 Zeichen");
        var langerText = new string('a', 10_000) + "😀";
        await Feld.FillAsync(langerText);
        await Assertions.Expect(Feld).ToHaveValueAsync(langerText);
        if (mitEscape)
        {
            await Feld.PressAsync("Escape");
        }
        else
        {
            await Bereich.GetByRole(AriaRole.Button, new() { Name = "Abbrechen", Exact = true }).ClickAsync();
        }

        await Assertions.Expect(Feld).ToBeHiddenAsync();
    }

    public async Task WennSitzungBeimSpeichernFehltDannErscheintAnmeldungAsync(string entwurf)
    {
        await WeiseSpeichernAbAsync(401, "{}",
            () => SetzeTextAsync(entwurf),
            async () =>
            {
                await Assertions.Expect(seite.GetByRole(AriaRole.Button, new() { Name = "Anmelden", Exact = true })).ToBeVisibleAsync();
                await Assertions.Expect(Bereich).ToBeHiddenAsync();
            });
    }

    public Task SpeichereMitKonfliktAsync() =>
        WeiseSpeichernAbAsync(409, """{"fehler":"info.veraltet"}""", SpeichereAsync,
            () => Assertions.Expect(Bereich.GetByRole(AriaRole.Alert)).ToContainTextAsync("Der Text wurde inzwischen geändert."));

    private async Task WeiseSpeichernAbAsync(int status, string rumpf, Func<Task> speichere, Func<Task> pruefe)
    {
        const string pfad = "**/api/boards/*/info";
        async Task WeiseAbAsync(IRoute anfrage)
        {
            if (anfrage.Request.Method == "PUT")
            {
                await anfrage.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = rumpf });
                return;
            }

            await anfrage.ContinueAsync();
        }

        await seite.RouteAsync(pfad, WeiseAbAsync);
        try
        {
            await speichere();
            await pruefe();
        }
        finally
        {
            await seite.UnrouteAsync(pfad, WeiseAbAsync);
        }
    }
}

internal sealed class InfoSeitenbeobachtung : IDisposable
{
    private readonly IPage _seite;
    private int _lesungen;
    private int _neuladungen;

    public InfoSeitenbeobachtung(IPage seite)
    {
        _seite = seite;
        seite.Request += ZaehleAnfrage;
        seite.FrameNavigated += ZaehleNavigation;
    }

    public int Lesungen => Volatile.Read(ref _lesungen);
    public int Neuladungen => Volatile.Read(ref _neuladungen);

    public void Dispose()
    {
        _seite.Request -= ZaehleAnfrage;
        _seite.FrameNavigated -= ZaehleNavigation;
    }

    private void ZaehleAnfrage(object? sender, IRequest anfrage)
    {
        if (anfrage.Method == "GET" && new Uri(anfrage.Url).AbsolutePath.EndsWith("/info", StringComparison.Ordinal))
        {
            Interlocked.Increment(ref _lesungen);
        }
    }

    private void ZaehleNavigation(object? sender, IFrame rahmen)
    {
        if (rahmen == _seite.MainFrame)
        {
            Interlocked.Increment(ref _neuladungen);
        }
    }
}

internal sealed class AngehalteneLesung(IPage seite) : IAsyncDisposable
{
    private const string Pfad = "**/api/boards/*/info";
    private const string VeralteterStand = """{"text":"Alter Stand","version":1,"geaendertAm":"2026-12-01T00:00:00+00:00","geaendertVon":{"kuerzel":"mi","name":"mi"}}""";
    private readonly TaskCompletionSource _angehalten = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _freigabe = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _lesungen;

    public Task Angehalten => _angehalten.Task;

    public Task StarteAsync() => seite.RouteAsync(Pfad, FangeAsync);

    public void GibFrei() => _freigabe.TrySetResult();

    public async ValueTask DisposeAsync()
    {
        _freigabe.TrySetResult();
        await seite.UnrouteAsync(Pfad, FangeAsync);
    }

    private async Task FangeAsync(IRoute anfrage)
    {
        var istErsteLesung = anfrage.Request.Method == "GET" && Interlocked.Increment(ref _lesungen) == 1;
        if (!istErsteLesung)
        {
            await anfrage.ContinueAsync();
            return;
        }

        _angehalten.TrySetResult();
        await _freigabe.Task;
        await anfrage.FulfillAsync(new() { Status = 200, ContentType = "application/json", Body = VeralteterStand });
    }
}
