using System.Text.Json;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed record Sitzungsfund(string Ort, string Wert);

internal sealed record Zaehlstand(int OffeneStroeme, int ErzeugteStroeme, int ErzeugteStroemeSeitDemEnde, IReadOnlyList<string> AusstehendeTimer);

// Der Abtaster der Karte #301 (I0255, B1440): liest alles, was die Seite eines Browsers über ein Konto verraten kann — das ganze Dokument einschließlich
// versteckter Knoten, jede Eigenschaft value/checked/selected der Eingaben, jedes Attribut, template.content, Dialoge und Ansageregionen (stehen im Dokument),
// Titel, history.state, window.name, localStorage, sessionStorage und sichtbare Cookies. Die Adressleiste ist ausgenommen (ADR-0012: die Adresse bleibt).
// Das Zählwerk ersetzt EventSource, setTimeout und setInterval vor jedem Skript der Seite und zählt offene Ströme und ausstehende Timer samt Herkunftsdatei.
internal static class Sitzungsscan
{
    private const string Sammeln = """
        () => {
          const quellen = [];
          const nimm = (ort, text) => { if (text !== null && text !== undefined && String(text).length > 0) quellen.push([ort, String(text)]); };
          const wo = e => { const w = []; for (let x = e; x && x !== document.body && w.length < 4; x = x.parentElement) w.push(x.tagName.toLowerCase() + (x.id ? '#' + x.id : '')); return w.join(' < '); };
          nimm('outerHTML', document.documentElement.outerHTML);
          nimm('document.title', document.title);
          for (const e of document.querySelectorAll('*')) {
            const tag = e.tagName.toLowerCase();
            for (const a of e.attributes) nimm('<' + tag + ' ' + a.name + '> in ' + wo(e), a.name + '=' + a.value);
            if (tag === 'input' || tag === 'textarea' || tag === 'select') {
              nimm('<' + tag + '>.value', e.value);
              if (tag === 'input' && (e.type === 'checkbox' || e.type === 'radio')) nimm('<input>.checked', e.checked ? e.value : '');
              if (tag === 'select') for (const o of e.options) if (o.selected) nimm('<option>.selected', o.value + ' ' + o.text);
            }
            if (tag === 'template') nimm('template.content in #' + e.id, e.innerHTML);
            if (e.shadowRoot) nimm('shadowRoot', e.shadowRoot.innerHTML);
          }
          for (const speicher of [['localStorage', window.localStorage], ['sessionStorage', window.sessionStorage]]) {
            try {
              for (let i = 0; i < speicher[1].length; i++) { const k = speicher[1].key(i); nimm(speicher[0] + ' Schlüssel', k); nimm(speicher[0] + ' Wert', speicher[1].getItem(k)); }
            } catch (e) { }
          }
          nimm('document.cookie', document.cookie);
          nimm('window.name', window.name);
          try { nimm('history.state', JSON.stringify(history.state)); } catch (e) { }
          return quellen;
        }
        """;

    private const string Textknoten = """
        () => {
          const texte = [];
          const lauf = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
          for (let k = lauf.nextNode(); k; k = lauf.nextNode()) {
            const eltern = k.parentElement && k.parentElement.tagName.toLowerCase();
            if (eltern === 'script' || eltern === 'style') continue;
            const text = k.textContent.replace(/\s+/g, ' ').trim();
            if (text.length > 0) {
              const weg = [];
              for (let e = k.parentElement; e && e !== document.body && weg.length < 4; e = e.parentElement) weg.push(e.tagName.toLowerCase() + (e.id ? '#' + e.id : '') + (e.className && typeof e.className === 'string' ? '.' + e.className.split(' ')[0] : ''));
              texte.push(text + ' @ ' + weg.join(' < '));
            }
          }
          for (const t of document.querySelectorAll('template')) {
            const l2 = document.createTreeWalker(t.content, NodeFilter.SHOW_TEXT);
            for (let k = l2.nextNode(); k; k = l2.nextNode()) { const text = k.textContent.replace(/\s+/g, ' ').trim(); if (text.length > 0) texte.push(text + ' @ template'); }
          }
          return texte;
        }
        """;

    private const string Zaehlwerk = """
        (() => {
          const z = window.__zaehlwerk = { strome: [], erzeugtBeiEnde: 0, timer: new Map() };
          const Echt = window.EventSource;
          function Ersatz(url, optionen) { const s = new Echt(url, optionen); z.strome.push(s); return s; }
          Ersatz.prototype = Echt.prototype;
          Ersatz.CONNECTING = Echt.CONNECTING; Ersatz.OPEN = Echt.OPEN; Ersatz.CLOSED = Echt.CLOSED;
          window.EventSource = Ersatz;
          const herkunft = () => { const m = /\/([a-z0-9-]+\.js)/.exec(new Error().stack.split('\n').slice(2).join('\n')); return m ? m[1] : '?'; };
          const echtesTimeout = window.setTimeout.bind(window), echtesInterval = window.setInterval.bind(window);
          window.setTimeout = function (f, ms, ...rest) {
            if (typeof f !== 'function') return echtesTimeout(f, ms, ...rest);
            const ort = herkunft();
            const id = echtesTimeout(function () { z.timer.delete(id); return f.apply(this, arguments); }, ms, ...rest);
            z.timer.set(id, 'setTimeout ' + ort + ' ' + (ms ?? 0));
            return id;
          };
          window.setInterval = function (f, ms, ...rest) {
            const id = echtesInterval(f, ms, ...rest);
            z.timer.set(id, 'setInterval ' + herkunft() + ' ' + (ms ?? 0));
            return id;
          };
          const echtesClear = window.clearTimeout.bind(window), echtesClearI = window.clearInterval.bind(window);
          window.clearTimeout = function (id) { z.timer.delete(id); return echtesClear(id); };
          window.clearInterval = function (id) { z.timer.delete(id); return echtesClearI(id); };
        })();
        """;

    public static Task InstalliereZaehlwerkAsync(IBrowserContext kontext) => kontext.AddInitScriptAsync(Zaehlwerk);

    public static Task MarkiereDasEndeAsync(IPage seite) => seite.EvaluateAsync("() => { window.__zaehlwerk.erzeugtBeiEnde = window.__zaehlwerk.strome.length; }");

    public static async Task<Zaehlstand> ZaehleAsync(IPage seite)
    {
        var stand = await seite.EvaluateAsync<JsonElement>("""
            () => ({
              offen: window.__zaehlwerk.strome.filter(s => s.readyState !== 2).length,
              erzeugt: window.__zaehlwerk.strome.length,
              seitEnde: window.__zaehlwerk.strome.length - window.__zaehlwerk.erzeugtBeiEnde,
              timer: Array.from(window.__zaehlwerk.timer.values())
            })
            """);
        return new Zaehlstand(stand.GetProperty("offen").GetInt32(), stand.GetProperty("erzeugt").GetInt32(), stand.GetProperty("seitEnde").GetInt32(),
            stand.GetProperty("timer").EnumerateArray().Select(zeile => zeile.GetString()!).ToList());
    }

    public static async Task<IReadOnlyList<Sitzungsfund>> TasteAsync(IPage seite, IEnumerable<string> werte)
    {
        var quellen = await seite.EvaluateAsync<JsonElement>(Sammeln);
        var funde = new List<Sitzungsfund>();
        foreach (var quelle in quellen.EnumerateArray())
        {
            var ort = quelle[0].GetString()!;
            var text = quelle[1].GetString()!;
            var entschluesselt = Uri.UnescapeDataString(text);
            foreach (var wert in werte)
            {
                var gefunden = text.Contains(wert, StringComparison.OrdinalIgnoreCase) || entschluesselt.Contains(wert, StringComparison.OrdinalIgnoreCase);
                if (gefunden)
                {
                    funde.Add(new Sitzungsfund(ort, wert));
                }
            }
        }

        return funde.DistinctBy(fund => (fund.Ort, fund.Wert)).ToList();
    }

    public static async Task<IReadOnlyList<string>> TextknotenAsync(IPage seite) => (await seite.EvaluateAsync<string[]>(Textknoten)).ToList();

    // Was nach dem Ende mehr Text trägt als eine frisch geladene Seite: Mehrfachmengen-Differenz, damit „3 Karten“ als zweiter Überschuss gemeldet wird, auch wenn der Text
    // frisch einmal vorkommt. Jeder Überschuss mit seinem Text; die erlaubte Ansage zieht der Aufrufer ab.
    public static IReadOnlyList<string> Ueberschuss(IReadOnlyList<string> frisch, IReadOnlyList<string> nachDemEnde)
    {
        var rest = frisch.GroupBy(Text).ToDictionary(gruppe => gruppe.Key, gruppe => gruppe.Count());
        var mehr = new List<string>();
        foreach (var eintrag in nachDemEnde)
        {
            var text = Text(eintrag);
            if (rest.TryGetValue(text, out var anzahl) && anzahl > 0)
            {
                rest[text] = anzahl - 1;
                continue;
            }

            mehr.Add(eintrag);
        }

        return mehr;
    }

    // Verglichen wird der Text; der Ort („ @ …“) hilft nur beim Finden des Überschusses.
    public static string Text(string eintrag)
    {
        var ende = eintrag.LastIndexOf(" @ ", StringComparison.Ordinal);
        return ende < 0 ? eintrag : eintrag[..ende];
    }
}
