using System.Collections.Immutable;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class FalscheMethode
{
    private const string Aufgabe = "/api/aufgaben/11111111-1111-1111-1111-111111111111";

    // Pfade, die das Routing dem Muster /api/boards zuordnet (geprobt: GET ergibt dort 200): PUT ist ein 405 mit Allow.
    private static readonly ImmutableArray<string> BoardsPfadeImRouting =
    [
        "/API/BOARDS", "/api/boards/", "/api/board%73"
    ];

    // Seit R00118 erreicht ein Punktsegment das Routing nie: jede Methode bekommt 400 pfad.ungueltig, nie 405 mit Allow.
    private static readonly ImmutableArray<string> BoardsPfadeMitPunktsegment =
    [
        "/api/boards/.", "/api/./boards", "/./api/boards", "/api/x/../boards", "/api/%2e%2e/api/boards"
    ];

    // Pfade, die das Routing nicht zuordnet: GET landet im Fangweg, ein 405 mit Allow GET wäre gelogen.
    private static readonly ImmutableArray<string> BoardsPfadeNebenDemRouting =
    [
        "/api//boards", "/api/boards//", "/api/boards;x", "/api/boards%2F", "/api/boards%252F"
    ];

    // Pfade, die die Anmeldepflicht nicht als /api sieht: dort entsteht nie ein 405 (Orakel ohne Ausweis).
    private static readonly ImmutableArray<string> PfadeAusserhalbVonApi = ["//api/boards", "//api/wer", "/api%2Fboards", "/apix"];

    public async Task DannSagtAllowAnJederPfadvarianteDieWahrheitAsync()
    {
        var cookie = await MiAsync();
        foreach (var pfad in BoardsPfadeImRouting)
        {
            Pruefe405(await RufeRohAsync("PUT", pfad, cookie), Allow("GET", "POST"), $"PUT {pfad}");
            Assert.That((await RufeRohAsync("GET", pfad, cookie)).Status, Is.EqualTo(200), $"GET {pfad} erreicht den echten Weg");
        }
        foreach (var pfad in BoardsPfadeMitPunktsegment)
        {
            foreach (var methode in new[] { "PUT", "GET" })
            {
                Assert.That(PfadUngueltigBefunde(await RufeRohAsync(methode, pfad, cookie), methode, pfad), Is.Empty, $"{methode} {pfad}");
            }
        }
        foreach (var pfad in BoardsPfadeNebenDemRouting)
        {
            Pruefe404(await RufeRohAsync("PUT", pfad, cookie), $"PUT {pfad}");
            Pruefe404(await RufeRohAsync("GET", pfad, cookie), $"GET {pfad}");
        }
        foreach (var pfad in PfadeAusserhalbVonApi)
        {
            var antwort = await RufeRohAsync("PUT", pfad, cookie);
            Assert.That(antwort.Status, Is.EqualTo(404), pfad);
            Assert.That(AllowVon(antwort), Is.Empty, pfad);
            var ohneAusweis = await RufeRohAsync("PUT", pfad);
            Assert.That(ohneAusweis.Status, Is.EqualTo(404), $"{pfad} ohne Ausweis: kein 401, kein 405");
            Assert.That(AllowVon(ohneAusweis), Is.Empty, pfad);
        }
    }

    public async Task DannFolgenDiePfadwerteDerRoutentabelleAsync()
    {
        var cookie = await MiAsync();
        const string karten = "/api/boards/entwicklung/spalten/{0}/karten";
        foreach (var wert in new[] { "1", "-1" })
        {
            Pruefe405(await RufeRohAsync("DELETE", string.Format(karten, wert), cookie), "GET", $"DELETE mit Spalte {wert}");
            Assert.That(Fehlercode(await RufeAsync("GET", string.Format(karten, wert), cookie)), Is.Not.EqualTo("weg.unbekannt"), "GET erreicht den Weg");
        }
        foreach (var wert in new[] { "abc", "99999999999" })
        {
            Pruefe405(await RufeRohAsync("DELETE", string.Format(karten, wert), cookie), "GET", $"DELETE mit Spalte {wert}");
            PruefeAbgewiesen(await RufeAsync("GET", string.Format(karten, wert), cookie), 400, "spalte.ungueltig", $"GET mit Spalte {wert}");
        }
    }

    public async Task DannNenntAllowDieVereinigungAllerTreffendenMusterAsync()
    {
        var cookie = await MiAsync();
        Pruefe405(await RufeRohAsync("POST", Aufgabe, cookie), Allow("GET", "PATCH"), "POST /api/aufgaben/<guid>");
        Pruefe405(await RufeRohAsync("POST", "/api/aufgaben/abc", cookie), Allow("GET", "PATCH"), "POST /api/aufgaben/abc");
        Pruefe405(await RufeRohAsync("GET", "/api/boards/entwicklung/rechte/mi", cookie), Allow("PUT", "DELETE"), "GET rechte/mi");
        Pruefe405(await RufeRohAsync("POST", "/api/benutzer/suche", cookie), Allow("DELETE"), "POST /api/benutzer/suche");
        Pruefe405(await RufeRohAsync("POST", "/api/boards/entwicklung/rechte", cookie), Allow("GET"), "POST rechte");
    }

    public async Task DannBleibtDerElementwegMitRohpfadEineBenannteAusnahmeAsync()
    {
        var cookie = await MiAsync();
        var herkunft = $"{Aufgabe}/herkunft";
        Pruefe405(await RufeRohAsync("GET", $"{herkunft}/kd:a%2Fb", cookie), Allow("PUT", "DELETE"), "GET Element mit %2F: die Ausnahme der Matrix (E4)");
        Pruefe405(await RufeRohAsync("GET", $"{herkunft}/Marke-Verweis-195", cookie), Allow("PUT", "DELETE"), "GET Element");
        Pruefe404(await RufeRohAsync("PUT", $"{herkunft}/a/b", cookie), "PUT mit vier Segmenten");
    }

    public async Task DannHatJederPfadEntwederEineAuskunftOderNurDenFangwegAsync()
    {
        var cookie = await MiAsync();
        var pfade = BoardsPfadeImRouting.Concat(BoardsPfadeNebenDemRouting).Concat(["/api/boards/entwicklung/spalten/1/karten",
            "/api/boards/entwicklung/spalten/abc/karten", "/api/boards/entwicklung/rechte/mi", "/api/gibt-es-nicht", Aufgabe, "/api"]);
        var befunde = new List<string>();
        foreach (var pfad in pfade)
        {
            var antworten = new Dictionary<string, Rohantwort>();
            foreach (var methode in new[] { "GET", "POST", "PUT", "PATCH", "DELETE" })
            {
                antworten[methode] = await RufeRohAsync(methode, pfad, cookie);
            }
            foreach (var (methode, antwort) in antworten.Where(paar => paar.Value.Status == 405))
            {
                foreach (var genannt in AllowVon(antwort).Split(", "))
                {
                    if (IstDerFangweg(antworten[genannt]))
                    {
                        befunde.Add($"{methode} {pfad}: Allow nennt {genannt}, das im Fangweg endet");
                    }
                }
            }
            var unbekannt = antworten.Where(paar => IstDerFangweg404(paar.Value)).Select(paar => paar.Key).ToList();
            var gemischt = unbekannt.Count > 0 && unbekannt.Count < antworten.Count;
            if (gemischt)
            {
                befunde.Add($"{pfad}: 404 weg.unbekannt nur für {string.Join(", ", unbekannt)}, andere Methoden erreichen einen Weg ohne 405");
            }
        }

        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    private static bool IstDerFangweg(Rohantwort antwort) => IstDerFangweg404(antwort) || IstDerFangweg405(antwort);

    private static bool IstDerFangweg404(Rohantwort antwort) => antwort.Status == 404 && System.Text.Encoding.UTF8.GetString(antwort.Koerper) == Unbekannt;

    private static bool IstDerFangweg405(Rohantwort antwort) => antwort.Status == 405 && System.Text.Encoding.UTF8.GetString(antwort.Koerper) == NichtErlaubt;
}
