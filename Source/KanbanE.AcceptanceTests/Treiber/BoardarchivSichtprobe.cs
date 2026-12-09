using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class BoardarchivSichtprobe(Testinstanz instanz)
{
    public async Task PruefeVerborgenUeberAlleBoardwegeAsync(string slug, string[] cookies, string superadmin, string key)
    {
        const string boardpfad = "/api/boards/{slug}";
        var muster = new Archivroute[]
        {
            new("GET", boardpfad),
            new("GET", boardpfad + "/spalten/{id:int}/karten"),
            new("POST", boardpfad + "/benutzt"),
            new("POST", boardpfad + "/bewegen", """{"aufgabe":"0d9a3f10-7b6c-4c53-9a1d-2c2f4d0a1b11","spalte":1,"index":0}"""),
            new("GET", boardpfad + "/info"),
            new("PUT", boardpfad + "/info", """{"text":"Probe","version":1}"""),
            new("PUT", boardpfad + "/titel", """{"titel":"Probe"}"""),
            new("POST", boardpfad + "/kopien", """{"titel":"Probekopie"}"""),
            new("GET", boardpfad + "/rechte"),
            new("PUT", boardpfad + "/rechte/{kuerzel}", """{"stufe":"eingeladen"}"""),
            new("DELETE", boardpfad + "/rechte/{kuerzel}"),
            new("GET", boardpfad + "/transkripte"),
            new("PUT", boardpfad + "/nummernkreis", """{"kreis":"eigen"}""", NurSuperadmin: true)
        };
        var wege = instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.endpunkt" &&
            zeile.Text("pfad")?.StartsWith(boardpfad, StringComparison.Ordinal) == true && zeile.Text("pfad") != BeschreibungApi.Archivierungsweg).ToArray();
        Assert.That(wege.Select(weg => (weg.Text("methode"), weg.Text("pfad"))),
            Is.EquivalentTo(muster.Select(weg => (weg.Methode, weg.Route))));
        foreach (var weg in muster)
        {
            await PruefeVerborgenAsync(weg, slug, superadmin, null, 404);
            if (!weg.NurSuperadmin)
            {
                foreach (var cookie in cookies)
                {
                    await PruefeVerborgenAsync(weg, slug, cookie, null, 404);
                }
            }

            var erlaubtKey = wege.Single(eintrag => eintrag.Text("methode") == weg.Methode && eintrag.Text("pfad") == weg.Route)
                .Text("zugangsgrenze") == "auch-key";
            var statusMitKey = 403;
            if (erlaubtKey)
            {
                statusMitKey = 404;
            }
            await PruefeVerborgenAsync(weg, slug, null, key, statusMitKey);
        }
    }

    private async Task PruefeVerborgenAsync(Archivroute weg, string slug, string? cookie, string? key, int status)
    {
        var vorhanden = await FrageBoardwegAsync(weg, slug, cookie, key);
        var unbekannt = await FrageBoardwegAsync(weg, "gibt-es-nicht", cookie, key);
        Assert.That(vorhanden.Status, Is.EqualTo(status), $"{weg.Methode} {weg.Route}: {vorhanden.Inhalt}");
        Assert.That(vorhanden.Status, Is.EqualTo(unbekannt.Status));
        Assert.That(vorhanden.Koerperbytes.Span.SequenceEqual(unbekannt.Koerperbytes.Span), Is.True, $"{weg.Methode} {weg.Route}");
        Assert.That(vorhanden.Kopfzeilen.Single(kopf => kopf.StartsWith("content-type:", StringComparison.Ordinal)),
            Is.EqualTo(unbekannt.Kopfzeilen.Single(kopf => kopf.StartsWith("content-type:", StringComparison.Ordinal))));
    }

    private Task<Apiantwort> FrageBoardwegAsync(Archivroute weg, string slug, string? cookie, string? key)
    {
        var pfad = weg.Route.Replace("{slug}", slug, StringComparison.Ordinal).Replace("{id:int}", "1", StringComparison.Ordinal)
            .Replace("{kuerzel}", "jb", StringComparison.Ordinal);
        return instanz.SendeAsync(new Apianfrage(new HttpMethod(weg.Methode), pfad, weg.Rumpf, "application/json",
            Cookie: cookie, Autorisierung: key, KoerperbytesLesen: true));
    }

    private sealed record Archivroute(string Methode, string Route, string? Rumpf = null, bool NurSuperadmin = false);
}
