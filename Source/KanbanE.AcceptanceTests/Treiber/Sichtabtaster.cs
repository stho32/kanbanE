using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed record Sichtbefund(string Sicht, int BedienteElemente, int GedrueckteKuerzel, IReadOnlyList<string> Schreibaufrufe, string Sichtkopf = "");

// Tastet eine Sicht im Browser ab (Angriffsmatrix I0089 Teil U, ADR-0088): jedes für den Menschen sichtbare Bedienelement (nach checkVisibility(), nicht nach
// dem Attribut hidden) wird bedient, jedes Tastenkürzel gedrückt; jeder Versuch beginnt auf der frisch geladenen Sicht. Beobachtet wird allein, welche
// schreibenden Aufrufe an /api den Server erreichen. Nur „Abmelden“ bleibt unbedient: es beendet die Sitzung und mit ihr die Abtastung aller weiteren Sichten.
internal sealed partial class Sichtabtaster
{
    private const string Markierung = "data-abtast";
    private static readonly Regex SchreibendeMethode = SchreibendeMethodeMuster();
    private readonly IPage _seite;
    private readonly List<string> _schreibaufrufe = [];
    private readonly Regex[] _erlaubt;

    private const string TastenSpion = """
        (() => {
          const k = window.kanbanE = window.kanbanE || {};
          window.__tasten = [];
          let t;
          Object.defineProperty(k, 'tasten', { configurable: true, enumerable: true, get() { return t; }, set(v) {
            if (v && v.registriere) {
              const r = v.registriere;
              v.registriere = function (e) { window.__tasten.push(e.kombination); return r.apply(this, arguments); };
            }
            t = v;
          } });
        })();
        """;

    private const string Lage = """
        () => ({
          sichtbar: [...document.querySelectorAll('[data-abtast]')].filter(e => e.isConnected && e.checkVisibility({ checkVisibilityCSS: true })).length,
          fensterOffen: !!document.querySelector('dialog[open], [aria-modal="true"]:not([hidden]), [role="dialog"]:not([hidden]), [role="menu"]:not([hidden])')
        })
        """;

    private const string MarkiereSichtbare = """
        () => {
          const waehler = 'button, a[href], input, select, textarea, summary, [role=button], [role=menuitem], [role=tab], [role=checkbox], [role=switch], [contenteditable=true], [tabindex]:not([tabindex="-1"])';
          const neu = [];
          let nummer = document.querySelectorAll('[data-abtast]').length;
          for (const e of document.querySelectorAll(waehler)) {
            if (e.hasAttribute('data-abtast')) continue;
            if (e.disabled || e.type === 'hidden') continue;
            if (/abmelden/i.test((e.innerText || '') + ' ' + (e.getAttribute('aria-label') || ''))) continue;
            if (!e.checkVisibility({ checkVisibilityCSS: true })) continue;
            e.setAttribute('data-abtast', String(nummer));
            neu.push({ nummer: nummer, art: e.tagName.toLowerCase(), typ: (e.getAttribute('type') || '').toLowerCase() });
            nummer++;
          }
          return neu;
        }
        """;

    private Sichtabtaster(IPage seite, IReadOnlyList<string> erlaubteAufrufe)
    {
        _seite = seite;
        _erlaubt = erlaubteAufrufe.Select(muster => new Regex(muster)).ToArray();
    }

    public static async Task<Sichtabtaster> BereiteAsync(IPage seite, IReadOnlyList<string> erlaubteAufrufe)
    {
        await seite.Context.AddInitScriptAsync(TastenSpion);
        var abtaster = new Sichtabtaster(seite, erlaubteAufrufe);
        seite.Request += abtaster.BeobachteAnfrage;
        seite.Dialog += (_, dialog) => _ = dialog.AcceptAsync();
        return abtaster;
    }

    public IReadOnlyList<string> Schreibaufrufe => _schreibaufrufe;

    // abbruchBeiSchreibaufruf: Positivkontrolle der Rolle, die schreiben darf; es genügt der erste Aufruf. Sonst wird alles bedient.
    public async Task<Sichtbefund> TasteAbAsync(string sicht, Func<Task> oeffneSicht, bool abbruchBeiSchreibaufruf)
    {
        _schreibaufrufe.Clear();
        var bedient = 0;
        var elemente = await LadeSichtAsync(oeffneSicht);
        var startadresse = _seite.Url;
        var sichtkopf = await _seite.EvaluateAsync<string>("() => location.hash + ' | ' + document.body.innerText.replace(/\\s+/g, ' ').slice(0, 160)");
        var anfangszahl = elemente.Count;
        foreach (var element in elemente)
        {
            await BedieneAsync(element.GetProperty("nummer").GetInt32(), element);
            bedient++;
            bedient += await BedieneNeuErschienenesAsync();
            if (abbruchBeiSchreibaufruf && _schreibaufrufe.Count > 0)
            {
                return new Sichtbefund(sicht, bedient, 0, _schreibaufrufe.ToArray(), sichtkopf);
            }

            await SetzeZurueckAsync(oeffneSicht, startadresse, anfangszahl);
        }

        var kuerzel = await DrueckeTastenkuerzelAsync(oeffneSicht, startadresse, anfangszahl, abbruchBeiSchreibaufruf);
        return new Sichtbefund(sicht, bedient, kuerzel, _schreibaufrufe.ToArray(), sichtkopf);
    }

    // Die Sicht wird nur neu geladen, wenn der Versuch sie verändert hat: andere Adresse, ein Element weniger sichtbar, ein Fenster offen.
    private async Task SetzeZurueckAsync(Func<Task> oeffneSicht, string startadresse, int anfangszahl)
    {
        await _seite.Keyboard.PressAsync("Escape");
        var adresseGeblieben = _seite.Url == startadresse;
        var lage = await _seite.EvaluateAsync<JsonElement>(Lage);
        var sichtbareUrsprungselemente = lage.GetProperty("sichtbar").GetInt32();
        var fensterOffen = lage.GetProperty("fensterOffen").GetBoolean();
        var istUnveraendert = adresseGeblieben && sichtbareUrsprungselemente >= anfangszahl && !fensterOffen;
        if (istUnveraendert)
        {
            return;
        }

        await LadeSichtAsync(oeffneSicht);
    }

    private async Task<IReadOnlyList<JsonElement>> LadeSichtAsync(Func<Task> oeffneSicht)
    {
        await _seite.GotoAsync("about:blank");
        await oeffneSicht();
        await Task.Delay(700);
        var elemente = await _seite.EvaluateAsync<JsonElement>(MarkiereSichtbare);
        return elemente.EnumerateArray().ToList();
    }

    private async Task<int> BedieneNeuErschienenesAsync()
    {
        var bedient = 0;
        for (var runde = 0; runde < 2; runde++)
        {
            var neu = (await _seite.EvaluateAsync<JsonElement>(MarkiereSichtbare)).EnumerateArray().ToList();
            foreach (var element in neu)
            {
                await BedieneAsync(element.GetProperty("nummer").GetInt32(), element);
                bedient++;
            }

            if (neu.Count == 0)
            {
                break;
            }
        }

        return bedient;
    }

    private async Task BedieneAsync(int nummer, JsonElement element)
    {
        var art = element.GetProperty("art").GetString()!;
        var typ = element.GetProperty("typ").GetString()!;
        var ziel = _seite.Locator($"[{Markierung}='{nummer}']");
        var frist = new LocatorClickOptions { Timeout = 800, Force = true };
        try
        {
            var istTextfeld = art == "textarea" || (art == "input" && typ is "" or "text" or "search" or "number" or "date" or "email" or "url" or "password");
            if (istTextfeld)
            {
                await ziel.FillAsync("x", new LocatorFillOptions { Timeout = 800 });
                await ziel.PressAsync("Enter", new LocatorPressOptions { Timeout = 800 });
                await ziel.BlurAsync(new LocatorBlurOptions { Timeout = 800 });
                return;
            }

            if (art == "select")
            {
                await ziel.EvaluateAsync("s => { s.selectedIndex = s.options.length - 1; s.dispatchEvent(new Event('change', { bubbles: true })); }");
                return;
            }

            await ziel.ClickAsync(frist);
        }
        catch (Exception fehler) when (fehler is PlaywrightException or TimeoutException)
        {
            await VersucheNochmalMitDemEreignisAsync(ziel);
        }

        await Task.Delay(100);
    }

    private static async Task VersucheNochmalMitDemEreignisAsync(ILocator ziel)
    {
        try
        {
            await ziel.DispatchEventAsync("click", null, new LocatorDispatchEventOptions { Timeout = 500 });
        }
        catch (Exception fehler) when (fehler is PlaywrightException or TimeoutException)
        {
        }
    }

    private async Task<int> DrueckeTastenkuerzelAsync(Func<Task> oeffneSicht, string startadresse, int anfangszahl, bool abbruchBeiSchreibaufruf)
    {
        await LadeSichtAsync(oeffneSicht);
        var kombinationen = (await _seite.EvaluateAsync<string[]>("() => [...new Set(window.__tasten || [])]")).ToList();
        var gedrueckt = 0;
        foreach (var kombination in kombinationen)
        {
            try
            {
                await _seite.Keyboard.PressAsync(Taste(kombination));
                gedrueckt++;
                await Task.Delay(150);
            }
            catch (Exception fehler) when (fehler is PlaywrightException or TimeoutException)
            {
            }

            if (abbruchBeiSchreibaufruf && _schreibaufrufe.Count > 0)
            {
                break;
            }

            await SetzeZurueckAsync(oeffneSicht, startadresse, anfangszahl);
        }

        return gedrueckt;
    }

    private static string Taste(string kombination) => kombination.Replace("Umschalt+", "Shift+").Replace("Strg+", "Control+");

    private void BeobachteAnfrage(object? sender, IRequest anfrage)
    {
        var pfad = new Uri(anfrage.Url).AbsolutePath;
        var istApi = pfad.StartsWith("/api/", StringComparison.Ordinal);
        var istSchreibend = SchreibendeMethode.IsMatch(anfrage.Method);
        if (!istApi || !istSchreibend)
        {
            return;
        }

        var aufruf = $"{anfrage.Method} {pfad}";
        var istErlaubt = _erlaubt.Any(muster => muster.IsMatch(aufruf));
        if (istErlaubt)
        {
            return;
        }

        lock (_schreibaufrufe)
        {
            _schreibaufrufe.Add(aufruf);
        }
    }

    [GeneratedRegex("^(POST|PUT|PATCH|DELETE)$")]
    private static partial Regex SchreibendeMethodeMuster();
}
