using System.Collections.Immutable;
using KanbanE.AcceptanceTests.Treiber;
namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class FalscheMethode
{
    // Seit I0031 ist GET /api/boards ein Key-Weg; die Varianten stehen an echten Sitzungswegen (Angriffsmatrix I0031 B6, B7).
    private static readonly ImmutableArray<string> SitzungswegeInPfadvarianten =
    [
        "/API/WER/KEYS", "/api/wer/keys/", "/api/wer/key%73",
        "/API/BOARDS/ENTWICKLUNG/RECHTE", "/api/boards/entwicklung/rechte/",
        "/API/Benutzer", "/api/benutzer/"
    ];

    // Mit Punktsegment kommt die Anfrage nie bis zum Routing (R00118): auch ein Key sieht 400 pfad.ungueltig, nicht 403.
    private static readonly ImmutableArray<string> SitzungswegeMitPunktsegment =
    [
        "/api/wer/./keys", "/api/x/../wer/keys", "/api/%2e%2e/api/wer/keys", "/api/boards/entwicklung/./rechte"
    ];

    private static readonly ImmutableArray<string> SitzungswegeNebenDemRouting =
    [
        "/api//boards", "/api/boards//", "/api/boards;x", "/api/boards%2F"
    ];

    public void DannSindGenauDieFestenWegeUndDerFangwegFuerKeysGeoeffnet()
    {
        var keyWege = Wege().Where(weg => weg.Text("zugangsgrenze") == "auch-key").Select(weg => $"{weg.Text("methode")} {weg.Text("pfad")}");
        Assert.That(keyWege, Is.EquivalentTo(new[]
        {
            "GET /api/wer", "GET /api/benutzer-suche", "GET /api/personen", "GET /api/personen-suche", "GET /api/git-remotes", "GET /api/anwendungen", "GET /api/anwendungen/{kuerzel}",
            "GET /api/transkripte/vorgabe", "GET /api/boards/{slug}/transkripte", "GET /api/boards/{slug}/berichtsbasis",
            // I0079 R00129 K2: die Termine eines Boards lesen auch Agenten mit Key; Setzen: seit I0046 auch der Key als eigene Person.
            "GET /api/boards/{slug}/termine",
            // I0043 R00157: die Spaltenwechsel eines Boards lesen auch Agenten mit Key.
            "GET /api/boards/{slug}/spaltenwechsel",
            // I0074 R00165: die Liste der Reservierungen eines Boards liest auch der Agent mit Key; Freigeben bleibt der Weg von I0037.
            "GET /api/boards/{slug}/reservierungen",
            // I0081 R00131: die Fever-Einstellung eines Boards lesen auch Agenten mit Key; Setzen (PATCH) bleibt Sitzungsweg.
            "GET /api/boards/{slug}/fever",
            // I0031 F0046: die sechs Lesewege der Boards und Aufgaben.
            "GET /api/boards", "GET /api/boards/{slug}", "GET /api/boards/{slug}/spalten/{id}/karten", "GET /api/boards/{slug}/info",
            "GET /api/aufgaben/{guid}", "GET /api/aufgaben/{guid}/kommentare", "GET /api/aufgaben/{guid}/verlauf",
            // I0035 F0112 (R00143): die Liste der sichtbaren Aufgaben und der Direktweg über Kreis und Nummer.
            "GET /api/aufgaben", "GET /api/aufgaben/{kreis}/{nummer}",
            // I0031 F0047: die 19 Schreibwege (R00103 K13).
            "POST /api/boards", "POST /api/boards/{slug}/bewegen", "PUT /api/boards/{slug}/info", "POST /api/aufgaben", "PATCH /api/aufgaben/{guid}",
            "PUT /api/aufgaben/{guid}/herkunft/{element}", "DELETE /api/aufgaben/{guid}/herkunft/{element}", "PUT /api/aufgaben/{guid}/signale/{schluessel}",
            "DELETE /api/aufgaben/{guid}/signale/{schluessel}", "PUT /api/aufgaben/{guid}/zustaendige/{kuerzel}",
            "DELETE /api/aufgaben/{guid}/zustaendige/{kuerzel}", "POST /api/aufgaben/{guid}/kommentare", "POST /api/aufgaben/{guid}/teilaufgaben",
            "PATCH /api/aufgaben/{guid}/teilaufgaben/{id}", "DELETE /api/aufgaben/{guid}/teilaufgaben/{id}",
            "POST /api/aufgaben/{guid}/teilaufgaben/entfernen", "POST /api/aufgaben/{guid}/teilaufgaben/wiederherstellen",
            "POST /api/aufgaben/{guid}/teilaufgaben/{id}/ausgliedern", "POST /api/personen",
            "PUT /api/aufgaben/{guid}/fortschritt", "DELETE /api/aufgaben/{guid}/fortschritt",
            // I0109 R00166: die vier Wege der Abhängigkeiten laufen mit Sitzung und mit Key.
            "PUT /api/aufgaben/{guid}/braucht/{vorgaenger}", "DELETE /api/aufgaben/{guid}/braucht/{vorgaenger}",
            "PUT /api/aufgaben/{guid}/verwandt/{andere}", "DELETE /api/aufgaben/{guid}/verwandt/{andere}",
            // I0036 (R00144): viele Aufgaben in einem Aufruf ändern, auch mit Key.
            "PATCH /api/aufgaben",
            // I0098 R00154 (ADR-0108): die Aufgabe ohne Board anlegen läuft mit Sitzung und mit Key.
            "POST /api/aufgaben/ohne-board",
            // I0096 R00171: viele Aufgaben aus einer Liste anlegen, mit Sitzung und mit Key.
            "POST /api/aufgaben/mehrere",
            // I0122: Commit-Verweise hinterlegen (R00138) liest und schreibt mit Sitzung und mit Key.
            "POST /api/aufgaben/{guid}/commits",
            // I0238 F0056: der Ereignisstrom (R00107 K2).
            "GET /api/ereignisse",
            // I0037 R00145 (ADR-0099): Reservieren und Freigeben einer Aufgabe laufen absichtlich auch mit Key (`.AuchMitKey()`); der Agent reserviert mit seiner Instanzkennung.
            "POST /api/aufgaben/{guid}/reservierung", "DELETE /api/aufgaben/{guid}/reservierung",
            // I0038 R00156 (ADR-0110): die nächste freie Karte ziehen läuft absichtlich auch mit Key; der Agent zieht mit seiner Instanzkennung.
            "POST /api/boards/{slug}/ziehen",
            // I0046 R00147 (ADR-0101): die 14 Einstellungswege, die der Key als eigene Person bedient (nie ein Agent: 403 agent.einstellung-gesperrt).
            "POST /api/boards/{slug}/spalten", "PUT /api/boards/{slug}/spalten/{id}/name", "PUT /api/boards/{slug}/spalten/{id}/stelle", "PATCH /api/boards/{slug}/spalten/{id}/einstellungen", "DELETE /api/boards/{slug}/spalten/{id}",
            "POST /api/boards/{slug}/klassen", "PUT /api/boards/{slug}/klassen/{schluessel}", "DELETE /api/boards/{slug}/klassen/{schluessel}", "PUT /api/boards/{slug}/klassenquelle",
            "POST /api/boards/{slug}/termine", "PUT /api/boards/{slug}/termine/{id}", "DELETE /api/boards/{slug}/termine/{id}",
            "PUT /api/boards/{slug}/rechte/{kuerzel}", "DELETE /api/boards/{slug}/rechte/{kuerzel}",
            "* /api/{**rest}"
        }));
        var jeder = Wege().Where(weg => weg.Text("methode") == "*").Select(weg => weg.Text("pfad"));
        Assert.That(jeder, Is.EqualTo(new[] { "/api/{**rest}" }), "der Fangweg ist der einzige Eintrag mit Methode *");
    }

    // E1 (Angriffsmatrix I0031): die Beschreibung sagt die Wahrheit — kein Weg zeigt auch-key und antwortet mit Key 403 „Sitzung erforderlich“ oder 401.
    public async Task DannNimmtJederKeyWegDenKeyAnAsync()
    {
        var keyWege = Wege().Where(weg => weg.Text("zugangsgrenze") == "auch-key" && weg.Text("methode") != "*").ToList();
        Assert.That(keyWege, Has.Count.EqualTo(70), "Positivkontrolle: die vier Wege der Abhängigkeiten (I0109), 14 Einstellungswege (I0046, I0076), 34 Wege vor I0238 und I0239, beide Fortschrittswege (I0239), der Ereignisstrom (I0238) und das Lesen der Berichtsbasis (I0080), die Termine eines Boards (I0079), die Fever-Einstellung (I0081) das Hinterlegen von Commit-Verweisen (I0122) sowie die Liste der Aufgaben und der Direktweg über Kreis und Nummer (I0035) sowie Reservieren und Freigeben (I0037) sowie die Sammeländerung (I0036) sowie das Ziehen der nächsten Karte (I0038) sowie die Spaltenwechsel eines Boards (I0043) sowie das Anlegen ohne Board (I0098) sowie das Anlegen aus einer Liste (I0096) sowie der Verlauf einer Aufgabe (I0113) sowie die Reservierungen eines Boards (I0074)");
        var befunde = new List<string>();
        foreach (var weg in keyWege)
        {
            var pfad = Beispielpfad(weg.Text("pfad")!);
            var antwort = await RufeAsync(weg.Text("methode")!, pfad, autorisierung: Bearer);
            var istZugesperrt = antwort.Status == 401 || (antwort.Status == 403 && Fehlercode(antwort) == Sitzungskopf);
            if (istZugesperrt)
            {
                befunde.Add($"{weg.Text("methode")} {pfad}: {antwort.Status} {antwort.Inhalt}");
            }
        }

        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    // Jeder Weg mit zugangsgrenze=sitzung bleibt mit seiner eigenen Methode für Keys zu; ein falsch gewähltes Beispiel
    // würde jetzt 404 oder 405 zeigen und die Grenze verdecken, darum fordert der Test genau 403.
    public async Task DannBleibtJederSitzungswegFuerKeysMitSeinerEigenenMethodeZuAsync()
    {
        var sitzungswege = Wege().Where(weg => weg.Text("zugangsgrenze") == "sitzung" || weg.Text("anonym") == "einrichtung").ToList();
        Assert.That(sitzungswege, Has.Count.GreaterThanOrEqualTo(20), "Positivkontrolle: Sitzungswege gelesen");
        Assert.That(sitzungswege.Select(weg => $"{weg.Text("methode")} {weg.Text("pfad")}"),
            Does.Contain("POST /api/boards/{slug}/kopien"));
        Assert.That(sitzungswege.Select(weg => $"{weg.Text("methode")} {weg.Text("pfad")}"), Is.SupersetOf(new[]
        {
            $"PUT {BeschreibungApi.Archivierungsweg}", $"DELETE {BeschreibungApi.Archivierungsweg}", $"GET {BeschreibungApi.Archivliste}",
            $"GET {BeschreibungApi.Boarduebersicht}",
            $"DELETE {BeschreibungApi.Boardloeschweg}", $"GET {BeschreibungApi.Loeschfolgenweg}"
        }));
        var befunde = new List<string>();
        foreach (var weg in sitzungswege)
        {
            var pfad = Beispielpfad(weg.Text("pfad")!);
            var antwort = await RufeAsync(weg.Text("methode")!, pfad, autorisierung: Bearer);
            var geschlossen = antwort.Status == 403 && Fehlercode(antwort) == Sitzungskopf;
            if (!geschlossen)
            {
                befunde.Add($"{weg.Text("methode")} {pfad}: {antwort.Status} {antwort.Inhalt}");
            }
        }

        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    public async Task DannBleibenSitzungswegeInPfadvariantenFuerKeysZuAsync()
    {
        foreach (var pfad in SitzungswegeInPfadvarianten)
        {
            var antwort = await RufeRohAsync("GET", pfad, null, Bearer);
            Assert.That(antwort.Status, Is.EqualTo(403), pfad);
            Assert.That(Fehler(antwort), Is.EqualTo(Sitzungskopf), pfad);
        }
        foreach (var pfad in SitzungswegeMitPunktsegment)
        {
            var antwort = await RufeRohAsync("GET", pfad, null, Bearer);
            Assert.That(PfadUngueltigBefunde(antwort, "GET", pfad), Is.Empty, pfad);
        }
        foreach (var pfad in SitzungswegeNebenDemRouting)
        {
            Pruefe404(await RufeRohAsync("GET", pfad, null, Bearer), $"GET {pfad}");
        }
        var formfehler = await RufeRohAsync("GET", "/api/boards/entwicklung/spalten/abc/karten", null, Bearer);
        Assert.That(formfehler.Status, Is.EqualTo(400), "ein Formfehler der Spalte ist mit Key ein 400, nicht der Fangweg");
        Assert.That(Fehler(formfehler), Is.EqualTo("spalte.ungueltig"));
        foreach (var methode in new[] { "get", "Get" })
        {
            var antwort = await RufeRohAsync(methode, "/api/wer/keys", null, Bearer);
            Assert.That(antwort.Status, Is.EqualTo(403), methode);
            Assert.That(Fehler(antwort), Is.EqualTo(Sitzungskopf), methode);
            var leseweg = await RufeRohAsync(methode, "/api/boards", null, Bearer);
            Assert.That(leseweg.Status, Is.EqualTo(200), methode + ": die Methode gilt ohne Rücksicht auf Groß-/Kleinschreibung wie GET");
        }
        Pruefe405(await RufeRohAsync("DELETE", "/api/boards", null, Bearer, null, "X-HTTP-Method-Override: GET"), Allow("GET", "POST"), "DELETE mit Override GET");
    }
}
