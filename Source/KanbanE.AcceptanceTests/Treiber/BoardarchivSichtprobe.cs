using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class BoardarchivSichtprobe(Testinstanz instanz)
{
    public async Task PruefeVerborgenUeberAlleBoardwegeAsync(string slug, string[] cookies, string superadmin, string key)
    {
        const string boardpfad = "/api/boards/{slug}";
        var muster = new Archivroute[]
        {
            new("GET", boardpfad),
            new("GET", boardpfad + "/spalten/{id}/karten"),
            new("POST", BeschreibungApi.Spaltenweg, """{"name":"Probe"}"""),
            new("PUT", BeschreibungApi.Spaltennameweg, """{"name":"Probe"}"""),
            new("PUT", BeschreibungApi.Spaltenstelleweg, """{"index":0}"""),
            new("PATCH", BeschreibungApi.Spalteneinstellungenweg, """{"farbe":"teal"}"""),
            new("DELETE", BeschreibungApi.Spaltenentfernenweg),
            new("POST", boardpfad + "/benutzt"),
            new("POST", boardpfad + "/bewegen", """{"aufgabe":"0d9a3f10-7b6c-4c53-9a1d-2c2f4d0a1b11","spalte":1,"index":0}"""),
            new("POST", boardpfad + "/ziehen", """{"von":"Zu erledigen"}"""),
            new("GET", boardpfad + "/info"),
            new("PUT", boardpfad + "/info", """{"text":"Probe","version":1}"""),
            new("PUT", boardpfad + "/titel", """{"titel":"Probe"}"""),
            new("POST", boardpfad + "/kopien", """{"titel":"Probekopie"}"""),
            new("GET", boardpfad + "/rechte"),
            new("PUT", boardpfad + "/rechte/{kuerzel}", """{"stufe":"eingeladen"}"""),
            new("DELETE", boardpfad + "/rechte/{kuerzel}"),
            new("GET", BeschreibungApi.Transkriptweg),
            new("PUT", BeschreibungApi.Transkriptweg, """{"erfassen":false}"""),
            new("DELETE", BeschreibungApi.Transkriptweg),
            new("PUT", boardpfad + "/nummernkreis", """{"kreis":"eigen"}""", NurSuperadmin: true),
            new("POST", BeschreibungApi.Klassenweg, """{"schluessel":"neu","bezeichnung":"Neu","farbe":"red"}"""),
            new("PUT", BeschreibungApi.Klasseneinzelweg, """{"bezeichnung":"Neu","farbe":"red"}"""),
            new("DELETE", BeschreibungApi.Klasseneinzelweg),
            new("PUT", BeschreibungApi.Klassenquelleweg, """{"quelle":"keine"}"""),
            new("GET", BeschreibungApi.Berichtsbasisweg),
            new("PUT", BeschreibungApi.Rechnenabweg, """{"datum":"2026-11-01"}"""),
            new("PUT", BeschreibungApi.Erledigtheisstweg, """{"spalteId":null}"""),
            new("GET", BeschreibungApi.Termineweg),
            new("POST", BeschreibungApi.Termineweg, """{"name":"Probe","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick"}"""),
            new("PUT", BeschreibungApi.Termineinzelweg, """{"name":"Probe","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick","version":1}"""),
            new("DELETE", BeschreibungApi.Termineinzelweg),
            new("GET", BeschreibungApi.Feverweg),
            new("GET", BeschreibungApi.Spaltenwechselweg),
            new("GET", BeschreibungApi.Reservierungenweg),
            new("PATCH", BeschreibungApi.Feverweg, """{"puffer":5}"""),
            new("PUT", BeschreibungApi.Anwendungsbindungsweg),
            new("DELETE", BeschreibungApi.Anwendungsbindungsweg)
        };
        var wege = instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.endpunkt" &&
            zeile.Text("pfad")?.StartsWith(boardpfad, StringComparison.Ordinal) == true && !IstVerwaltungsweg(zeile)).ToArray();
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

    // Administratoren dürfen archivierte Boards ausdrücklich verwalten; diese Wege haben eigene Rollenproben.
    private static bool IstVerwaltungsweg(Protokollzeile zeile) =>
        zeile.Text("pfad") is BeschreibungApi.Archivierungsweg or BeschreibungApi.Loeschfolgenweg
        || (zeile.Text("pfad") == BeschreibungApi.Boardloeschweg && zeile.Text("methode") == "DELETE");

    private async Task PruefeVerborgenAsync(Archivroute weg, string slug, string? cookie, string? key, int status) =>
        await PruefeGleichAsync($"{weg.Methode} {weg.Route}", FrageBoardwegAsync(weg, slug, cookie, key),
            FrageBoardwegAsync(weg, "gibt-es-nicht", cookie, key), status);

    // Der Vergleich je Weg ist das Kriterium (R00108): Status, Inhaltstyp und Rumpf des archivierten Boards sind byte-gleich
    // zu denen desselben Weges für einen unbekannten Slug; der erwartete Status schließt aus, dass beide gleich falsch antworten.
    private static async Task PruefeGleichAsync(string weg, Task<Apiantwort> archiviertTask, Task<Apiantwort> unbekanntTask, int status,
        string? code = null)
    {
        var vorhanden = await archiviertTask;
        var unbekannt = await unbekanntTask;
        Assert.That(vorhanden.Status, Is.EqualTo(status), $"{weg}: {vorhanden.Inhalt}");
        Assert.That(vorhanden.Status, Is.EqualTo(unbekannt.Status), weg);
        if (code is not null)
        {
            Assert.That(unbekannt.Inhalt, Does.Contain($"\"{code}\""), $"{weg}: Der Weg lehnt aus einem anderen Grund ab als wegen des unbekannten Boards.");
        }

        Assert.That(vorhanden.Koerperbytes.Span.SequenceEqual(unbekannt.Koerperbytes.Span), Is.True,
            $"{weg}: {vorhanden.Inhalt} gegen {unbekannt.Inhalt}");
        Assert.That(vorhanden.Kopfzeilen.Single(kopf => kopf.StartsWith("content-type:", StringComparison.Ordinal)),
            Is.EqualTo(unbekannt.Kopfzeilen.Single(kopf => kopf.StartsWith("content-type:", StringComparison.Ordinal))), weg);
    }

    private Task<Apiantwort> FrageBoardwegAsync(Archivroute weg, string slug, string? cookie, string? key)
    {
        var pfad = weg.Route.Replace("{slug}", slug, StringComparison.Ordinal).Replace("/spalten/{id}", "/spalten/1", StringComparison.Ordinal).Replace("/termine/{id}", "/termine/1", StringComparison.Ordinal)
            .Replace("{kuerzel}", "jb", StringComparison.Ordinal).Replace("{schluessel}", "bug", StringComparison.Ordinal);
        return instanz.SendeAsync(new Apianfrage(new HttpMethod(weg.Methode), pfad, weg.Rumpf, "application/json",
            Cookie: cookie, Autorisierung: key, KoerperbytesLesen: true));
    }

    private sealed record Archivroute(string Methode, string Route, string? Rumpf = null, bool NurSuperadmin = false);
}
