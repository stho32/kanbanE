using System.Text.Json;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed record Domfund(string Ort, string Wert);

// Tastet eine geladene Seite nach Suchwerten ab (Angriffsmatrix I0090 U1–U6, U12, B1375): sichtbarer Text, Titel, Adresse, jedes Attribut jedes Elements (also
// aria-label, title, alt, placeholder, id, class, href und alle data-*), die Eigenschaft value, der gesamte Dokumenttext einschließlich versteckter Teile und
// Vorlagen, Schlüssel und Werte von localStorage und sessionStorage, Cookies und history.state. Das eingetippte Suchfeld (ausserhalbVonId) zählt als Eingabe
// des Nutzers und bleibt außen vor.
internal static class Domscan
{
    private const string Sammeln = """
        (ausnahme) => {
          const quellen = [];
          const nimm = (ort, text) => { if (text !== null && text !== undefined && String(text).length > 0) quellen.push([ort, String(text)]); };
          nimm('innerText', document.body.innerText);
          nimm('document.title', document.title);
          nimm('location', decodeURIComponent(location.href));
          nimm('outerHTML', document.documentElement.outerHTML);
          for (const e of document.querySelectorAll('*')) {
            const tag = e.tagName.toLowerCase();
            const istAusnahme = ausnahme && e.id === ausnahme;
            if (!istAusnahme) {
              for (const a of e.attributes) nimm('<' + tag + ' ' + a.name + '>', a.name + '=' + a.value);
              if ('value' in e) nimm('<' + tag + '>.value', e.value);
            }
            if (tag === 'template') nimm('template', e.innerHTML);
          }
          for (const speicher of [['localStorage', window.localStorage], ['sessionStorage', window.sessionStorage]]) {
            try {
              for (let i = 0; i < speicher[1].length; i++) { const k = speicher[1].key(i); nimm(speicher[0] + ' Schlüssel', k); nimm(speicher[0] + ' Wert', speicher[1].getItem(k)); }
            } catch (e) { }
          }
          nimm('document.cookie', document.cookie);
          try { nimm('history.state', JSON.stringify(history.state)); } catch (e) { }
          return quellen;
        }
        """;

    public static async Task<IReadOnlyList<Domfund>> TasteAsync(IPage seite, IReadOnlyList<string> suchwerte, string? ausserhalbVonId = null)
    {
        var quellen = await seite.EvaluateAsync<JsonElement>(Sammeln, ausserhalbVonId);
        var funde = new List<Domfund>();
        foreach (var quelle in quellen.EnumerateArray())
        {
            var ort = quelle[0].GetString()!;
            var text = quelle[1].GetString()!;
            foreach (var wert in suchwerte)
            {
                var gefunden = text.Contains(wert, StringComparison.OrdinalIgnoreCase) || Uri.UnescapeDataString(text).Contains(wert, StringComparison.OrdinalIgnoreCase);
                if (gefunden)
                {
                    funde.Add(new Domfund(ort, wert));
                }
            }
        }

        return funde.DistinctBy(fund => (fund.Ort, fund.Wert)).ToList();
    }

    public static Task<string> SichtbarerTextAsync(IPage seite) => seite.EvaluateAsync<string>("() => document.body.innerText.replace(/\\s+/g, ' ').trim()");
}
