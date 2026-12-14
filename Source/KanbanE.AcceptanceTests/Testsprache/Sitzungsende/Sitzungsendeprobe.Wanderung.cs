using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testsprache.Sitzungsende;

public enum Vorgaenger
{
    Mi,
    Superadmin
}

// Die Wanderung über alle Routen (I0255, Nacharbeit): der Vorgänger besucht jede Route der Pflichtliste aus dem Quelltext (Routenquelle), füllt dort jedes sichtbare Feld mit einem
// eigenen Marker, öffnet jede Rückfrage, jedes Formular und jeden Dialog der Seite und bricht sie ab. Positivkontrolle je Seite: sie zeigt Inhalt. Nach dem Ende gilt dieselbe
// Abtastung wie sonst — Funde je Marker, Textüberschuss gegenüber der frischen Anmeldeseite, Speicher.
internal sealed partial class Sitzungsendeprobe
{
    private const string Wandermarker = "zqx7wand";
    private const string OeffnerNamen = "bearbeit|ändern|duplizier|archivier|lösch|entfern|anlegen|hinzufüg|einladen|zuweisen|neu\\b|neue\\b|ablegen|vergeben|setzen|verknüpf";

    private readonly Dictionary<string, string> _seiten = [];
    private int _gefuellteFelder;

    public IReadOnlyDictionary<string, string> BesuchteSeiten => _seiten;

    public int GefuellteFelder => _gefuellteFelder;

    public async Task MeldeAlsSuperadminAnAsync()
    {
        await LoeseAusAsync(Sitzungsausloeser.AbmeldenVomBoard);
        await WarteAufDieAnmeldeseiteAsync();
        await Mi.MeldeAnAsync("superadmin", SuperadminFestlegen.Beispielpasswort);
    }

    // Jede Route der Pflichtliste, je Seite: hinfahren, Positivkontrolle, Felder füllen, Dialoge und Formulare öffnen und abbrechen.
    public async Task WandereUeberAlleRoutenAsync(IEnumerable<string> routen)
    {
        _suchwerte.Add(Wandermarker);
        // Das Thema ist eine Gerätewahl, die das Ende überlebt; das Konto des Superadmin bringt seine eigene Vorliebe mit, darum setzt die Probe die Gerätewahl hier neu.
        await Seite.EvaluateAsync("() => window.localStorage.setItem('kanbanE.anzeige', '{\"thema\":\"dunkel\"}')");
        foreach (var vorlage in routen)
        {
            var route = vorlage.Replace(Routenquelle.Platzhalter, Sichtbarkeit.Marker.Slug, StringComparison.Ordinal);
            await BesucheAsync(route);
            await FuelleDieSichtbarenFelderAsync(route);
            await OeffneUndBrecheAlleRueckfragenAbAsync(route);
        }
    }

    private async Task BesucheAsync(string route)
    {
        await Seite.EvaluateAsync("h => { location.hash = h; }", route);
        await Seite.WaitForFunctionAsync(
            "() => [...document.querySelectorAll('main section:not([hidden]), #boards-seite:not([hidden])')].some(e => e.id !== 'anmelden' && e.innerText.trim().length > 20)",
            null, new() { Timeout = 15000 });
        await Task.Delay(700);
        var sichtbar = await Seite.EvaluateAsync<string>(
            "() => [...document.querySelectorAll('main section:not([hidden]), #boards-seite:not([hidden])')].filter(e => e.id !== 'anmelden').map(e => e.innerText).join(' | ')");
        Assert.That(sichtbar.Trim(), Is.Not.Empty, $"Positivkontrolle: die Seite {route} zeigt Inhalt");
        _seiten[route] = sichtbar;
        await TasteAsync();
        await SammleAbtastwerteAsync();
    }

    // Was eine Seite des Vorgängers an Verwaltungsdaten zeigt, die keine feste Kennung tragen (der Ablagepfad der Testinstanz), wird zum Suchwert der Abtastung.
    private async Task SammleAbtastwerteAsync()
    {
        var pfad = await Seite.EvaluateAsync<string>("() => (document.getElementById('ablageordner-pfad')?.textContent || '').trim()");
        if (pfad.Length > 8 && !_suchwerte.Contains(pfad))
        {
            _suchwerte.Add(pfad);
        }
    }

    private async Task FuelleDieSichtbarenFelderAsync(string route)
    {
        _gefuellteFelder += await Seite.EvaluateAsync<int>("""
            t => { let n = 0; for (const e of document.querySelectorAll('input, textarea')) {
              const r = e.getBoundingClientRect(); const typ = (e.type || '').toLowerCase();
              if (r.width === 0 || r.height === 0 || e.disabled || e.readOnly) continue;
              if (['checkbox','radio','submit','button','hidden','file','range','color','number','date','time','datetime-local','password'].includes(typ)) continue;
              const setter = Object.getOwnPropertyDescriptor(e.tagName === 'TEXTAREA' ? HTMLTextAreaElement.prototype : HTMLInputElement.prototype, 'value').set;
              setter.call(e, 'zqx7wand ' + t + ' ' + (n++)); e.dispatchEvent(new Event('input', { bubbles: true })); }
              return n; }
            """, route);
    }

    // Jeder Knopf der Seite, der eine Rückfrage, ein Formular oder einen Dialog öffnet, wird gedrückt; ein geöffneter Dialog wird gefüllt und abgebrochen (Esc).
    private async Task OeffneUndBrecheAlleRueckfragenAbAsync(string route)
    {
        var oeffner = new System.Text.RegularExpressions.Regex(OeffnerNamen, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        var kandidaten = Seite.Locator("main button:visible, main a.btn:visible, #boards-seite button:visible");
        var gemacht = new HashSet<string>();
        for (var runde = 0; runde < 16; runde++)
        {
            if (!Seite.Url.EndsWith(route, StringComparison.Ordinal))
            {
                await Seite.EvaluateAsync("h => { location.hash = h; }", route);
                await Task.Delay(600);
            }

            ILocator? knopf = null;
            var name = "";
            var anzahl = await kandidaten.CountAsync();
            for (var stelle = 0; stelle < anzahl && knopf is null; stelle++)
            {
                var kandidat = kandidaten.Nth(stelle);
                var bezeichnung = await BezeichnungAsync(kandidat);
                if (bezeichnung.Length > 0 && oeffner.IsMatch(bezeichnung) && !System.Text.RegularExpressions.Regex.IsMatch(bezeichnung, "abmelden|passwort", System.Text.RegularExpressions.RegexOptions.IgnoreCase) && !bezeichnung.Contains(Wandermarker, StringComparison.Ordinal) && gemacht.Add(bezeichnung))
                {
                    knopf = kandidat;
                    name = bezeichnung;
                }
            }

            if (knopf is null)
            {
                break;
            }

            try
            {
                await knopf.ClickAsync(new() { Timeout = 2000 });
            }
            catch (Exception ausnahme) when (ausnahme is PlaywrightException or TimeoutException)
            {
                continue;
            }

            await Task.Delay(400);
            _gefuellteFelder += await Seite.EvaluateAsync<int>("""
                t => { let n = 0; const wurzel = document.querySelector('dialog[open]') || document;
                  for (const e of wurzel.querySelectorAll('input, textarea')) {
                    const r = e.getBoundingClientRect(); const typ = (e.type || '').toLowerCase();
                    if (r.width === 0 || r.height === 0 || e.disabled || e.readOnly) continue;
                    if (['checkbox','radio','submit','button','hidden','file','range','color','number','date','time','datetime-local','password'].includes(typ)) continue;
                    const setter = Object.getOwnPropertyDescriptor(e.tagName === 'TEXTAREA' ? HTMLTextAreaElement.prototype : HTMLInputElement.prototype, 'value').set;
                    setter.call(e, 'zqx7wand ' + t + ' ' + (n++)); e.dispatchEvent(new Event('input', { bubbles: true })); }
                  return n; }
                """, route + " " + name);
            await TasteAsync();
            if (await Seite.Locator("dialog[open]").CountAsync() > 0)
            {
                await Seite.Keyboard.PressAsync("Escape");
                await Task.Delay(300);
            }
        }
    }

    private static async Task<string> BezeichnungAsync(ILocator knopf)
    {
        try
        {
            return ((await knopf.GetAttributeAsync("aria-label", new() { Timeout = 1500 })) ?? (await knopf.TextContentAsync(new() { Timeout = 1500 })) ?? "").Trim();
        }
        catch (Exception ausnahme) when (ausnahme is PlaywrightException or TimeoutException)
        {
            return "";
        }
    }

    public const string KopieTitel = "ZXKopie Vorstand";
    public const string KopieSlug = "zxkopie-vorstand";

    // Der Erfolgszustand des Duplizierens (Code-Review #301, B1): mi dupliziert „Personal“ über „Alle Boards“; der Dialog zeigt danach den Ergebnislink mit Titel und Adresse
    // der Kopie. Positivkontrolle: Link und Adresse stehen da. Danach wird der Dialog geschlossen (ein offener Dialog fällt mit dem Wechsel der Adresse).
    public async Task DupliziereAlsMiErfolgreichAsync()
    {
        _suchwerte.Add(KopieTitel);
        _suchwerte.Add(KopieSlug);
        await Seite.EvaluateAsync("() => window.localStorage.setItem('kanbanE.anzeige', '{\"thema\":\"dunkel\"}')");
        await WechsleZu("#/boards", "zqx7personal");
        await Seite.GetByRole(AriaRole.Button, new() { Name = "Aktionen für zqx7personal" }).ClickAsync();
        await Seite.GetByRole(AriaRole.Menuitem, new() { Name = "Duplizieren …", Exact = true }).ClickAsync();
        var dialog = Seite.GetByRole(AriaRole.Dialog);
        await dialog.GetByRole(AriaRole.Textbox).FillAsync(KopieTitel);
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Duplizieren", Exact = true }).ClickAsync();
        var link = dialog.GetByRole(AriaRole.Link);
        await Expect(link).ToHaveAttributeAsync("href", "#/board/" + KopieSlug);
        await Expect(link).ToHaveTextAsync(KopieTitel);
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Schließen", Exact = true }).ClickAsync();
        await Expect(dialog).ToBeHiddenAsync();
    }

    public async Task<IReadOnlyList<string>> FinalerAblaufAsync(Sitzungsausloeser ausloeser)
    {
        var befunde = new List<string>();
        await LoeseAusAsync(ausloeser);
        await WarteAufDieAnmeldeseiteAsync();
        await HebeAbfangenAufAsync();
        befunde.AddRange(await BefundeAnDerAnmeldeseiteAsync("Anmeldeseite"));
        befunde.AddRange(await BefundeZuStroemenUndTimernAsync("Anmeldeseite"));
        await MeldeJbAnAsync();
        await ErreicheEntwicklungAsync();
        befunde.AddRange(await BefundeAmGeladenenStandAsync("jb angemeldet"));
        return befunde;
    }
}
