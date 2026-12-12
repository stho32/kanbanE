using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Wie das Senden eines Kommentars ausgeht (R00049 K6): je Ausgang eine Antwort des Servers, die der Treiber stellt.
public enum Kommentarausgang
{
    Serverfehler,
    Abbruch,
    RechtFehlt,
    AufgabeWeg,
    TextUngueltig
}

// Browser-Treiber des Abschnitts „Kommentare“ im Aufgabenfenster (R00049, Artboard D0011 #kommentare-*): kennt als einziger Selektoren,
// Rollen, Wortlaute der Knöpfe und den Pfad der Kommentarwege.
internal sealed class Kommentarabschnitt(IPage seite)
{
    private const string Kommentarweg = "**/api/aufgaben/*/kommentare*";

    private TaskCompletionSource? _gehaltenesLesen;

    private ILocator Abschnitt => seite.Locator("#aufgabe-fenster section[data-abschnitt='kommentare']");
    private ILocator Liste => Abschnitt.Locator("#aufgabe-kommentare-liste");
    private ILocator Eintraege => Liste.Locator("li.kommentar-eintrag");
    private ILocator Feld => Abschnitt.GetByRole(AriaRole.Textbox, new() { Name = "Kommentar (Markdown)", Exact = true });
    private ILocator Senden => Abschnitt.Locator("#aufgabe-kommentare-senden");
    private ILocator Frueher => Abschnitt.GetByRole(AriaRole.Button, new() { Name = "Frühere Kommentare zeigen", Exact = true });

    public async Task ZeigtAnzahlAsync(int anzahl) => await Assertions.Expect(Eintraege).ToHaveCountAsync(anzahl);

    public async Task<string[]> TexteAsync() => await Eintraege.Locator(".beschr-lesetext").EvaluateAllAsync<string[]>(
        "texte => texte.map(text => text.textContent)");

    public async Task<string[]> KoepfeAsync() => await Eintraege.Locator(".kommentar-metadaten").EvaluateAllAsync<string[]>(
        "koepfe => koepfe.map(kopf => kopf.textContent)");

    // R00111 K14: „entw · über Key von mi“ an Kommentar und Fortschritt, als sichtbarer Text und als Name für Bildschirmleser.
    public async Task<string[]> UrheberTexteAsync() => await seite.Locator("#aufgabe-fenster .key-urheber").EvaluateAllAsync<string[]>(
        "elemente => elemente.map(element => element.innerText.replace(/\\s+/g, ' ').trim())");

    public async Task<string[]> UrheberNamenAsync() => await seite.Locator("#aufgabe-fenster .key-urheber").EvaluateAllAsync<string[]>(
        "elemente => elemente.map(element => element.getAttribute('aria-label'))");

    public async Task<int> ElementeImFensterAsync(string selektor) => await seite.Locator("#aufgabe-fenster " + selektor).CountAsync();

    public async Task<bool> HatWaagerechtesScrollenAsync() =>
        await seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");

    public async Task<int> ElementeImLetztenAsync(string selektor) => await Eintraege.Last.Locator(".beschr-lesetext " + selektor).CountAsync();

    public async Task<string> TextImLetztenAsync(string selektor) =>
        await Eintraege.Last.Locator(".beschr-lesetext " + selektor).First.EvaluateAsync<string>("element => element.textContent");

    public async Task ZeigtLeerzustandAsync() => await Assertions.Expect(Abschnitt.Locator("#aufgabe-kommentare-leer")).ToBeVisibleAsync();

    public async Task HatKeinFeldAsync()
    {
        await Assertions.Expect(Abschnitt).ToBeVisibleAsync();
        await Assertions.Expect(Abschnitt.Locator("textarea, button#aufgabe-kommentare-senden")).ToHaveCountAsync(0);
    }

    public async Task FeldIstVerborgenAsync() => await Assertions.Expect(Feld).ToBeHiddenAsync();

    public async Task HatFeldAsync() => await Assertions.Expect(Feld).ToBeVisibleAsync();

    // Elemente und Attribute aller gerenderten Kommentare gegen die feste Liste des Renderers (A00083) und sichere Links.
    public async Task<string[]> FremdeElementeUndAttributeAsync() => await Liste.EvaluateAsync<string[]>("""
        liste => {
            const erlaubt = new Set("P BR H5 H6 UL OL LI BLOCKQUOTE PRE CODE STRONG EM DEL HR A TABLE THEAD TBODY TR TH TD DIV SPAN".split(" "));
            const fehler = [];
            for (const element of liste.querySelectorAll(".beschr-lesetext *")) {
                if (!erlaubt.has(element.tagName)) fehler.push(element.tagName);
                if (element.tagName !== "A") continue;
                const adresse = new URL(element.getAttribute("href"));
                const istSicher = ["http:", "https:"].includes(adresse.protocol) && element.relList.contains("noopener");
                if (!istSicher) fehler.push("Link:" + element.getAttribute("href"));
            }
            return fehler;
        }
        """);

    public async Task<int> LinksAsync() => await Liste.Locator(".beschr-lesetext a").CountAsync();

    public async Task<int> BilderAsync() => await seite.Locator("#aufgabe-fenster img").CountAsync();

    public Task SetzeFenstergroesseAsync(int breite, int hoehe) => seite.SetViewportSizeAsync(breite, hoehe);

    public Task StelleDasFarbschemaEinAsync(bool dunkel) => seite.EmulateMediaAsync(new() { ColorScheme = dunkel ? ColorScheme.Dark : ColorScheme.Light });

    // Das Feld wie mit Tab erreichen: der Browser scrollt es in den sichtbaren Bereich des Fensters.
    public Task ErreicheDasFeldPerTabAsync() => Feld.FocusAsync();

    // Das ganze Feld liegt im sichtbaren Teil des scrollenden Fensterbereichs (Rahmen und Ring inbegriffen), ohne dass jemand scrollt.
    public async Task FeldIstVollstaendigSichtbarAsync() => await Assertions.Expect(Feld).ToBeInViewportAsync(new() { Ratio = 1 });

    // Die erste Antwort des Lesens zurückhalten, bis GibDasGehalteneLesenFreiAsync gerufen wird; weitere Lesevorgänge laufen echt.
    public async Task HalteDasNaechsteLesenAnAsync(bool mitFehler = false)
    {
        var freigabe = new TaskCompletionSource();
        _gehaltenesLesen = freigabe;
        var gehalten = false;
        await seite.RouteAsync(Kommentarweg, async route =>
        {
            if (route.Request.Method != "GET" || gehalten)
            {
                await route.FallbackAsync();
                return;
            }

            gehalten = true;
            await freigabe.Task;
            if (mitFehler)
            {
                await route.FulfillAsync(new() { Status = 500, ContentType = "application/json", Body = "{}" });
                return;
            }

            await route.ContinueAsync();
        });
    }

    public void GibDasGehalteneLesenFrei() => _gehaltenesLesen!.TrySetResult();

    public Task KlickeInsFeldAsync() => Feld.ClickAsync();

    public Task SchreibeAsync(string text) => Feld.PressSequentiallyAsync(text);

    public async Task FuegeEinAsync(string text) => await Feld.FillAsync(text);

    public Task DrueckeAsync(string taste) => seite.Keyboard.PressAsync(taste);

    public Task KlickeKommentierenTrotzSperreAsync() => Senden.ClickAsync(new() { Force = true });

    public async Task<string> FeldwertAsync() => await Feld.InputValueAsync();

    public async Task FokusLiegtImFeldAsync() => await Assertions.Expect(Feld).ToBeFocusedAsync();

    public async Task FokusLiegtAufAsync(string knopf) =>
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Button, new() { Name = knopf, Exact = true })).ToBeFocusedAsync();

    public async Task FokusLiegtAufDemKommentarAsync(string text) =>
        await Assertions.Expect(Eintraege.Filter(new() { Has = seite.GetByText(text, new() { Exact = true }) })).ToBeFocusedAsync();

    public async Task FeldIstGesperrtAsync() => await Assertions.Expect(Feld).ToHaveAttributeAsync("readonly", "");

    public async Task KommentierenIstGesperrtAsync(bool gesperrt) =>
        await Assertions.Expect(Senden).ToHaveAttributeAsync("aria-disabled", gesperrt.ToString().ToLowerInvariant());

    public async Task ZaehlerZeigtAsync(string text) => await Assertions.Expect(Abschnitt.Locator("#aufgabe-kommentare-zaehler")).ToHaveTextAsync(text);

    // Der Kopf (Kürzel, Name, Zeitpunkt) steht in jedem Eintrag in einem eigenen Element vor dem gerenderten Text, nie darin (G4).
    public async Task<bool> KopfStehtAusserhalbDesTextsAsync() => await Eintraege.EvaluateAllAsync<bool>("""
        eintraege => eintraege.every(eintrag => eintrag.firstElementChild.classList.contains("kommentar-metadaten")
            && eintrag.querySelector(".beschr-lesetext .kommentar-metadaten") === null)
        """);

    public async Task KnopfHeisstAsync(string text) => await Assertions.Expect(Senden).ToHaveTextAsync(text);

    // Die Meldung steht am Feld (aria-describedby) und als Ansage (role=alert).
    public async Task ZeigtMeldungAmFeldAsync(string text)
    {
        var meldung = Abschnitt.Locator("#aufgabe-kommentare-meldung");
        await Assertions.Expect(meldung).ToHaveTextAsync(text);
        await Assertions.Expect(meldung).ToHaveAttributeAsync("role", "alert");
        await Assertions.Expect(Feld).ToHaveAttributeAsync("aria-describedby", new Regex("aufgabe-kommentare-meldung"));
    }

    public async Task ZeigtKeineMeldungAsync() => await Assertions.Expect(Abschnitt.Locator("#aufgabe-kommentare-meldung")).ToBeHiddenAsync();

    public async Task ZeigtStatusAsync(string text) => await Assertions.Expect(Abschnitt.Locator("#aufgabe-kommentare-status")).ToHaveTextAsync(text);

    public async Task ZeigtSendestatusAsync(string text) =>
        await Assertions.Expect(Abschnitt.Locator("#aufgabe-kommentare-sendestatus")).ToHaveTextAsync(text);

    public async Task ZeigtRueckfrageAsync(string zeile)
    {
        var gruppe = Abschnitt.GetByRole(AriaRole.Group, new() { Name = "Entwurf verwerfen?" });
        await Assertions.Expect(gruppe).ToBeVisibleAsync();
        await Assertions.Expect(gruppe).ToContainTextAsync(zeile);
    }

    public async Task KeineRueckfrageAsync() =>
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Group, new() { Name = "Entwurf verwerfen?" })).ToHaveCountAsync(0);

    public Task KlickeAsync(string knopf) => Abschnitt.GetByRole(AriaRole.Button, new() { Name = knopf, Exact = true }).ClickAsync();

    public Task ZeigeFruehereAsync() => Frueher.ClickAsync();

    public async Task KeinKnopfFuerFruehereAsync() => await Assertions.Expect(Frueher).ToHaveCountAsync(0);

    public async Task<bool> IstLeerImBrowserAsync(string text) =>
        await seite.EvaluateAsync<bool>("text => window.kanbanE.aufgabeKommentare.istLeer(text)", text);

    public async Task<int> CodepunkteImBrowserAsync(string text) =>
        await seite.EvaluateAsync<int>("text => window.kanbanE.aufgabeKommentare.zaehleCodepunkte(text)", text);

    public async Task WarteBisDieListeGeladenIstAsync() =>
        await Assertions.Expect(Abschnitt.Locator("#aufgabe-kommentare-liste")).ToBeAttachedAsync();

    // Antworten des Anhängens um `millisekunden` verzögern; Lesen bleibt echt.
    public async Task VerzoegereDasSendenAsync(int millisekunden) => await seite.RouteAsync(Kommentarweg, async route =>
    {
        if (route.Request.Method != "POST")
        {
            await route.FallbackAsync();
            return;
        }

        await Task.Delay(millisekunden);
        await route.ContinueAsync();
    });

    // Das Anhängen mit dem Ausgang beantworten, ohne es zum Server zu lassen; Lesen bleibt echt.
    public async Task BeantworteDasSendenMitAsync(Kommentarausgang ausgang) => await seite.RouteAsync(Kommentarweg, async route =>
    {
        if (route.Request.Method != "POST")
        {
            await route.FallbackAsync();
            return;
        }

        switch (ausgang)
        {
            case Kommentarausgang.Abbruch:
                await route.AbortAsync();
                return;
            case Kommentarausgang.Serverfehler:
                await route.FulfillAsync(new() { Status = 500, ContentType = "application/json", Body = "{}" });
                return;
            case Kommentarausgang.RechtFehlt:
                await route.FulfillAsync(new() { Status = 403, ContentType = "application/json", Body = "{\"fehler\":\"recht.fehlt\"}" });
                return;
            case Kommentarausgang.AufgabeWeg:
                await route.FulfillAsync(new() { Status = 404, ContentType = "application/json", Body = "{\"fehler\":\"aufgabe.nicht-gefunden\"}" });
                return;
            case Kommentarausgang.TextUngueltig:
                await route.FulfillAsync(new() { Status = 400, ContentType = "application/json", Body = "{\"fehler\":\"kommentar.ungueltig\"}" });
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(ausgang));
        }
    });

    // Die Leseantwort der Aufgabe mit darfBearbeiten = true fälschen (Angriffsmatrix I0105 B7: Anzeige, nicht Grenze).
    public async Task FaelscheDasBearbeitungsrechtAsync(string echteLeseantwort)
    {
        var gefaelscht = echteLeseantwort.Replace("\"darfBearbeiten\":false", "\"darfBearbeiten\":true", StringComparison.Ordinal);
        Assert.That(gefaelscht, Is.Not.EqualTo(echteLeseantwort), "die echte Antwort verneint das Recht");
        await seite.RouteAsync("**/api/aufgaben/*", async route =>
        {
            if (route.Request.Method != "GET")
            {
                await route.FallbackAsync();
                return;
            }

            await route.FulfillAsync(new() { Status = 200, ContentType = "application/json", Body = gefaelscht });
        });
    }

    public Task HebeUmleitungenAufAsync() => seite.UnrouteAllAsync();

    public async Task WarteAufDieAntwortDesSendensAsync()
    {
        var antwort = await seite.WaitForResponseAsync(antwort => antwort.Request.Method == "POST" && antwort.Url.Contains("/kommentare"),
            new() { Timeout = 10_000 });
        await antwort.FinishedAsync();
    }

    public async Task<string> BrowserspeicherAsync() =>
        await seite.EvaluateAsync<string>("() => JSON.stringify(localStorage) + JSON.stringify(sessionStorage)");

    public async Task<bool> ScrolltDasFensterWaagerechtAsync() => await seite.EvaluateAsync<bool>("""
        () => {
            const rolle = document.querySelector("#aufgabe-fenster .aufgabe-rolle");
            const fenster = document.getElementById("aufgabe-fenster");
            return rolle.scrollWidth > rolle.clientWidth + 1 || fenster.scrollWidth > fenster.clientWidth + 1;
        }
        """);

    // R00120 (I0241), Artboard D0011 #kommentare-nachgetragen: die Zeitgruppe mit Marke und Schreibzeit je Eintrag.
    private ILocator Gruppe(int index) => Eintraege.Nth(index).Locator(".kommentar-zeitgruppe");

    public async Task<string[]> MarkenJeEintragAsync() => await Eintraege.EvaluateAllAsync<string[]>(
        "eintraege => eintraege.map(eintrag => Array.from(eintrag.querySelectorAll('.kommentar-nachgetragen')).map(marke => marke.textContent).join('|'))");

    public async Task<int> MarkenGesamtAsync() => await Liste.Locator(".kommentar-nachgetragen").CountAsync();

    public async Task SchreibzeitIstVerborgenAsync(int index) => await Assertions.Expect(Gruppe(index).Locator(".kommentar-schreibzeit")).ToBeHiddenAsync();

    public async Task SchreibzeitIstSichtbarAsync(int index) => await Assertions.Expect(Gruppe(index).Locator(".kommentar-schreibzeit")).ToBeVisibleAsync();

    public async Task<string> SchreibzeitTextAsync(int index) => await Gruppe(index).Locator(".kommentar-schreibzeit").TextContentAsync() ?? "";

    public Task FokussiereDieZeitgruppeAsync(int index) => Gruppe(index).FocusAsync();

    public async Task ZeitgruppeIstFokussiertAsync(int index) => await Assertions.Expect(Gruppe(index)).ToBeFocusedAsync();

    public async Task<string?> HinweisDerMarkeAsync(int index) => await Gruppe(index).Locator(".kommentar-nachgetragen").GetAttributeAsync("title");

    public async Task<string[]> ZugaenglicheGruppenAsync() => await Liste.GetByRole(AriaRole.Group, new() { Name = "nachgetragen", Exact = true })
        .EvaluateAllAsync<string[]>("gruppen => gruppen.map(gruppe => gruppe.getAttribute('aria-describedby') + ':' + gruppe.tabIndex)");

    public async Task<string[]> ZeitgruppenAbstandAsync() => await Liste.Locator(".kommentar-zeitgruppe").EvaluateAllAsync<string[]>(
        "gruppen => gruppen.map(gruppe => String(gruppe.scrollWidth <= gruppe.parentElement.clientWidth + 1))");

    public async Task<bool> MarkeIstSichtbarAbgesetztAsync(int index) => await Gruppe(index).Locator(".kommentar-nachgetragen").EvaluateAsync<bool>(
        "marke => getComputedStyle(marke).backgroundColor !== getComputedStyle(marke.parentElement).backgroundColor && getComputedStyle(marke).backgroundColor !== 'rgba(0, 0, 0, 0)'");

    // Die Körper aller Anhängen-Anfragen, wie sie der Browser sendet (Oberfläche sendet nie `zeitpunkt`).
    public List<string> ZeichneDieKommentarkoerperAuf()
    {
        var koerper = new List<string>();
        seite.Request += (_, anfrage) =>
        {
            if (anfrage.Method == "POST" && IstAnhaengen("POST " + new Uri(anfrage.Url).AbsolutePath))
            {
                koerper.Add(anfrage.PostData ?? "");
            }
        };
        return koerper;
    }

    // Das Lesen der Seite beantwortet der Test mit eigenem JSON — so bestimmt er, was im Datenfeld steht (H4).
    public Task AntworteAufDasLesenMitAsync(string json) => seite.RouteAsync(Kommentarweg, async route =>
    {
        if (route.Request.Method != "GET")
        {
            await route.FallbackAsync();
            return;
        }

        await route.FulfillAsync(new() { Status = 200, ContentType = "application/json", Body = json });
    });

    public static bool IstAnhaengen(string anfrage) => Regex.IsMatch(anfrage, "^POST /api/aufgaben/[^/]+/kommentare$");
}
