using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    public FeldkontrastImBrowser Feldkontrast => new(_seite);

    public Task<Ringmessung> MissPasswortringNachTabAsync() =>
        Feldkontrast.MissRingNachTabAsync("#anmeldename-anmeldung", "#passwort-anmeldung");

    public async Task ZeigeFeldansichtAsync(Feldansicht ansicht)
    {
        await _seite.GotoAsync("about:blank");
        if (ansicht.NurSchmal)
        {
            await Feldkontrast.StelleDarstellungEinAsync(Feldthema.Hell, Feldansicht.SchmaleBreite);
        }

        await OeffneAsync(ansicht.Pfad);
        const int NavigationsfristInMillisekunden = 12000;
        foreach (var ausloeser in ansicht.AusloeserInReihenfolge())
        {
            await _seite.Locator(ausloeser).ClickAsync(new() { Timeout = NavigationsfristInMillisekunden });
        }

        await _seite.Locator(ansicht.SichtbaresFeld).WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = NavigationsfristInMillisekunden });
    }
}

internal sealed class Feldansicht(string name, string pfad, string sichtbaresFeld, params string[] ausloeser)
{
    public const int SchmaleBreite = 360;
    private readonly string[] _ausloeser = [..ausloeser];

    public string Name { get; } = name;
    public string Pfad { get; } = pfad;
    public string SichtbaresFeld { get; } = sichtbaresFeld;
    public bool NurSchmal { get; init; }

    // Die Ansicht hat nur Kreuzkästchen oder Radioknöpfe, keine Textfelder: gemessen wird der Fokusring der Wahlfelder, nicht der Rand von Textfeldern.
    public bool NurWahlfelder { get; init; }

    public IEnumerable<string> AusloeserInReihenfolge()
    {
        foreach (var schritt in _ausloeser)
        {
            yield return schritt;
        }
    }
}
