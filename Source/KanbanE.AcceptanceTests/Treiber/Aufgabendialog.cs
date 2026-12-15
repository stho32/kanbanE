using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

public enum Aufgabenausgang
{
    Angelegt,
    TitelUngueltig,
    ZustaendigeUnbekannt,
    ZustaendigeUngueltig,
    Serverfehler,
    Netzabbruch,
    Fristablauf,
    ZustaendigeStillgelegt
}

internal static class Aufgabenausgangsklasse
{
    public static Aufgabenausgang Fuer(Aufgabenausgang ausgang) => ausgang switch
    {
        Aufgabenausgang.ZustaendigeUnbekannt or Aufgabenausgang.ZustaendigeUngueltig or Aufgabenausgang.ZustaendigeStillgelegt
            => Aufgabenausgang.ZustaendigeUnbekannt,
        Aufgabenausgang.Netzabbruch or Aufgabenausgang.Fristablauf => Aufgabenausgang.Netzabbruch,
        Aufgabenausgang.Angelegt or Aufgabenausgang.TitelUngueltig or Aufgabenausgang.Serverfehler => ausgang,
        _ => throw new ArgumentOutOfRangeException(nameof(ausgang), ausgang, "Aufgabenausgang ohne Klasse.")
    };
}

// Die zwei Plakettenlisten des Fensters (I0095): Labels und Herkünfte teilen Bauweise und Grenze.
public enum Plakettenliste
{
    Labels,
    Herkuenfte
}

public enum Absendeweg
{
    StrgEnter,
    AnlegenKnopf,
    AnlegenUndNaechsteKnopf
}

// Ein Datum, das im Feld sichtbar steht, aber kein Tag ist (validity.badInput): voll ausgefüllt, aber nicht im Kalender, oder nur zum Teil.
public enum UngueltigesDatum
{
    TagGibtEsNicht,
    NurEinTeil
}

public enum Schliessversuch
{
    Escape,
    KlickDaneben,
    Tab,
    Kontoknopf
}

internal sealed class Aufgabendialog(IPage seite)
{
    private const string Pfad = "**/api/aufgaben";
    private const string Ansage = "Aufgabe wird angelegt …";
    public const string KuerzelNichtGeladen = "Dein Kürzel konnte nicht geladen werden. Wähle „Anlegen“, um es erneut zu versuchen, oder trage die Kürzel der Zuständigen selbst ein.";

    private readonly List<string> _anlegerumpfe = [];
    private int _anlegeanfragen;

    private ILocator Plus(string spalte) => seite.GetByRole(AriaRole.Button, new() { Name = $"Neue Aufgabe in {spalte}", Exact = true });

    private ILocator Fenster => seite.Locator("dialog#aufgabe-neu");
    private ILocator Formular => seite.Locator("#aufgabe-neu-formular");
    private ILocator Titel => seite.Locator("#aufgabe-titel");
    private ILocator Zustaendige => seite.Locator("#aufgabe-zustaendige");
    private ILocator Anlegen => seite.Locator("#aufgabe-anlegen");
    private ILocator Naechste => seite.Locator("#aufgabe-naechste");
    private ILocator Abbrechen => seite.Locator("#aufgabe-abbrechen");
    private ILocator Meldung => seite.Locator("#aufgabe-meldung");
    private ILocator Status => seite.Locator("#aufgabe-status");
    private ILocator Erneut => seite.Locator("#aufgabe-erneut");

    public int Anlegeanfragen => Volatile.Read(ref _anlegeanfragen);

    // Die Rümpfe der Anlegeanfragen in der Reihenfolge, in der sie ausgingen: was der Dialog wirklich sendet.
    public IReadOnlyList<string> Anlegerumpfe
    {
        get
        {
            lock (_anlegerumpfe)
            {
                return _anlegerumpfe.ToList();
            }
        }
    }

    public async Task ZaehleAnlegeanfragenAsync()
    {
        await seite.RouteAsync(Pfad, async route =>
        {
            Interlocked.Increment(ref _anlegeanfragen);
            MerkeRumpf(route);
            await route.FallbackAsync();
        });
    }

    public async Task OeffneMitNAsync()
    {
        await seite.Locator("#boardsicht-titel").FocusAsync();
        await seite.Keyboard.PressAsync("n");
        await IstOffenMitFokusImTitelAsync();
    }

    public async Task OeffneUeberKnopfAsync()
    {
        await seite.GetByRole(AriaRole.Button, new() { Name = "+ Neue Aufgabe" }).ClickAsync();
        await IstOffenMitFokusImTitelAsync();
    }

    public async Task OeffneUeberPlusAsync(string spalte)
    {
        await seite.GetByRole(AriaRole.Button, new() { Name = $"Neue Aufgabe in {spalte}", Exact = true }).ClickAsync();
        await IstOffenMitFokusImTitelAsync();
    }

    // Der sichtbare Spaltenknopf, wie ihn ein Mensch mit der Tastatur erreicht und öffnet.
    public async Task FokussierePlusAsync(string spalte)
    {
        var plus = Plus(spalte);
        await plus.FocusAsync();
        await Assertions.Expect(plus).ToBeFocusedAsync();
    }

    public Task PlusIstFokussiertAsync(string spalte) => Assertions.Expect(Plus(spalte)).ToBeFocusedAsync();

    public Task DrueckeAsync(string taste) => seite.Keyboard.PressAsync(taste);

    // Zeichnet das Board die Spalte neu, liegt der Fokus nie auf der Seite statt auf dem Knopf: gelesen wird, was wirklich fokussiert ist.
    public Task<string> FokussierterKnopfAsync() => seite.EvaluateAsync<string>(
        "() => document.activeElement === document.body ? 'BODY' : (document.activeElement.getAttribute('aria-label') ?? document.activeElement.tagName)");

    public Task SetzeFenstergroesseAsync(int breite, int hoehe) => seite.SetViewportSizeAsync(breite, hoehe);

    // Scrollbreite gegen Innenbreite von Fenster, Bestätigungszeile und Seite: kein waagerechtes Scrollen, nichts abgeschnitten.
    public Task<int[]> MissBreitenAsync() => seite.EvaluateAsync<int[]>("""
        () => {
            const fenster = document.getElementById('aufgabe-neu');
            const status = document.getElementById('aufgabe-status');
            const seitenwurzel = document.documentElement;
            return [fenster.scrollWidth, fenster.clientWidth, status.scrollWidth, status.clientWidth, seitenwurzel.scrollWidth, seitenwurzel.clientWidth];
        }
        """);

    public Task BestaetigungNenntDenTitelAsync(string titel) =>
        Assertions.Expect(Status).ToContainTextAsync(titel);

    public async Task DrueckeNAsync(ILocator feld)
    {
        await feld.FocusAsync();
        await seite.Keyboard.PressAsync("n");
    }

    public async Task IstOffenMitFokusImTitelAsync()
    {
        await Assertions.Expect(Fenster).ToBeVisibleAsync();
        await Assertions.Expect(seite.GetByRole(AriaRole.Dialog, new() { Name = "Neue Aufgabe", Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(Titel).ToBeFocusedAsync();
    }

    public Task IstZuAsync() => Assertions.Expect(Fenster).ToBeHiddenAsync();

    public Task NenntOrtAsync(string ort) => Assertions.Expect(seite.Locator("#aufgabe-neu-ort")).ToHaveTextAsync(ort);

    public Task ZustaendigeSindAsync(string kuerzel) => Assertions.Expect(Zustaendige).ToHaveValueAsync(kuerzel);

    public Task TitelIstAsync(string titel) => Assertions.Expect(Titel).ToHaveValueAsync(titel);

    public async Task TippeTitelAsync(string titel)
    {
        await Titel.FillAsync(titel);
    }

    // Die Vorschau der Schnelleingabe (I0095): die Statusregion unter dem Titel nennt, was beim Anlegen entsteht.
    public Task ZeigtVorschauAsync(params string[] teile)
    {
        var region = seite.Locator("#aufgabe-vorschau");
        return Task.WhenAll(teile.Select(teil => Assertions.Expect(region).ToContainTextAsync(teil)));
    }

    // Der Vorschauweg fällt aus (Serverfehler); das Anlegen bleibt unberührt.
    public Task LasseDieVorschauAusfallenAsync() => seite.RouteAsync("**/api/aufgaben/schnelleingabe",
        route => route.FulfillAsync(new() { Status = 500, ContentType = "application/json", Body = "{\"fehler\":\"server.fehler\"}" }));

    // Die Vorschau antwortet nie (der Browser wartet): Anlegen darf trotzdem nicht warten.
    public Task HalteDieVorschauFestAsync() => seite.RouteAsync("**/api/aufgaben/schnelleingabe", _ => Task.CompletedTask);

    public Task SetzeFaelligAsync(string tag) => seite.Locator("#aufgabe-faellig").FillAsync(tag);

    public Task ZeigtKlassenfehlerAsync(string text) => Assertions.Expect(seite.Locator("#aufgabe-klasse-fehler")).ToHaveTextAsync(text);

    public Task ZeigtKeineVorschauAsync() => Assertions.Expect(seite.Locator("#aufgabe-vorschau")).ToBeEmptyAsync();

    public Task ZeigtVorschauNichtAsync(string text) => Assertions.Expect(seite.Locator("#aufgabe-vorschau")).Not.ToContainTextAsync(text);

    public Task VorschauHatDieRolleStatusAsync() => Assertions.Expect(seite.Locator("#aufgabe-vorschau")).ToHaveAttributeAsync("role", "status");

    public Task KlasseFeldZeigtAsync(string wert) => Assertions.Expect(seite.Locator("#aufgabe-klasse")).ToHaveValueAsync(wert);

    public async Task WaehleKlasseAsync(string schluessel) => await seite.Locator("#aufgabe-klasse").SelectOptionAsync(schluessel);

    public async Task UebernimmLabelAsync(string label)
    {
        await seite.Locator("#aufgabe-labels").FillAsync(label);
        await seite.Keyboard.PressAsync("Enter");
    }

    private static string Praefix(Plakettenliste liste) => liste == Plakettenliste.Labels ? "#aufgabe-labels" : "#aufgabe-herkunft";

    public static string WertNr(Plakettenliste liste, int nummer) => liste == Plakettenliste.Labels ? $"L{nummer}" : $"kd:H{nummer}";

    public async Task UebernimmAsync(Plakettenliste liste, string wert)
    {
        await TippeOhneEnterAsync(liste, wert);
        await seite.Keyboard.PressAsync("Enter");
    }

    public Task TippeOhneEnterAsync(Plakettenliste liste, string wert) => seite.Locator(Praefix(liste)).FillAsync(wert);

    public Task PlakettenSindAsync(Plakettenliste liste, params string[] werte) =>
        Assertions.Expect(seite.Locator(Praefix(liste) + "-liste li span")).ToHaveTextAsync(werte);

    public Task FeldHatWertAsync(Plakettenliste liste, string wert) => Assertions.Expect(seite.Locator(Praefix(liste))).ToHaveValueAsync(wert);

    public Task EntfernePlakettAsync(Plakettenliste liste, string wert) =>
        seite.Locator(Praefix(liste) + "-liste button").And(seite.GetByLabel(
            (liste == Plakettenliste.Labels ? "Label " : "Herkunft ") + wert + " entfernen", new() { Exact = true })).ClickAsync();

    // Die Meldung steht am Feld, das Feld trägt den Fokus und die Ungültig-Markierung, das Fenster bleibt mit der Eingabe offen.
    public async Task ZeigtFeldmeldungAsync(Plakettenliste liste, string text)
    {
        await Assertions.Expect(Fenster).ToBeVisibleAsync();
        var feld = seite.Locator(Praefix(liste));
        await Assertions.Expect(seite.Locator(Praefix(liste) + "-fehler")).ToHaveTextAsync(text);
        await Assertions.Expect(feld).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(feld).ToBeFocusedAsync();
    }

    public Task ZeigtKeineFeldmeldungAsync(Plakettenliste liste) => Assertions.Expect(seite.Locator(Praefix(liste) + "-fehler")).ToBeHiddenAsync();

    public Task SendeAsync(Absendeweg weg) => weg switch
    {
        Absendeweg.StrgEnter => LegeAnAsync(),
        Absendeweg.AnlegenKnopf => Anlegen.ClickAsync(),
        _ => Naechste.ClickAsync()
    };

    // Tippt das Datum über die Segmente des Feldes; die Reihenfolge der Segmente richtet sich nach der Sprache des Browsers.
    public async Task TippeUngueltigesDatumAsync(UngueltigesDatum art)
    {
        var feld = seite.Locator("#aufgabe-faellig");
        await feld.FocusAsync();
        if (art == UngueltigesDatum.NurEinTeil)
        {
            await seite.Keyboard.PressAsync("ArrowUp");
        }
        else
        {
            var reihenfolge = await seite.EvaluateAsync<string[]>(
                "() => new Intl.DateTimeFormat(navigator.language).formatToParts(new Date(2027, 1, 28)).map(t => t.type).filter(t => t === 'day' || t === 'month' || t === 'year')");
            foreach (var teil in reihenfolge)
            {
                await seite.Keyboard.TypeAsync(teil switch { "day" => "31", "month" => "02", _ => "2027" });
            }
        }

        Assert.That(await feld.EvaluateAsync<bool>("e => e.validity.badInput && e.value === ''"), Is.True, "die Probe muss ein sichtbar ausgefülltes, ungültiges Datum erzeugen");
    }

    public async Task ZeigtFaelligkeitsfehlerAsync(string text)
    {
        await Assertions.Expect(Fenster).ToBeVisibleAsync();
        var feld = seite.Locator("#aufgabe-faellig");
        await Assertions.Expect(seite.Locator("#aufgabe-faellig-fehler")).ToHaveTextAsync(text);
        await Assertions.Expect(feld).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(feld).ToBeFocusedAsync();
    }

    public Task ZeigtKeinenFaelligkeitsfehlerAsync() => Assertions.Expect(seite.Locator("#aufgabe-faellig-fehler")).ToBeHiddenAsync();

    public Task LabelPlakettenSindAsync(params string[] labels) =>
        Assertions.Expect(seite.Locator("#aufgabe-labels-liste li span")).ToHaveTextAsync(labels);

    public async Task SetzeZustaendigeAsync(string kuerzel)
    {
        await Zustaendige.FillAsync(kuerzel);
        await Titel.FocusAsync();
    }

    public Task LegeAnAsync() => seite.Keyboard.PressAsync("Control+Enter");

    public Task LegeAnMitMetaAsync() => seite.Keyboard.PressAsync("Meta+Enter");

    public Task LegeAnUndLasseOffenAsync() => seite.Keyboard.PressAsync("Shift+Control+Enter");

    public async Task WennMiAnlegtAsync(string titel)
    {
        await TippeTitelAsync(titel);
        await LegeAnAsync();
        await IstZuAsync();
    }

    // Ein gedrückt gehaltenes Strg+Enter: ein erster Druck und neun wiederholte Ereignisse, bevor die Taste losgelassen wird.
    public async Task HalteStrgEnterAsync()
    {
        await seite.Keyboard.DownAsync("Control");
        await seite.Keyboard.DownAsync("Enter");
        for (var wiederholung = 0; wiederholung < 9; wiederholung++)
        {
            await Titel.DispatchEventAsync("keydown", new { key = "Enter", code = "Enter", ctrlKey = true, repeat = true, bubbles = true, cancelable = true });
        }

        await seite.Keyboard.UpAsync("Enter");
        await seite.Keyboard.UpAsync("Control");
    }

    public async Task PruefeOffenFuerNaechsteAsync(string nummer, string titel)
    {
        await Assertions.Expect(Fenster).ToBeVisibleAsync();
        await Assertions.Expect(Titel).ToHaveValueAsync("");
        await Assertions.Expect(Titel).ToBeFocusedAsync();
        await Assertions.Expect(Status).ToHaveTextAsync($"{nummer} „{titel}“ angelegt. Das Fenster ist offen für die nächste.");
    }

    public async Task ZeigtTitelfehlerAsync(string titel)
    {
        await Assertions.Expect(Fenster).ToBeVisibleAsync();
        await Assertions.Expect(seite.Locator("#aufgabe-titel-fehler")).ToHaveTextAsync("Der Titel braucht 1 bis 200 Zeichen.");
        await Assertions.Expect(Titel).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(Titel).ToHaveValueAsync(titel);
        await Assertions.Expect(Titel).ToBeFocusedAsync();
    }

    public async Task ZeigtZustaendigenfehlerAsync(string text, string kuerzel)
    {
        await Assertions.Expect(Fenster).ToBeVisibleAsync();
        await Assertions.Expect(seite.Locator("#aufgabe-zustaendige-fehler")).ToHaveTextAsync(text);
        await Assertions.Expect(Zustaendige).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(Zustaendige).ToHaveValueAsync(kuerzel);
        await Assertions.Expect(Zustaendige).ToBeFocusedAsync();
    }

    // Die Kürzel stehen einzeln in Festbreite (bdi.mono), in der Reihenfolge der Antwort; der Rest der Meldung ist Text.
    public async Task ZeigtStillgelegteAsync(string[] kuerzel, string text, string titel, string zustaendige)
    {
        await ZeigtZustaendigenfehlerAsync(text, zustaendige);
        var festbreite = seite.Locator("#aufgabe-zustaendige-fehler bdi.mono");
        await Assertions.Expect(festbreite).ToHaveCountAsync(kuerzel.Length);
        Assert.That(await festbreite.AllTextContentsAsync(), Is.EqualTo(kuerzel));
        Assert.That(await festbreite.First.EvaluateAsync<string>("element => getComputedStyle(element).fontFamily"), Does.Contain("Mono"));
        await Assertions.Expect(Titel).ToHaveValueAsync(titel);
        await Assertions.Expect(Anlegen).ToBeEnabledAsync();
    }

    public Task<bool> MarkeGesetztAsync() => seite.EvaluateAsync<bool>("() => window.__x !== undefined");

    public Task<int> ElementeAusDerMeldungAsync() => seite.Locator("#aufgabe-zustaendige-fehler *").CountAsync();

    public Task AntworteAufAnlegenMitAsync(int status, string json) => seite.RouteAsync(Pfad, route =>
        route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = json }));

    public async Task ZeigtFehlschlagAsync(string text, string titel)
    {
        await Assertions.Expect(Fenster).ToBeVisibleAsync();
        await Assertions.Expect(Meldung).ToBeVisibleAsync();
        await Assertions.Expect(Meldung).ToContainTextAsync(text);
        await Assertions.Expect(Erneut).ToBeVisibleAsync();
        await Assertions.Expect(Titel).ToHaveValueAsync(titel);
        await Assertions.Expect(Anlegen).ToBeEnabledAsync();
        await Assertions.Expect(Formular).ToHaveAttributeAsync("aria-busy", "false");
    }

    public async Task ZeigtSendenAsync(string titel)
    {
        await Assertions.Expect(Formular).ToHaveAttributeAsync("aria-busy", "true");
        await Assertions.Expect(Status).ToHaveTextAsync(Ansage);
        await Assertions.Expect(Anlegen).ToBeDisabledAsync();
        await Assertions.Expect(Anlegen).ToHaveTextAsync("Wird angelegt …");
        await Assertions.Expect(Naechste).ToBeDisabledAsync();
        await Assertions.Expect(Abbrechen).ToBeDisabledAsync();
        await Assertions.Expect(Titel).ToHaveAttributeAsync("readonly", "");
        await Assertions.Expect(Titel).ToHaveValueAsync(titel);
    }

    public Task VersucheErneutAsync() => Erneut.ClickAsync();

    public Task IstGesperrtAsync() => Assertions.Expect(Anlegen).ToBeDisabledAsync();

    public Task AnmeldeseiteIstSichtbarAsync() => Assertions.Expect(seite.Locator("#anmelden")).ToBeVisibleAsync();

    public async Task BrichAbAsync()
    {
        await Abbrechen.ClickAsync();
        await IstZuAsync();
    }

    public async Task SchliesseMitEscapeAsync()
    {
        await seite.Keyboard.PressAsync("Escape");
        await IstZuAsync();
    }

    // Hält die Antwort auf das Anlegen, bis die Freigabe kommt; danach geht sie an den Server bzw. endet wie verlangt.
    public async Task HalteAnlegenAnAsync(Aufgabenausgang ausgang, TaskCompletionSource angekommen, TaskCompletionSource freigabe)
    {
        await seite.RouteAsync(Pfad, async route =>
        {
            Interlocked.Increment(ref _anlegeanfragen);
            MerkeRumpf(route);
            angekommen.TrySetResult();
            await freigabe.Task;
            await BeendeAnfrageAsync(route, ausgang);
        });
    }

    public Task HebeAbfangenAufAsync() => seite.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.Wait });

    public async Task StarteDieUhrAsync()
    {
        var beginn = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        await seite.Clock.InstallAsync(new() { TimeDate = beginn });
        await seite.Clock.PauseAtAsync(beginn.AddMinutes(1));
    }

    public Task LasseDieUhrLaufenAsync(int millisekunden) => seite.Clock.RunForAsync(millisekunden);

    public Task TaueDieUhrAufAsync() => seite.Clock.ResumeAsync();

    public async Task VersucheZuSchliessenAsync(Schliessversuch versuch)
    {
        switch (versuch)
        {
            case Schliessversuch.Escape:
                await seite.Keyboard.PressAsync("Escape");
                break;
            case Schliessversuch.KlickDaneben:
                await seite.Mouse.ClickAsync(5, 700);
                break;
            case Schliessversuch.Tab:
                await seite.Keyboard.PressAsync("Tab");
                await seite.Keyboard.PressAsync("Tab");
                break;
            case Schliessversuch.Kontoknopf:
                // Das modale Fenster verdeckt den Knopf: der Klick trifft den Mittelpunkt, wie ihn ein Mensch mit der Maus versucht.
                var box = await seite.Locator("#kontoknopf").BoundingBoxAsync();
                Assert.That(box, Is.Not.Null, "der Kontoknopf steht auf der Seite");
                await seite.Mouse.ClickAsync(box!.X + box.Width / 2, box.Y + box.Height / 2);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(versuch), versuch, "Unbekannter Schließversuch.");
        }

        await Assertions.Expect(Fenster).ToBeVisibleAsync();
    }

    // Ein modales Fenster lässt den Fokus mit Tab zur Bedienung des Browsers hinaus (dann steht er auf body), nie auf die Seite dahinter.
    public Task<bool> FokusLiegtNichtHinterDemFensterAsync() =>
        seite.EvaluateAsync<bool>("() => document.activeElement === document.body || document.getElementById('aufgabe-neu').contains(document.activeElement)");

    // Das Fokusziel nach einem Fehlausgang muss sichtbar und anklickbar sein: der Mittelpunkt trifft das Element selbst.
    public Task<bool> FokuszielIstAnklickbarAsync() => seite.EvaluateAsync<bool>("""
        () => {
            const ziel = document.activeElement;
            if (ziel === null || ziel === document.body) {
                return false;
            }

            const rect = ziel.getBoundingClientRect();
            const getroffen = document.elementFromPoint(rect.left + rect.width / 2, rect.top + rect.height / 2);
            return rect.width > 0 && rect.height > 0 && getroffen !== null && ziel.contains(getroffen);
        }
        """);

    public async Task FokusIstAsync(string auswahl)
    {
        await Assertions.Expect(seite.Locator(auswahl)).ToBeFocusedAsync();
    }

    public async Task WarteAufAnsageAsync(string text)
    {
        await Assertions.Expect(Status).ToHaveTextAsync(new Regex(Regex.Escape(text)));
    }

    private void MerkeRumpf(IRoute route)
    {
        lock (_anlegerumpfe)
        {
            _anlegerumpfe.Add(route.Request.PostData ?? "");
        }
    }

    // Meldet eine Antwort des Wer-Wegs: Statuscode, oder Netzabbruch bei 0; solange die Freigabe fehlt, wartet die Antwort.
    public async Task LenkeWerUmAsync(int status, TaskCompletionSource? freigabe = null)
    {
        await seite.RouteAsync("**/api/wer", async route =>
        {
            if (freigabe is not null)
            {
                await freigabe.Task;
            }

            if (status == 0)
            {
                await route.AbortAsync("connectionfailed");
                return;
            }

            if (status == 200)
            {
                await route.ContinueAsync();
                return;
            }

            await route.FulfillAsync(new() { Status = status, Json = new { fehler = "server.fehler" } });
        });
    }

    public Task LenkeWerNichtMehrUmAsync() => seite.UnrouteAsync("**/api/wer");

    // Die Kürzel, die die n-te Anlegeanfrage (ab 0) wirklich trug.
    public string[] ZustaendigeDerAnfrage(int nummer)
    {
        using var json = System.Text.Json.JsonDocument.Parse(Anlegerumpfe[nummer]);
        return json.RootElement.GetProperty("zustaendige").EnumerateArray().Select(eintrag => eintrag.GetString()!).ToArray();
    }

    public Task ZustaendigeSindImmerNochLeerAsync() => Assertions.Expect(Zustaendige).ToHaveValueAsync("");

    // Eine eigene Eingabe, die das Feld wieder leert: bewusst niemand (die Eingabe zählt, nicht der Inhalt).
    public async Task LeereZustaendigeBewusstAsync()
    {
        await Zustaendige.FocusAsync();
        await seite.Keyboard.PressAsync("x");
        await seite.Keyboard.PressAsync("Backspace");
        await Titel.FocusAsync();
    }

    public async Task ZeigtKuerzelfehlerAsync()
    {
        await Assertions.Expect(Fenster).ToBeVisibleAsync();
        await Assertions.Expect(seite.Locator("#aufgabe-zustaendige-fehler")).ToHaveTextAsync(KuerzelNichtGeladen);
        await Assertions.Expect(Zustaendige).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(Zustaendige).ToBeFocusedAsync();
        await Assertions.Expect(Anlegen).ToBeEnabledAsync();
        await Assertions.Expect(Formular).ToHaveAttributeAsync("aria-busy", "false");
    }

    private static async Task BeendeAnfrageAsync(IRoute route, Aufgabenausgang ausgang)
    {
        try
        {
            switch (ausgang)
            {
                case Aufgabenausgang.Serverfehler:
                    await route.FulfillAsync(new() { Status = 500, Json = new { fehler = "server.fehler" } });
                    break;
                case Aufgabenausgang.Netzabbruch or Aufgabenausgang.Fristablauf:
                    await route.AbortAsync("connectionfailed");
                    break;
                default:
                    await route.ContinueAsync();
                    break;
            }
        }
        catch (PlaywrightException)
        {
            // Die Seite hat die Anfrage schon abgebrochen (Frist); es bleibt nichts zu beenden.
        }
    }
}
