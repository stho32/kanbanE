using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testsprache.Sitzungsende;

public enum Sitzungsausloeser
{
    AbmeldenVomBoard,
    AbmeldenUeberAlleBoards,
    Ablauf401MitteImBoard,
    WiderrufUeberDenStrom
}

public enum Spaetlesung
{
    Boardlesung,
    KommentareImAufgabenfenster
}

public enum Freigabe
{
    ZwischenEndeUndAnmeldung,
    NachDerAnmeldung
}

// I0255 (R00141, B1440/B1441): „Personal“ von mi trägt die Marker M1–M14, jb sieht nur „Entwicklung“ mit drei Karten. Die Probe führt mi über alle Seiten, die einen Marker zeigen
// (Positivkontrolle: der Scan findet jeden), löst ein Sitzungsende aus und liest danach Seite und Speicher aus; jb meldet sich ohne Neuladen im selben Tab an.
internal sealed class Zurueckgehalten
{
    private readonly TaskCompletionSource _freigabe = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _anfragen;

    public void ZaehleDieAnfrage() => Interlocked.Increment(ref _anfragen);

    public Task WarteAufFreigabeAsync() => _freigabe.Task.WaitAsync(TimeSpan.FromSeconds(60));

    public int GehalteneAnfragen => Volatile.Read(ref _anfragen);

    public async Task WarteBisEineAnfrageGehaltenWirdAsync()
    {
        for (var versuch = 0; versuch < 100 && GehalteneAnfragen == 0; versuch++)
        {
            await Task.Delay(100);
        }

        Assert.That(GehalteneAnfragen, Is.GreaterThan(0), "die Lesung wird zurückgehalten (sonst beweist der Fall nichts)");
    }

    public Task GibFreiAsync()
    {
        _freigabe.TrySetResult();
        return Task.Delay(400);
    }
}

internal sealed partial class Sitzungsendeprobe : IAsyncDisposable
{
    private const string Gast = "zqx7personalgast";
    private const string Wertname = "zqx7personal Schluessel";
    private const string Entwurf = "zqx7personal Entwurf";
    private const string NeuesPasswort = """{"neues":"Neues-Passwort-2026"}""";
    private const string AnwendungsKuerzel = "zp7";
    private static readonly IReadOnlyList<string> ErlaubteAnsagen = ["Abgemeldet. Deine Sitzung ist beendet.", "Deine Sitzung ist abgelaufen.", "Bitte melde dich erneut an."];

    // Marker M1–M14, je mit dem Text, an dem der Scan sie erkennt (alle tragen zqx7personal; die Positivkontrolle sucht je Marker seinen eigenen Text).
    private static readonly IReadOnlyDictionary<string, string> Markersatz = new Dictionary<string, string>
    {
        ["M1 Boardtitel"] = "zqx7personal",
        ["M2 Aufgabentitel"] = "zqx7personal Aufgabe",
        ["M3 Herkunft"] = "kd:zqx7personal",
        ["M4 Klassenbezeichnung"] = "zqx7personal vertraulich",
        ["M5 Spaltenname"] = "zqx7personal Spalte",
        ["M6 Info"] = "zqx7personal Info",
        ["M7 Kommentar"] = "zqx7personal Kommentar",
        ["M8 Teilaufgabe"] = "zqx7personal Teilaufgabe",
        ["M9 Termin"] = "zqx7personal Termin",
        ["M10 Person"] = Gast,
        ["M11 Anwendung"] = "zqx7personal Anwendung",
        ["M12 Schluessel"] = Wertname,
        ["M13 Entwurf"] = Entwurf,
        ["M14 Slug als Suchbegriff"] = "zqx7personal"
    };

    private readonly Sichtbarkeitswelt _welt;
    private readonly HashSet<string> _gefunden = [];
    private readonly List<string> _suchwerte = [.. Sichtbarkeit.Marker.Suchwerte];
    private Anmeldeseite? _mi;

    private Sitzungsendeprobe(Sichtbarkeitswelt welt) => _welt = welt;

    public Anmeldeseite Mi => _mi!;

    public IPage Seite => _mi!.Seite;

    public Sichtbarkeitswelt Welt => _welt;

    public static async Task<Sitzungsendeprobe> GegebenAsync()
    {
        var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true,
            umgebung: new Dictionary<string, string> { ["KANBANE_HERZSCHLAG"] = "1" });
        var probe = new Sitzungsendeprobe(welt);
        try
        {
            await probe.BaueMarkerAsync();
            probe._mi = await welt.Basis.GegebenMiImBrowserAufBoardAsync(Sichtbarkeit.Marker.Slug);
            await Sitzungsscan.InstalliereZaehlwerkAsync(probe.Seite.Context);
            await probe.Mi.NeuLadenAsync();
            return probe;
        }
        catch
        {
            await probe.DisposeAsync();
            throw;
        }
    }

    // M10 und M11, die die gemeinsame Welt nicht trägt: eine Person mit Recht auf „Personal“ und eine Anwendung, die an „Personal“ gebunden ist.
    private async Task BaueMarkerAsync()
    {
        await Benutzeranlage.LegeAnAsync(_welt.Verbindung, Gast, "zqg", "welt-passwort-4711");
        await Aufgabenbestand.GewaehreAsync(_welt.Verbindung, Sichtbarkeit.Marker.Slug, Gast, 1);
        await _welt.ReicheAsync("POST", "/api/anwendungen", new { kuerzel = AnwendungsKuerzel, name = "zqx7personal Anwendung" }, _welt.Superadmin);
        var bindung = await new AnwendungsbindungApi(_welt.Instanz).BindeAsync(Sichtbarkeit.Marker.Slug, AnwendungsKuerzel, _welt.Mi);
        Assert.That(bindung.Status, Is.InRange(200, 299), $"Aufbau: Anwendung binden: {bindung.Inhalt}");
    }

    // Der Durchgang von mi: Board, Boardübersicht, Rechte, Termine, Anwendungen, Schlüssel (mit einmal angezeigtem Wert), Umschalter mit dem Slug als Suchbegriff,
    // wieder das Board mit Info, Aufgabenfenster mit ungesendetem Kommentarentwurf. Jede Station wird abgetastet; am Ende steht fest, welche Marker der Scan gesehen hat.
    public async Task DurchlaufeAlleSeitenAlsMiAsync(bool infoOffen)
    {
        await ZeigeBoardAsync();
        await Seite.EvaluateAsync("() => window.localStorage.setItem('kanbanE.anzeige', '{\"thema\":\"dunkel\"}')");
        await TasteAsync();
        await WechsleZu("#/boards", "zqx7personal");
        await TasteAsync();
        await WechsleZu($"#/board/{Sichtbarkeit.Marker.Slug}/rechte", Gast);
        await TasteAsync();
        await WechsleZu($"#/board/{Sichtbarkeit.Marker.Slug}/termine", "zqx7personal Termin");
        await TasteAsync();
        await WechsleZu($"#/board/{Sichtbarkeit.Marker.Slug}/anwendungen", "zqx7personal Anwendung");
        await TasteAsync();
        await LegeSchluesselAnAsync();
        await TasteAsync();
        await ZeigeBoardAsync();
        await KlappeDieMarkerspalteZuUndWiederAufAsync();
        await OeffneUmschalterMitSlugAlsSuchbegriffAsync();
        await TasteAsync();
        await Seite.Keyboard.PressAsync("Escape");
        var info = new Boardinfo(Seite);
        await info.BlendeEinAsync();
        await info.ZeigtTextAsync("zqx7personal Info");
        await TasteAsync();
        if (!infoOffen)
        {
            await info.SchliesseAsync();
        }

        await OeffneAufgabeMitEntwurfAsync();
        await TasteAsync();
        await PruefeDassDieLageImSpeicherSteht();
        PruefePositivkontrolle();
    }

    // Die Lage je Gerät (Spalte, Info, ausgeblendete Teilaufgaben) steht unter Schlüsseln mit dem Slug im Browserspeicher; ohne diese Positivkontrolle sagte „0 Schlüssel“ nichts.
    private async Task KlappeDieMarkerspalteZuUndWiederAufAsync()
    {
        var auf = Seite.Locator(".spaltenlage-knopf[aria-expanded='true']").First;
        await auf.ClickAsync();
        var zu = Seite.Locator(".spaltenlage-knopf[aria-expanded='false']").First;
        await Expect(zu).ToBeVisibleAsync();
        await zu.ClickAsync();
        await Expect(Seite.Locator(".spaltenlage-knopf[aria-expanded='false']")).ToHaveCountAsync(0);
    }

    private async Task PruefeDassDieLageImSpeicherSteht()
    {
        var schluessel = await Seite.EvaluateAsync<string[]>("() => Object.keys(window.localStorage)");
        Assert.That(schluessel, Does.Contain("kanbanE.spalten." + Sichtbarkeit.Marker.Slug).And.Contain("kanbanE.info." + Sichtbarkeit.Marker.Slug)
            .And.Contain("kanbanE.teilaufgaben.ausgeblendet"), "Positivkontrolle: die Lage steht im Browserspeicher");
    }

    public async Task OeffneDasHauptmenuAlsJbAsync()
    {
        await Seite.Keyboard.PressAsync("Escape");
        var mehr = Seite.GetByRole(AriaRole.Button, new() { Name = "Mehr", Exact = true });
        await mehr.ClickAsync();
        await Expect(mehr).ToHaveAttributeAsync("aria-expanded", "true");
    }

    public async Task ZeigeBoardAsync() => await WechsleZu("#/board/" + Sichtbarkeit.Marker.Slug, "zqx7personal Aufgabe");

    private async Task WechsleZu(string hash, string sichtbarerText)
    {
        await Seite.EvaluateAsync("h => { location.hash = h; }", hash);
        await Expect(Seite.GetByText(sichtbarerText).Locator("visible=true").First).ToBeVisibleAsync();
    }

    private async Task LegeSchluesselAnAsync()
    {
        var keys = new Keymaske(Seite);
        await keys.OeffneAdresseAsync(Keymaske.Route);
        await Expect(keys.Seite).ToBeVisibleAsync();
        await keys.LegeAnAsync(Wertname);
        await Expect(keys.Schluessel).ToBeVisibleAsync();
        var wert = (await keys.Schluessel.TextContentAsync())?.Trim();
        Assert.That(wert, Is.Not.Null.And.Not.Empty, "der einmal angezeigte Wert des Schlüssels");
        _suchwerte.Add(wert!);
        Marker12Wert = wert!;
    }

    public string Marker12Wert { get; private set; } = "";

    private async Task OeffneUmschalterMitSlugAlsSuchbegriffAsync()
    {
        await Seite.Locator("#board-umschalter").ClickAsync();
        await Seite.GetByRole(AriaRole.Combobox, new() { Name = "Board suchen" }).FillAsync(Sichtbarkeit.Marker.Slug);
        await Expect(Seite.Locator("#board-optionen").GetByText("zqx7personal").Locator("visible=true").First).ToBeVisibleAsync();
    }

    private async Task OeffneAufgabeMitEntwurfAsync()
    {
        await Seite.Locator("#bahnen a.karte-link").Filter(new() { HasText = "zqx7personal Aufgabe" }).ClickAsync();
        await Expect(Seite.GetByText("zqx7personal Kommentar").Locator("visible=true").First).ToBeVisibleAsync();
        await Expect(Seite.GetByText("zqx7personal Teilaufgabe").Locator("visible=true").First).ToBeVisibleAsync();
        var ausblenden = Seite.GetByRole(AriaRole.Switch, new() { Name = "Erledigte ausblenden", Exact = true });
        await ausblenden.ClickAsync();
        await Expect(ausblenden).ToHaveAttributeAsync("aria-checked", "true");
        await Seite.Locator("#aufgabe-kommentare-feld").FillAsync(Entwurf);
    }

    // Die Stationen ohne Handlung von mi: Abmelden über das Kontomenü, nachdem ein offenes Aufgabenfenster geschlossen und sein Entwurf verworfen ist.
    public async Task SchliesseDasAufgabenfensterMitDemEntwurfAsync()
    {
        // Esc im Entwurfsfeld verwirft den Entwurf, das zweite Esc schließt das Fenster.
        for (var versuch = 0; versuch < 3; versuch++)
        {
            if (!await Seite.Locator("#aufgabe-fenster").EvaluateAsync<bool>("fenster => fenster.open"))
            {
                break;
            }

            await Seite.Keyboard.PressAsync("Escape");
            await Task.Delay(200);
        }

        await Expect(Seite.Locator("#aufgabe-fenster")).Not.ToHaveAttributeAsync("open", new Regex(".*"));
    }

    public async Task LoeseAusAsync(Sitzungsausloeser ausloeser)
    {
        await Sitzungsscan.MarkiereDasEndeAsync(Seite);
        switch (ausloeser)
        {
            case Sitzungsausloeser.AbmeldenVomBoard:
                await SchliesseDasAufgabenfensterMitDemEntwurfAsync();
                await Mi.KlickeAbmeldenAsync();
                break;
            case Sitzungsausloeser.AbmeldenUeberAlleBoards:
                await SchliesseDasAufgabenfensterMitDemEntwurfAsync();
                await WechsleZu("#/boards", "zqx7personal");
                await Mi.KlickeAbmeldenAsync();
                break;
            case Sitzungsausloeser.Ablauf401MitteImBoard:
                await Seite.Context.RouteAsync("**/api/**", async route =>
                {
                    var pfad = new Uri(route.Request.Url).AbsolutePath;
                    if (pfad.StartsWith("/api/ereignisse", StringComparison.Ordinal))
                    {
                        await route.ContinueAsync();
                        return;
                    }

                    await route.FulfillAsync(new() { Status = 401, ContentType = "application/json", Body = """{"fehler":"anmeldung.erforderlich"}""" });
                });
                await Seite.EvaluateAsync("() => { location.hash = '#/boards'; }");
                break;
            case Sitzungsausloeser.WiderrufUeberDenStrom:
                var antwort = await _welt.Instanz.SendeAsync(BenutzerverwaltungApi.SetzePasswort("mi", NeuesPasswort, _welt.Superadmin));
                Assert.That(antwort.Status, Is.InRange(200, 299), $"Widerruf: Passwort neu setzen: {antwort.Inhalt}");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(ausloeser), ausloeser, null);
        }
    }

    public async Task WarteAufDieAnmeldeseiteAsync() => await Expect(Seite.Locator("#anmelden")).ToBeVisibleAsync(new() { Timeout = 20000 });

    public async Task HebeAbfangenAufAsync()
    {
        await Seite.Context.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.Wait });
    }

    // Der Scan über Seite und Speicher: 0 Funde, Textknoten höchstens so viele wie eine frisch geladene Anmeldeseite derselben Instanz plus die Ansage.
    public async Task<IReadOnlyList<string>> BefundeAnDerAnmeldeseiteAsync(string schritt)
    {
        var befunde = (await Sitzungsscan.TasteAsync(Seite, _suchwerte)).Select(fund => $"{schritt}: Fund an {fund.Ort}: «{fund.Wert}»").ToList();
        var frisch = await FrischeAnmeldeseiteAsync();
        var jetzt = await Sitzungsscan.TextknotenAsync(Seite);
        var mehr = Sitzungsscan.Ueberschuss(frisch, jetzt).Where(eintrag => !ErlaubteAnsagen.Contains(Sitzungsscan.Text(eintrag))).ToList();
        befunde.AddRange(mehr.Select(text => $"{schritt}: Textüberschuss gegenüber der frischen Seite: «{text}»"));
        befunde.AddRange(await BefundeZumSpeicherAsync(schritt));
        var anzeige = await Seite.EvaluateAsync<string?>("() => window.localStorage.getItem('kanbanE.anzeige')");
        if (anzeige != """{"thema":"dunkel"}""")
        {
            befunde.Add($"{schritt}: kanbanE.anzeige (Thema, Gerätewahl) muss bleiben, war «{anzeige}»");
        }

        return befunde;
    }

    public async Task<IReadOnlyList<string>> BefundeAmGeladenenStandAsync(string schritt)
    {
        var befunde = (await Sitzungsscan.TasteAsync(Seite, _suchwerte)).Select(fund => $"{schritt}: Fund an {fund.Ort}: «{fund.Wert}»").ToList();
        befunde.AddRange(await BefundeZumSpeicherAsync(schritt));
        return befunde;
    }

    private async Task<IReadOnlyList<string>> BefundeZumSpeicherAsync(string schritt)
    {
        var schluessel = await Seite.EvaluateAsync<string[]>("() => Object.keys(window.localStorage)");
        return schluessel.Where(name => name.StartsWith("kanbanE.", StringComparison.Ordinal) && name != "kanbanE.anzeige")
            .Select(name => $"{schritt}: Schlüssel im Browserspeicher: {name}").ToList();
    }

    private async Task<IReadOnlyList<string>> FrischeAnmeldeseiteAsync()
    {
        await using var kontext = await Seite.Context.Browser!.NewContextAsync(new() { ViewportSize = new ViewportSize { Width = Seite.ViewportSize!.Width, Height = Seite.ViewportSize.Height } });
        var frisch = await kontext.NewPageAsync();
        await frisch.GotoAsync(Mi.Basisadresse, new() { WaitUntil = WaitUntilState.Load });
        await frisch.WaitForFunctionAsync("() => document.body.dataset.zustand === 'anmelden'");
        return await Sitzungsscan.TextknotenAsync(frisch);
    }

    public async Task<IReadOnlyList<string>> BefundeZuStroemenUndTimernAsync(string schritt)
    {
        var befunde = new List<string>();
        var stand = await Sitzungsscan.ZaehleAsync(Seite);
        if (stand.OffeneStroeme != 0)
        {
            befunde.Add($"{schritt}: {stand.OffeneStroeme} offene EventSource");
        }

        // Ausstehende Timer: keiner lädt oder zeichnet nach dem Ende; die Frist einer noch laufenden Frage (seite.js) gehört zur Anmeldeseite selbst und steht nicht auf der Liste.
        befunde.AddRange(stand.AusstehendeTimer.Select(timer => $"{schritt}: ausstehender Timer {timer}"));
        return befunde;
    }

    public async Task<int> ErzeugteStroemeSeitDemEndeAsync() => (await Sitzungsscan.ZaehleAsync(Seite)).ErzeugteStroemeSeitDemEnde;

    public async Task<Zaehlstand> StandVorDemEndeAsync() => await Sitzungsscan.ZaehleAsync(Seite);

    public async Task MeldeJbAnAsync()
    {
        await Mi.MeldeAnAsync("jb", AufgabeAnlegen.PasswortVonJb);
    }

    public async Task ErreicheEntwicklungAsync()
    {
        await Seite.EvaluateAsync("() => { location.hash = '#/board/entwicklung'; }");
        await Expect(Seite.Locator("#bahnen a.karte-link")).ToHaveCountAsync(3);
    }

    public async Task OeffneUmschalterAlsJbAsync()
    {
        await Seite.Locator("#board-umschalter").ClickAsync();
        await Expect(Seite.Locator("#board-optionen")).ToContainTextAsync("Entwicklung");
    }

    public async Task<string> SichtbarerTextAsync() => await Domscan.SichtbarerTextAsync(Seite);

    private async Task TasteAsync()
    {
        var funde = await Sitzungsscan.TasteAsync(Seite, Markersatz.Values);
        foreach (var (name, text) in Markersatz)
        {
            if (funde.Any(fund => fund.Wert == text))
            {
                _gefunden.Add(name);
            }
        }

        if (Marker12Wert.Length > 0 && (await Sitzungsscan.TasteAsync(Seite, [Marker12Wert])).Count > 0)
        {
            _gefunden.Add("M12 Wert");
        }
    }

    private void PruefePositivkontrolle()
    {
        var fehlend = Markersatz.Keys.Where(name => !_gefunden.Contains(name)).ToList();
        Assert.That(fehlend, Is.Empty, "Positivkontrolle: der Scan findet als mi jeden Marker mindestens einmal");
        Assert.That(_gefunden, Does.Contain("M12 Wert"), "Positivkontrolle: der einmal angezeigte Wert des Schlüssels steht im Dokument");
    }

    // Hält die nächste Lesung der Art zurück: die Antwort wird sofort beim Server geholt (mit dem Cookie von mi) und erst bei GibFrei an die Seite gegeben.
    public async Task<Zurueckgehalten> HalteEineLesungZurueckAsync(Spaetlesung lesung)
    {
        var gehalten = new Zurueckgehalten();
        var pfadbeginn = lesung switch
        {
            Spaetlesung.Boardlesung => "/api/boards/" + Sichtbarkeit.Marker.Slug,
            _ => "/api/aufgaben/"
        };
        var istDieLesung = (IRequest anfrage) =>
        {
            var pfad = new Uri(anfrage.Url).AbsolutePath;
            var gleicheArt = lesung == Spaetlesung.Boardlesung || pfad.EndsWith("/kommentare", StringComparison.Ordinal);
            return anfrage.Method == "GET" && pfad.StartsWith(pfadbeginn, StringComparison.Ordinal) && gleicheArt;
        };
        await Seite.Context.RouteAsync("**/api/**", async route =>
        {
            if (!istDieLesung(route.Request))
            {
                await route.ContinueAsync();
                return;
            }

            gehalten.ZaehleDieAnfrage();
            try
            {
                var antwort = await route.FetchAsync();
                await gehalten.WarteAufFreigabeAsync();
                await route.FulfillAsync(new() { Response = antwort });
            }
            catch (PlaywrightException)
            {
                // Die Seite hat die Anfrage abgebrochen (Abbruchsignal des Sitzungsendes) oder der Kontext ist weg: nichts mehr auszuliefern.
            }
        });

        switch (lesung)
        {
            case Spaetlesung.Boardlesung:
                await Seite.EvaluateAsync("() => { location.hash = '#/boards'; }");
                await Seite.EvaluateAsync("h => { location.hash = h; }", "#/board/" + Sichtbarkeit.Marker.Slug);
                break;
            default:
                await Seite.Locator("#bahnen a.karte-link").Filter(new() { HasText = "zqx7personal Aufgabe" }).ClickAsync();
                await Expect(Seite.Locator("#aufgabe-fenster")).ToHaveAttributeAsync("open", "");
                // Erst wenn die Kommentarlesung unterwegs ist, schließt der Test das Fenster: sonst fiele der Fall bei Last aus der Reihenfolge (die Lesung käme nie).
                await gehalten.WarteBisEineAnfrageGehaltenWirdAsync();
                await SchliesseDasAufgabenfensterMitDemEntwurfAsync();
                break;
        }

        await gehalten.WarteBisEineAnfrageGehaltenWirdAsync();
        return gehalten;
    }

    public async Task MeldeMiWiederAnAsync() => await Mi.MeldeAnAsync("mi", AnmeldenUndAbmelden.PasswortVonMi);

    public async ValueTask DisposeAsync()
    {
        if (_mi is not null)
        {
            await _mi.DisposeAsync();
        }

        await _welt.DisposeAsync();
    }
}
