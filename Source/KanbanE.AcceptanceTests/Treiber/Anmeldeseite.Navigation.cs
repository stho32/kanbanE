using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    public async Task PruefeGesperrteNavigationAsync()
    {
        await Expect(_seite.Locator("#hauptnavigation")).ToBeHiddenAsync();
        await _seite.EvaluateAsync("() => document.activeElement.blur()");
        await PruefeUnwirksameKuerzelAsync();
    }

    public async Task PruefeUnwirksameKuerzelAsync()
    {
        var vorher = _seite.Url;
        await _seite.Keyboard.PressAsync("g");
        await Expect(_seite.Locator("#folgemarke")).ToBeHiddenAsync();
        await _seite.Keyboard.PressAsync("p");
        await _seite.Keyboard.PressAsync("b");
        await Expect(_seite.Locator("#board-popover")).ToBeHiddenAsync();
        Assert.That(_seite.Url, Is.EqualTo(vorher));
    }

    public async Task ZeigeEntwicklungFuerNavigationAsync()
    {
        await Boardsicht.WechsleZurAdresseAsync("#/board/entwicklung");
        await Boardsicht.ZeigtTitelAsync("Entwicklung");
    }

    public async Task PruefeSeitenkuerzelAsync(bool verwaltet, bool kenntBoard)
    {
        var umschalter = _seite.Locator("#board-umschalter");
        await Expect(umschalter).ToBeVisibleAsync();
        await umschalter.FocusAsync();
        var ort = "";
        if (kenntBoard) ort = "board";
        var hilfe = await _seite.EvaluateAsync<string[]>("ort => kanbanE.tasten.liste(ort).map(e => e.kombination).filter(k => k === 'b' || k.startsWith('g '))", ort);
        var erlaubt = new List<string> { "b", "g b", "g p" };
        if (verwaltet) erlaubt.Add("g e");
        Assert.That(hilfe, Is.EquivalentTo(erlaubt));
        await Expect(umschalter).ToHaveAttributeAsync("aria-keyshortcuts", "b");
        await _seite.EvaluateAsync("() => { window.wechsel = 0; addEventListener('hashchange', () => window.wechsel++); }");
        foreach (var taste in new[] { "a", "s", "z", "v", "d", "u", "w", "f", "o", "e" })
        {
            if (taste == "e" && verwaltet) continue;
            await FolgeAsync(taste);
            Assert.That(await WechselzahlAsync(), Is.Zero, taste);
        }
        await _seite.Keyboard.PressAsync("g");
        var marke = _seite.Locator("#hauptnavigation #folgemarke");
        await Expect(marke).ToBeVisibleAsync();
        Assert.That(await marke.EvaluateAsync<bool>("e => !e.closest('[aria-live],[role=status],[role=alert],[role=log]')"), Is.True);
        await _seite.Keyboard.PressAsync("p");
        await Expect(marke).ToBeHiddenAsync();
        await Expect(_seite.Locator("#personen-titel")).ToBeVisibleAsync();
        Assert.That(await WechselzahlAsync(), Is.EqualTo(1));
        await _seite.Keyboard.PressAsync("b");
        await Expect(_seite.Locator("#board-popover")).ToBeVisibleAsync();
        await _seite.Keyboard.PressAsync("Escape");
        await FolgeAsync("b");
        await Expect(_seite.Locator("#boards-titel")).ToBeVisibleAsync();
        var suche = _seite.Locator("#boards-suche");
        await suche.FocusAsync();
        await FolgeAsync("p");
        await Expect(suche).ToHaveValueAsync("gp");
        await Expect(_seite.Locator("#boards-titel")).ToBeVisibleAsync();
        if (!verwaltet) return;
        await umschalter.FocusAsync();
        await FolgeAsync("e");
        await Expect(Boardtitelfeld).ToHaveValueAsync("Entwicklung");
    }

    public async Task PruefeBOhneUmschalterAufInstanzseitenAsync(IEnumerable<string> adressen)
    {
        var umschalter = _seite.Locator("#board-umschalter");
        foreach (var adresse in adressen)
        {
            await Boardsicht.WechsleZurAdresseAsync(adresse);
            await Expect(_seite.Locator("#instanz-signale .signale-navigation [aria-current=page]")).ToHaveAttributeAsync("href", adresse);
            await Expect(_seite.Locator("#board-wahl")).ToBeHiddenAsync();
            await _seite.EvaluateAsync("() => document.activeElement.blur()");
            await _seite.Keyboard.PressAsync("b");
            Assert.That(await _seite.EvaluateAsync<bool>("() => document.getElementById('board-popover').hidden"), Is.True, adresse);
            Assert.That(await umschalter.GetAttributeAsync("aria-expanded"), Is.Not.EqualTo("true"), adresse);
            await FolgeAsync("p");
            await Expect(_seite.Locator("#personen-titel")).ToBeVisibleAsync();
            Assert.That(_seite.Url, Does.EndWith("#/benutzer"), adresse);
        }
        await Boardsicht.WechsleZurAdresseAsync("#/boards");
        await Expect(_seite.Locator("#boards-titel")).ToBeVisibleAsync();
        await _seite.EvaluateAsync("() => document.activeElement.blur()");
        await _seite.Keyboard.PressAsync("b");
        await Expect(_seite.Locator("#board-popover")).ToBeVisibleAsync();
        await _seite.Keyboard.PressAsync("Escape");
        await Expect(_seite.Locator("#board-popover")).ToBeHiddenAsync();
    }

    public async Task PruefeEinrichtenNachNeuladenAsync(string seite)
    {
        await Boardsicht.WechsleZurAdresseAsync("#/board/entwicklung/" + seite);
        await NeuLadenAsync();
        await Expect(_seite.Locator("span[aria-current=page]")).ToBeVisibleAsync();
        await BereiteEinrichtenVorAsync("Menü");
        await Expect(_seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einrichten, Kürzel g dann e" })).ToBeVisibleAsync();
        await _seite.Keyboard.PressAsync("Escape");
        await FolgeAsync("p");
        await Expect(_seite.Locator("#personen-titel")).ToBeVisibleAsync();
        await FolgeAsync("e");
        await Expect(Boardtitelfeld).ToHaveValueAsync("Entwicklung");
    }

    public async Task PruefeKeinEinrichtenNachNeuladenDerRechteseiteAsync()
    {
        await Boardsicht.WechsleZurAdresseAsync("#/board/entwicklung/rechte");
        await NeuLadenAsync();
        await Expect(_seite.Locator("#rechte-sperre-titel")).ToBeVisibleAsync();
        await BereiteEinrichtenVorAsync("Menü");
        await Expect(_seite.GetByRole(AriaRole.Menuitem, new() { Name = "Benutzer, Kürzel g dann p" })).ToBeVisibleAsync();
        await Expect(_seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einrichten, Kürzel g dann e" })).ToHaveCountAsync(0);
        await _seite.Keyboard.PressAsync("Escape");
        var vorher = _seite.Url;
        await FolgeAsync("e");
        Assert.That(_seite.Url, Is.EqualTo(vorher));
    }

    // Nacharbeit #301 (Code-Review B2): die Rechte-Seite räumt beim Verwerfen nur ihre eigenen Verweise; „Board“ im Kopf behält Ziel und Wirkung — im breiten Kopf als Verweis,
    // im schmalen Menü als Eintrag mit Adresse (ein Eintrag ohne Adresse wäre ein Knopf ohne Aktion und löste eine Ausnahme der Seite aus).
    public async Task PruefeDassBoardImKopfNachDerRechteseiteWirktAsync(int breite)
    {
        await Rechte.StellBreiteEinAsync(breite);
        await Boardsicht.WechsleZurAdresseAsync("#/board/entwicklung/rechte");
        await Expect(Rechte.Titel).ToBeVisibleAsync();
        var vorher = _seite.Url;
        if (breite >= 600)
        {
            await Expect(_seite.Locator("#zum-board")).ToHaveAttributeAsync("href", "#/");
            await _seite.Locator("#zum-board").ClickAsync();
        }
        else
        {
            await _seite.GetByRole(AriaRole.Button, new() { Name = "Menü", Exact = true }).ClickAsync();
            await _seite.GetByRole(AriaRole.Menuitem, new() { Name = "Board", Exact = true }).ClickAsync();
        }

        await Expect(_seite).Not.ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/rechte$"));
        Assert.That(_seite.Url, Is.Not.EqualTo(vorher));
        Assert.That(Konsolenfehler, Is.Empty);
    }

    private Task<int> WechselzahlAsync() => _seite.EvaluateAsync<int>("() => window.wechsel");

    private async Task FolgeAsync(string taste)
    {
        await _seite.Keyboard.PressAsync("g");
        await _seite.Keyboard.PressAsync(taste);
    }

    public async Task PruefeHauptmenueAsync(bool verwaltet, bool kenntBoard)
    {
        await Expect(_seite.Locator("#kontomenue [href='#/benutzer'], header [href$='/allgemein']")).ToHaveCountAsync(0);
        var namen = new List<string> { "Alle Boards, Kürzel g dann b", "Benutzer, Kürzel g dann p" };
        if (verwaltet) namen.Add("Einrichten, Kürzel g dann e");
        foreach (var breite in new[] { 1120, 360, 320, 600 })
        {
            await Rechte.StellBreiteEinAsync(breite);
            var klein = breite < 600;
            var name = "Mehr";
            if (klein) name = "Menü";
            var knopf = _seite.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
            await Expect(knopf).ToHaveAttributeAsync("aria-haspopup", "menu");
            if (klein)
            {
                await Expect(knopf).ToHaveTextAsync("≡");
                Assert.That(await knopf.EvaluateAsync<bool>("e => e.offsetWidth >= 44 && e.offsetHeight >= 44"), Is.True);
            }
            await knopf.PressAsync("Enter");
            var erwartet = new List<string>();
            if (klein)
            {
                erwartet.Add("Board");
                if (verwaltet) erwartet.Add("Rechte");
                if (kenntBoard) erwartet.Add("Info");
            }
            erwartet.AddRange(namen);
            var eintraege = _seite.Locator("#aktionsmenue [role=menuitem]");
            await Expect(eintraege).ToHaveCountAsync(erwartet.Count);
            await Expect(eintraege.First).ToBeFocusedAsync();
            for (var i = 0; i < erwartet.Count; i++) await Expect(eintraege.Nth(i)).ToHaveAccessibleNameAsync(erwartet[i]);
            await Expect(eintraege.Locator("kbd[aria-hidden=true]")).ToHaveCountAsync(namen.Count);
            await FolgeAsync("p");
            await _seite.Keyboard.PressAsync("b");
            await Expect(eintraege.First).ToBeFocusedAsync();
            await PruefeKeinenWaagerechtenBildlaufAsync();
            await _seite.Keyboard.PressAsync("Escape");
            await Expect(knopf).ToBeFocusedAsync();
        }
    }

    public async Task BereiteEinrichtenVorAsync(string weg)
    {
        await _seite.Locator("#mehr").FocusAsync();
        if (weg == "Menü") await _seite.Keyboard.PressAsync("Enter");
    }

    public async Task PruefeGesperrtesEinrichtenAsync(string weg)
    {
        var vorher = SchreibendeApiAnfragen();
        if (weg == "Menü") await _seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einrichten, Kürzel g dann e" }).ClickAsync();
        else await FolgeAsync("e");
        await Expect(_seite.Locator("#allgemein-zum-board")).ToBeVisibleAsync();
        await Expect(_seite.Locator("#allgemein-fehler")).ToHaveTextAsync("Du darfst den Titel dieses Boards nicht ändern.");
        await Expect(Boardtitelfeld).ToBeHiddenAsync();
        Assert.That(SchreibendeApiAnfragen(), Is.EqualTo(vorher));
    }
}
