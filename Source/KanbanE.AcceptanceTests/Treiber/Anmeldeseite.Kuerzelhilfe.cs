using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    private ILocator Hilfe => _seite.GetByRole(AriaRole.Dialog, new() { Name = "Tastenkürzel", Exact = true });
    private ILocator Konto => _seite.Locator("#kontoknopf");

    public async Task PruefeGesperrteHilfeAsync()
    {
        await _seite.Keyboard.PressAsync("?");
        await Expect(Hilfe).ToHaveCountAsync(0);
        await Expect(_seite.Locator("#kuerzelhilfe-oeffnen")).ToBeHiddenAsync();
    }

    public async Task PruefeBoardhilfeAsync(string person)
    {
        var ueberall = new List<string> { "b", "g dann b", "g dann p" };
        if (person == "sa") ueberall.Add("g dann e");
        ueberall.Add("?");
        string[] hier = [];
        if (person != "jb") hier = ["n"];
        await Konto.FocusAsync();
        await PruefeHilfeAsync("Board", hier, ueberall.ToArray());
        await Expect(Konto).ToBeFocusedAsync();
        await PruefeSchmaleHilfeAsync();
        if (person != "jb")
        {
            await _seite.Keyboard.PressAsync("n");
            await Expect(_seite.Locator("#aufgabe-neu[open]")).ToHaveCountAsync(1);
            await _seite.Keyboard.PressAsync("Escape");
            await Expect(_seite.Locator("#aufgabe-neu")).ToBeHiddenAsync();
        }
        await PruefeUmschalterAsync();
        await PruefeBoardfolgenAsync(ueberall);
    }

    private async Task PruefeSchmaleHilfeAsync()
    {
        foreach (var breite in new[] { 360, 320, 180, 160 })
        {
            await _seite.SetViewportSizeAsync(breite, 540);
            await _seite.Keyboard.PressAsync("?");
            await Expect(Hilfe).ToBeVisibleAsync();
            Assert.That(await Hilfe.EvaluateAsync<bool>("d => d.scrollWidth <= d.clientWidth && d.offsetWidth <= innerWidth"), Is.True);
            await _seite.Keyboard.PressAsync("?");
            await Expect(Konto).ToBeFocusedAsync();
        }
        await _seite.SetViewportSizeAsync(1120, 800);
    }

    private async Task PruefeBoardfolgenAsync(List<string> ueberall)
    {
        foreach (var taste in ueberall.Where(k => k.StartsWith("g dann ")))
        {
            await HilfefolgeAsync(taste[^1].ToString());
            var ziel = taste[^1] switch { 'b' => "#/boards", 'p' => "#/benutzer", 'e' => "#/board/entwicklung/allgemein", _ => throw new InvalidOperationException() };
            await _seite.WaitForURLAsync("**/" + ziel);
            await ZeigeEntwicklungFuerNavigationAsync();
            await Konto.FocusAsync();
        }
    }

    private async Task PruefeHilfeAsync(string ort, string[] hier, string[] ueberall)
    {
        await Expect(Hilfe).ToHaveCountAsync(0);
        await _seite.Keyboard.PressAsync("?");
        await Expect(Hilfe).ToHaveCountAsync(1);
        await Expect(Hilfe.Locator("h2")).ToBeFocusedAsync();
        await Expect(Hilfe.Locator("header p")).ToHaveTextAsync(ort);
        await Expect(Hilfe.Locator("[aria-live], [role=status]")).ToHaveCountAsync(0);
        var gruppen = new List<string>();
        if (hier.Length > 0) gruppen.Add("Hier");
        gruppen.Add("Überall");
        await Expect(Hilfe.Locator("h3")).ToHaveTextAsync(gruppen);
        await Expect(Hilfe.Locator("li .tasten")).ToHaveTextAsync(hier.Concat(ueberall));
        await Expect(Hilfe.Locator("ul").Last.Locator(".tasten")).ToHaveTextAsync(ueberall);
        await _seite.Keyboard.PressAsync("Tab");
        await Expect(Hilfe.GetByRole(AriaRole.Switch)).ToBeFocusedAsync();
        await _seite.Keyboard.PressAsync("Tab");
        await Expect(Hilfe.GetByRole(AriaRole.Button, new() { Name = "Schließen" })).ToBeFocusedAsync();
        await _seite.Keyboard.PressAsync("Escape");
        await Expect(Hilfe).ToHaveCountAsync(0);
        foreach (var taste in new[] { "t", "m", "a", "e", "b", "s", "k", "n" }.Except(hier).Except(ueberall))
        {
            var vorher = _seite.Url;
            await _seite.EvaluateAsync("() => { window.verbraucht = true; window.addEventListener('keydown', e => window.verbraucht = e.defaultPrevented, {once:true}); }");
            await _seite.Keyboard.PressAsync(taste);
            Assert.That(_seite.Url, Is.EqualTo(vorher));
            Assert.That(await _seite.EvaluateAsync<bool>("verbraucht"), Is.False, taste);
            await Expect(_seite.Locator("#board-popover:visible, #aufgabe-neu[open], input:focus, textarea:focus, #aufgabe-felder-titelfeld, #aufgabe-beschreibung-feld")).ToHaveCountAsync(0);
        }
    }

    private async Task PruefeUmschalterAsync()
    {
        await Konto.FocusAsync();
        await _seite.Keyboard.PressAsync("b");
        await Expect(_seite.Locator("#board-popover")).ToBeVisibleAsync();
        await PruefeFragezeichenImFeldAsync("#board-suche");
        await _seite.Keyboard.PressAsync("Escape");
        await Expect(_seite.Locator("#board-popover")).ToBeHiddenAsync();
    }

    private async Task PruefeFragezeichenImFeldAsync(string auswahl)
    {
        var feld = _seite.Locator(auswahl);
        await feld.PressAsync("?");
        await Expect(feld).ToHaveValueAsync("?");
        await Expect(Hilfe).ToHaveCountAsync(0);
        await feld.FillAsync("");
    }

    private async Task HilfefolgeAsync(string ziel)
    {
        await _seite.Keyboard.PressAsync("g");
        await Expect(_seite.Locator("#folgemarke")).ToBeVisibleAsync();
        await _seite.EvaluateAsync("() => { window.verbraucht = false; window.addEventListener('keydown', e => window.verbraucht = e.defaultPrevented, {once:true}); }");
        await _seite.Keyboard.PressAsync(ziel);
        Assert.That(await _seite.EvaluateAsync<bool>("verbraucht"), Is.True, ziel);
        await Expect(_seite.Locator("#folgemarke")).ToBeHiddenAsync();
    }

    public async Task PruefeHilfeAufBenutzerAsync(bool verwaltet)
    {
        await Konto.FocusAsync();
        await HilfefolgeAsync("p");
        await Expect(_seite.Locator("#personen")).ToBeVisibleAsync();
        await Konto.FocusAsync();
        var ueberall = new List<string> { "b", "g dann b", "g dann p" };
        if (verwaltet) ueberall.Add("g dann e");
        ueberall.Add("?");
        await PruefeHilfeAsync("Diese Seite", [], ueberall.ToArray());
        await PruefeFragezeichenImFeldAsync("#personen-suchfeld");
        await PruefeUmschalterAsync();
        await HilfefolgeAsync("p");
        await Expect(_seite.Locator("#personen")).ToBeVisibleAsync();
        if (verwaltet)
        {
            await HilfefolgeAsync("e");
            await Expect(Boardtitelfeld).ToHaveValueAsync("Entwicklung");
            await Konto.FocusAsync();
            await HilfefolgeAsync("p");
            await Expect(_seite.Locator("#personen")).ToBeVisibleAsync();
            await Konto.FocusAsync();
        }
        await HilfefolgeAsync("b");
        await Expect(_seite.Locator("#boards-seite")).ToBeVisibleAsync();
    }

    public async Task PruefeHilfeImKontomenueAsync()
    {
        await _seite.SetViewportSizeAsync(360, 720);
        foreach (var perEnter in new[] { false, true })
        {
            await Konto.ClickAsync();
            var eintrag = _seite.GetByRole(AriaRole.Menuitem, new() { Name = "Tastenkürzel, Kürzel ?" });
            await Expect(eintrag).ToBeVisibleAsync();
            await Expect(_seite.Locator("#anzeige-oeffnen + #kuerzelhilfe-oeffnen + #abmelden")).ToBeVisibleAsync();
            await Expect(eintrag.Locator("kbd[aria-hidden=true]")).ToHaveTextAsync("?");
            if (perEnter) await eintrag.PressAsync("Enter");
            else await eintrag.ClickAsync();
            await Expect(Hilfe.GetByRole(AriaRole.Switch)).ToBeFocusedAsync();
            await Expect(Hilfe.Locator("header p")).ToHaveTextAsync("Board");
            await Expect(Hilfe.Locator("ul").First.Locator(".tasten")).ToHaveTextAsync("n");
            await Hilfe.GetByRole(AriaRole.Button).ClickAsync();
            await Expect(Konto).ToBeFocusedAsync();
        }
    }

    public async Task PruefeFensterhilfeAsync(string person)
    {
        var schliessen = _seite.Locator("#aufgabe-fenster-schliessen");
        await schliessen.FocusAsync();
        var schreibaufrufe = 0;
        _seite.Request += (_, anfrage) =>
        {
            var schreibt = anfrage.Url.Contains("/api/aufgaben/") && anfrage.Method != "GET";
            if (schreibt) Interlocked.Increment(ref schreibaufrufe);
        };
        string[] hier = [];
        if (person != "jb") hier = ["e", "b", "s", "k", "m"];
        await PruefeHilfeAsync("Aufgabenfenster", hier, ["?"]);
        await Expect(schliessen).ToBeFocusedAsync();
        Assert.That(await _seite.EvaluateAsync<string[]>("kanbanE.tasten.liste('aufgabe-fenster').map(e => e.kombination)"), Is.EquivalentTo(hier));
        if (person != "jb")
        {
            await PruefeEingabekuerzelAsync();
            await schliessen.FocusAsync();
            Assert.That(schreibaufrufe, Is.Zero);
            await PruefeSelbstzuweisungAsync(person);
            Assert.That(schreibaufrufe, Is.EqualTo(3));
        }
        else Assert.That(schreibaufrufe, Is.Zero);
        await schliessen.FocusAsync();
        await _seite.Keyboard.PressAsync("Escape");
        await Expect(_seite.Locator("#aufgabe-fenster")).ToBeHiddenAsync();
    }

    private async Task PruefeEingabekuerzelAsync()
    {
        await _seite.Keyboard.PressAsync("e");
        var titel = _seite.Locator("#aufgabe-felder-titelfeld");
        await Expect(titel).ToBeFocusedAsync();
        await _seite.Keyboard.PressAsync("e");
        await Expect(titel).ToHaveValueAsync("e");
        await _seite.Keyboard.PressAsync("Escape");
        await Expect(titel).ToHaveCountAsync(0);
        foreach (var (taste, feld) in new[] { ("b", "beschreibung-feld"), ("s", "teilaufgaben-eingabe"), ("k", "kommentare-feld") })
        {
            await _seite.GetByRole(AriaRole.Tab, new() { Name = "Verlauf" }).ClickAsync();
            await _seite.Keyboard.PressAsync(taste);
            await Expect(_seite.Locator("#aufgabe-" + feld)).ToBeFocusedAsync();
            if (taste == "b") await _seite.Keyboard.PressAsync("Escape");
        }
        await PruefeFragezeichenImFeldAsync("#aufgabe-kommentare-feld");
    }

    private async Task PruefeSelbstzuweisungAsync(string person)
    {
        var chip = _seite.Locator(".zst-chip .person-kuerzel");
        var karte = _seite.Locator("#board-bereich .zust");
        await Expect(chip).ToHaveCountAsync(0);
        await Expect(karte).ToHaveCountAsync(0);
        var angekommen = new TaskCompletionSource();
        var freigabe = new TaskCompletionSource();
        const string weg = "**/api/aufgaben/*/zustaendige/*";
        await _seite.RouteAsync(weg, async route =>
        {
            angekommen.TrySetResult();
            await freigabe.Task;
            await route.ContinueAsync();
        });
        try
        {
            await _seite.Keyboard.PressAsync("m");
            await angekommen.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await _seite.Keyboard.PressAsync("m");
            await Expect(chip).ToHaveCountAsync(0);
        }
        finally { freigabe.TrySetResult(); }
        await Expect(chip).ToHaveCountAsync(1);
        await Expect(chip).ToHaveTextAsync(person);
        await Expect(karte).ToHaveTextAsync(person);
        await _seite.Keyboard.PressAsync("m");
        await Expect(chip).ToHaveCountAsync(0);
        await Expect(karte).ToHaveCountAsync(0);
        await _seite.RouteAsync(weg, route => route.FulfillAsync(new() { Status = 400, ContentType = "application/json", Body = "{\"fehler\":\"zustaendige.zu-viele\"}" }));
        await _seite.Keyboard.PressAsync("m");
        await Expect(_seite.Locator("#zst-meldung")).ToHaveTextAsync("Höchstens 20 Zuständige.");
        await Expect(chip).ToHaveCountAsync(0);
    }

    public async Task PruefeHilfetexteAsync()
    {
        await _seite.EvaluateAsync("() => document.body.appendChild(document.createElement('button')).focus()");
        await _seite.Keyboard.PressAsync("?");
        await Expect(Hilfe).ToHaveCountAsync(1);
        await _seite.EvaluateAsync("() => document.body.lastElementChild.remove()");
        await _seite.Keyboard.PressAsync("Escape");
        await Expect(_seite.Locator("main")).ToBeFocusedAsync();
        await _seite.EvaluateAsync("""
            () => {
              kanbanE.tasten.geltende = () => ({titel:'Board', eintraege:[{quelle:'ueberall', text:'<b>x</b>', kombination:'g p'}]});
              kanbanE.kuerzelhilfe?.oeffne();
            }
            """);
        await Expect(Hilfe.Locator("li")).ToHaveAccessibleNameAsync("<b>x</b>, Kürzel g dann p");
        await Expect(Hilfe.Locator("li b")).ToHaveCountAsync(0);
        await Expect(Hilfe.Locator("kbd[aria-hidden=true]")).ToHaveTextAsync(new[] { "g", "p" });
        await Hilfe.GetByRole(AriaRole.Button).ClickAsync();
        await _seite.EvaluateAsync("() => { kanbanE.tasten.geltende = () => ({titel:'Board', eintraege:null}); kanbanE.kuerzelhilfe.oeffne(); }");
        await Expect(Hilfe).ToContainTextAsync("Die Kürzel konnten nicht angezeigt werden.");
        await Hilfe.GetByRole(AriaRole.Button).ClickAsync();
        await Expect(Hilfe).ToHaveCountAsync(0);
    }

    public async Task PruefeProbeabschnittAsync()
    {
        await _seite.EvaluateAsync("""
            () => {
              window.anzahl = 0;
              window.erlaubt = true;
              window.probe = {name:'probe', reihenfolge:99, zeige(){}, vergiss(){}, kuerzel:{taste:'y', text:'Probe', aktion:()=>anzahl++, angeboten:()=>erlaubt}};
              kanbanE.aufgabenfenster.abschnitt(probe);
            }
            """);
        const string angeboten = "kanbanE.tasten.liste('aufgabe-fenster').some(e => e.kombination === 'y')";
        Assert.That(await _seite.EvaluateAsync<bool>(angeboten), Is.True);
        Assert.ThrowsAsync<PlaywrightException>(() => _seite.EvaluateAsync("kanbanE.aufgabenfenster.abschnitt(probe)"));
        await _seite.Keyboard.PressAsync("y");
        Assert.That(await _seite.EvaluateAsync<int>("anzahl"), Is.EqualTo(1));
        await _seite.Locator("#aufgabe-kommentare-feld").PressAsync("y");
        await Expect(_seite.Locator("#aufgabe-kommentare-feld")).ToHaveValueAsync("y");
        await _seite.Locator("#aufgabe-kommentare-feld").FillAsync("");
        await _seite.Locator("#aufgabe-fenster-schliessen").FocusAsync();
        await _seite.Locator("#aufgabe-fenster-schliessen").DispatchEventAsync("keydown", new { key = "y", repeat = true });
        await _seite.EvaluateAsync("erlaubt = false");
        Assert.That(await _seite.EvaluateAsync<bool>(angeboten), Is.False);
        await _seite.Keyboard.PressAsync("y");
        await _seite.EvaluateAsync("erlaubt = true");
        await _seite.Keyboard.PressAsync("Escape");
        await Expect(_seite.Locator("#aufgabe-fenster")).ToBeHiddenAsync();
        await _seite.Keyboard.PressAsync("y");
        Assert.That(await _seite.EvaluateAsync<int>("anzahl"), Is.EqualTo(1));
    }

    public async Task PruefeFenstertastenNachRechtAsync(bool darfSchreiben)
    {
        await Aufgabenfenster.KlickeKarteAsync("Login reparieren");
        await Expect(_seite.Locator("#zst-titel")).ToBeVisibleAsync();
        var anzahl = 0;
        _seite.Request += (_, anfrage) =>
        {
            var schreibt = anfrage.Url.Contains("/api/aufgaben/") && anfrage.Method != "GET";
            if (schreibt) Interlocked.Increment(ref anzahl);
        };
        if (darfSchreiben)
        {
            await _seite.Keyboard.PressAsync("m");
            await Expect(_seite.Locator(".zst-chip .person-kuerzel")).ToHaveTextAsync("mi");
            Assert.That(anzahl, Is.EqualTo(1));
            return;
        }
        foreach (var taste in new[] { "e", "b", "s", "k", "m" })
        {
            await _seite.Keyboard.PressAsync(taste);
            await Expect(_seite.Locator("#aufgabe-fenster input:visible, #aufgabe-fenster textarea:visible, .zst-chip")).ToHaveCountAsync(0);
        }
        Assert.That(await _seite.EvaluateAsync<int>("kanbanE.tasten.liste('aufgabe-fenster').length"), Is.Zero);
        Assert.That(anzahl, Is.Zero);
    }
}
