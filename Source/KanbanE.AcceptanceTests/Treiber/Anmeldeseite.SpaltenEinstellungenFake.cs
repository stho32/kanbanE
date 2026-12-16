using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Einrichten · Spalten, Einstellungen je Spalte gegen einen verzögert antwortenden Fake (R00149 F0121, B1535, Artboard D0008 #spalten-einstellungen): Selektoren stehen nur hier.
internal sealed partial class Anmeldeseite
{
    public async Task<Einstellungsfake> FangeEinstellungenAbAsync()
    {
        var fake = new Einstellungsfake();
        await fake.InstalliereAsync(_seite);
        return fake;
    }

    public ILocator SpaltenStatus => _seite.Locator("#spalten-status");

    public ILocator SpaltenFehler => _seite.Locator("#spalten-fehler");

    // Die Zahl der Lesungen des Boards, die diese Seite seit dem Öffnen gemacht hat (jede Antwort und jeder Weckruf „spalte.*“ liest nach).
    public int Boardlesungen(string slug) => ApiAnfragen.Count(anfrage => anfrage == $"GET /api/boards/{slug}");

    // Die Meldungsplätze einer Zeile in der Reihenfolge der Felder: WIP-Grenze, Notiz, Farbe, Eigentümer, Datums-Trenner.
    public ILocator Feldmeldung(string spalte, int feld) => Spaltenzeile(spalte).Locator(".se-felder .fehler").Nth(feld);

    public ILocator Spaltenzeile(string spalte) =>
        _seite.Locator("#spalten-liste > li").Filter(new() { Has = _seite.Locator(".spalten-daten b", new() { HasTextRegex = new Regex("^" + Regex.Escape(spalte) + "$") }) });

    public async Task SiehtDieMeldungAmFeldAsync(string spalte, int feld, string text)
    {
        var meldung = Feldmeldung(spalte, feld);
        await Assertions.Expect(meldung).ToHaveTextAsync(text);
        await Assertions.Expect(meldung).ToBeVisibleAsync();
        await Assertions.Expect(meldung).ToHaveAttributeAsync("role", "alert");
    }

    public async Task SiehtDasFeldMitMeldungVerknuepftAsync(ILocator feld, string spalte, int meldungsfeld)
    {
        var meldungId = await Feldmeldung(spalte, meldungsfeld).GetAttributeAsync("id");
        Assert.That(meldungId, Is.Not.Null.And.Not.Empty);
        await Assertions.Expect(feld).ToHaveAttributeAsync("aria-describedby", new Regex("(^| )" + Regex.Escape(meldungId!) + "( |$)"));
    }

    public async Task SiehtEinenGesperrtenSendezustandAsync(string spalte)
    {
        await Assertions.Expect(SpaltenStatus).ToHaveTextAsync("Die Einstellungen werden gespeichert …");
        await Assertions.Expect(WipFeld(spalte)).Not.ToBeEditableAsync();
        await Assertions.Expect(NotizFeld(spalte)).Not.ToBeEditableAsync();
    }

    public async Task SiehtDieSendesperreGeloestAsync(string spalte)
    {
        await Assertions.Expect(SpaltenStatus).ToHaveTextAsync("");
        await Assertions.Expect(WipFeld(spalte)).ToBeEditableAsync();
        await Assertions.Expect(NotizFeld(spalte)).ToBeEditableAsync();
    }

    // Die Farbwahl öffnen und mit der Tastatur wählen: Eingabetaste am Kopf öffnet, die Pfeiltasten wandern durch die Radiogruppe.
    public async Task WaehleFarbeMitTastaturAsync(string spalte, int schritte)
    {
        await FarbwahlOeffner(spalte).FocusAsync();
        await _seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Einstellungen(spalte).Locator(".se-wahl")).ToHaveAttributeAsync("open", "");
        await Einstellungen(spalte).Locator("input[type=radio]:checked").FocusAsync();
        for (var schritt = 0; schritt < schritte; schritt++)
        {
            await _seite.Keyboard.PressAsync("ArrowDown");
        }
    }

    public Task<string> Seitentext() => _seite.Locator("#spalten").InnerTextAsync();

    public ILocator Farbwahl(string spalte) => Einstellungen(spalte).Locator(".se-wahl");

    // B1537: die Farbwahl der ersten Spalte, geöffnet und gemessen (Namen, Farbfelder, Regel, Token, Kontraste).
    public async Task<Farbflaechenmessung[]> MissDieFarbwahlAsync()
    {
        var erste = _seite.Locator("#spalten-liste > li").First;
        await erste.Locator(".se-wahl summary").ClickAsync();
        await Assertions.Expect(erste.Locator(".se-wahl")).ToHaveAttributeAsync("open", "");
        return await Feldkontrast.MissFarbwahlAsync("#spalten-liste > li:first-child .se-palette label");
    }

    // Das Token der Seite (`--kd-c-<name>`): leer, wenn es fehlt.
    public Task<string> TokenDerFarbeAsync(string name) =>
        _seite.EvaluateAsync<string>("name => getComputedStyle(document.querySelector('#spalten')).getPropertyValue('--kd-c-' + name).trim()", name);

    // Eine Farbe fließt nie in `style`: kein Element der Liste trägt ein `style`-Attribut.
    public Task<int> ZaehleStilattributeInDerListeAsync() => _seite.EvaluateAsync<int>("() => document.querySelectorAll('#spalten-liste [style]').length");

    public Task<int> ZaehleEtikettenDerFarbeAsync(string name) =>
        _seite.EvaluateAsync<int>("name => document.querySelectorAll('#spalten-liste [data-farbe=\"' + name + '\"]').length", name);

    // Ziele der Einstellungen: Knöpfe, Felder, Auswahl, Farbwahl-Kopf; Kreuzkästchen und Radioknöpfe gelten mit ihrem Etikett (das Etikett ist das Ziel).
    public Task<string[]> ZaehleZieleKleinerAlsAsync(int grenze) => _seite.EvaluateAsync<string[]>("""
        grenze => Array.from(document.querySelectorAll('#spalten-liste button, #spalten-liste input, #spalten-liste select, #spalten-liste summary'))
          .filter(element => element.checkVisibility({ checkVisibilityCSS: true }))
          .map(element => {
            const ziel = (element.matches('input[type=checkbox], input[type=radio]') ? element.closest('label') : null) ?? element;
            const rahmen = ziel.getBoundingClientRect();
            const name = (element.getAttribute('aria-label') ?? element.id ?? '') + ' ' + element.tagName.toLowerCase() + (element.dataset.aktion ? '[' + element.dataset.aktion + ']' : '');
            return (rahmen.width < grenze || rahmen.height < grenze) ? name + ' ' + Math.round(rahmen.width) + 'x' + Math.round(rahmen.height) : '';
          })
          .filter(text => text !== '')
        """, grenze);

    public Task<bool> SeiteScrolltWaagrechtAsync() => _seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");

    public Task TabAsync() => _seite.Keyboard.PressAsync("Tab");

    public Task UmschaltTabAsync() => _seite.Keyboard.PressAsync("Shift+Tab");

    public Task TasteAsync(string taste) => _seite.Keyboard.PressAsync(taste);

    // Ein Klick neben die Felder (auf die Überschrift der Seite): das Feld verliert den Fokus durch die Maus, nicht durch die Tastatur.
    public Task KlickeNebenDieFelderAsync() => _seite.Locator("#spalten-ueberschrift").ClickAsync();

    // Die zugängliche Beschreibung eines Felds: der Text der Elemente, auf die `aria-describedby` zeigt.
    public Task<string> BeschreibungDesFeldesAsync(ILocator feld) => feld.EvaluateAsync<string>(
        "element => (element.getAttribute('aria-describedby') ?? '').split(' ').filter(id => id !== '').map(id => document.getElementById(id)?.textContent ?? '').join(' ')");

    // Der Hinweis (Element mit genau diesem Text unter den Beschreibungen des Felds) hat die Schrift der Feldhinweise (Klasse `hin`) und ist ganz sichtbar: innerhalb des Fensters, ohne
    // Überlauf seiner Hülle.
    public Task<bool> HinweisBrichtUmAsync(ILocator feld, string hinweis) => feld.EvaluateAsync<bool>("""
        (element, hinweis) => {
          const ziel = (element.getAttribute('aria-describedby') ?? '').split(' ').map(id => document.getElementById(id)).find(knoten => knoten?.textContent === hinweis);
          if (!ziel || !ziel.classList.contains('hin') || !ziel.checkVisibility({ checkVisibilityCSS: true })) return false;
          const rahmen = ziel.getBoundingClientRect();
          const huelle = ziel.closest('.feld') ?? ziel.parentElement;
          const breite = document.documentElement.clientWidth;
          return rahmen.left >= 0 && rahmen.right <= breite + 1 && huelle.scrollWidth <= huelle.clientWidth + 1 && ziel.scrollWidth <= Math.ceil(rahmen.width) + 1;
        }
        """, hinweis);

    private static bool IstEinstellung(string anfrage) => anfrage.StartsWith("PATCH /api/boards/", StringComparison.Ordinal) && anfrage.EndsWith("/einstellungen", StringComparison.Ordinal);

    // Die Zahl der Einstellungsanfragen (PATCH …/einstellungen), die diese Seite seit dem Öffnen gesendet hat.
    public int Einstellungsanfragen => ApiAnfragen.Count(IstEinstellung);

    // Die Textauswahl eines Felds: Anfang und Ende der Auswahl; bei gleichen Werten steht dort die Schreibposition.
    public async Task<(int Anfang, int Ende)> AuswahlImFeldAsync(ILocator feld)
    {
        var werte = await feld.EvaluateAsync<int[]>("element => [element.selectionStart, element.selectionEnd]");
        return (werte[0], werte[1]);
    }

    // Wählt im Feld die Zeichen von `anfang` bis `ende` aus (bei gleichen Werten: setzt nur die Schreibposition).
    public Task WaehleImFeldAuswahlAsync(ILocator feld, int anfang, int ende) =>
        feld.EvaluateAsync("(element, bereich) => element.setSelectionRange(bereich[0], bereich[1])", new[] { anfang, ende });

    // Das Urteil der Seite über einen eingegebenen Wert: true, wenn sie ihn sendet; false, wenn sie ihn am Feld meldet und nichts sendet.
    public async Task<bool> SeiteSendetDenWertAsync(string spalte, ILocator feld, int meldungsfeld, string wert)
    {
        var vorher = ApiAnfragen.Count(IstEinstellung);
        await feld.FillAsync(wert);
        await feld.PressAsync("Enter");
        for (var versuch = 0; versuch < 100; versuch++)
        {
            if (ApiAnfragen.Count(IstEinstellung) > vorher)
            {
                return true;
            }

            if ((await Feldmeldung(spalte, meldungsfeld).InnerTextAsync()).Length > 0)
            {
                return false;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException("Die Seite sendete weder, noch meldete sie den Wert am Feld.");
    }
}
