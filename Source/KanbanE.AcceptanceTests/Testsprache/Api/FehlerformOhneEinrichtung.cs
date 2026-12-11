using System.Text;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// Die Einrichtungssperre antwortet vor dem Routing mit 409 (R00112 K12): jede Abweisung während der Einrichtung hat dieselbe Form.
internal sealed class FehlerformOhneEinrichtung : IAsyncDisposable
{
    private readonly FalscheMethodeInDerEinrichtung _welt;

    private FehlerformOhneEinrichtung(FalscheMethodeInDerEinrichtung welt)
    {
        _welt = welt;
    }

    public static async Task<FehlerformOhneEinrichtung> GegebenEineInstanzOhneEinrichtungAsync()
    {
        return new FehlerformOhneEinrichtung(await FalscheMethodeInDerEinrichtung.GegebenEineInstanzOhneEinrichtungAsync());
    }

    public async Task<IReadOnlyList<Fehlerform.Ergebnis>> ProvoziereDieSperreAsync()
    {
        var ergebnisse = new List<Fehlerform.Ergebnis>();
        var nummer = 0;
        foreach (var (methode, pfad, rumpf) in new (string, string, string?)[]
        {
            ("GET", "/api/boards", null), ("POST", "/api/boards", "{\"titel\":1}"), ("GET", "/api/aufgaben/abc", null),
            ("DELETE", "/api/gibt-es-nicht", null), ("PUT", "/api/sitzung", "[]")
        })
        {
            nummer++;
            var weg = new Fehlerweg(methode, pfad, "sitzung", false, rumpf is not null, [], []);
            var probe = new Fehlerprobe(weg, "Einrichtung offen", methode, pfad, rumpf, null, Ausweisart.Keiner, $"MARKE-{nummer}-0-xyz");
            var antwort = await _welt.Instanz.SendeRohMitMethodeAsync(methode, pfad, probe.Zusatzkopfzeilen(), rumpf);
            ergebnisse.Add(new Fehlerform.Ergebnis(probe, antwort, antwort));
        }

        return ergebnisse;
    }

    public async Task<IReadOnlyList<string>> WerteAusAsync(IReadOnlyList<Fehlerform.Ergebnis> ergebnisse)
    {
        await _welt.Instanz.BeendeGeordnetAsync();
        var zeilen = _welt.Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen").ToList();
        return Fehlerform.Befunde(ergebnisse, zeilen);
    }

    public async ValueTask DisposeAsync()
    {
        await _welt.DisposeAsync();
    }
}
