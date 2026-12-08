using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class SpaltenlisteImBrowser(IPage seite, string kennung)
{
    private ILocator Tabelle => seite.Locator(kennung);

    public async Task<string[]> LiesSpaltenueberschriftenAsync()
    {
        var baum = await Tabelle.AriaSnapshotAsync();
        return Regex.Matches(baum, """(?m)^\s*- columnheader "([^"]+)"(?=[:\r\n]|$)""")
            .Select(treffer => treffer.Groups[1].Value).ToArray();
    }

    public async Task<int[]> LiesZellzahlenAsync()
    {
        var zeilen = await Tabelle.GetByRole(AriaRole.Row).AllAsync();
        var anzahlJeZeile = new List<int>();
        foreach (var zeile in zeilen)
        {
            var zellen = await zeile.GetByRole(AriaRole.Cell).CountAsync();
            var zeilenkoepfe = await zeile.GetByRole(AriaRole.Rowheader).CountAsync();
            anzahlJeZeile.Add(zellen + zeilenkoepfe);
        }

        return anzahlJeZeile.ToArray();
    }

    public async Task<Kopfzeilenmessung> MissKopfzeileAsync()
    {
        var json = await Tabelle.Locator("thead > tr, [role=row]:has(> [role=columnheader])").EvaluateAsync<string>("""
            kopf => {
              const rect = kopf.getBoundingClientRect();
              const stil = getComputedStyle(kopf);
              return JSON.stringify({
                Breite: rect.width, Hoehe: rect.height,
                IstGeclippt: stil.clipPath === 'inset(50%)',
                IstAbsolutPositioniert: stil.position === 'absolute',
                HatUeberbreite: document.documentElement.scrollWidth > document.documentElement.clientWidth
              });
            }
            """);
        var messung = JsonSerializer.Deserialize<Kopfzeilenmessung>(json);
        if (messung is null)
        {
            throw new InvalidOperationException("Der Browser lieferte keine Kopfzeilenmessung.");
        }

        return messung;
    }

    public Task<Textkontrastmessung[]> MissFeldnamenAsync() =>
        new FeldkontrastImBrowser(seite).MissTextkontrastAsync(
            $"{kennung} :is(.personen-feldname, .rechte-feldname, .benutzer-feldname, .keys-feldname)");

    public async Task<string> LiesZelleMitWertAsync(string wert)
    {
        var wertDomElement = seite.GetByText(wert, new() { Exact = true });
        var zelle = Tabelle.Locator("[role=cell]").Filter(new() { Has = wertDomElement }).First;
        return await zelle.AriaSnapshotAsync();
    }
}

internal sealed record Kopfzeilenmessung(double Breite, double Hoehe, bool IstGeclippt, bool IstAbsolutPositioniert, bool HatUeberbreite);
