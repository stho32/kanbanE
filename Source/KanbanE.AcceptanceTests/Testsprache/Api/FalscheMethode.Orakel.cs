using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class FalscheMethode
{
    private const string MarkeVerweis = "Marke-Verweis-195";
    private const string MarkeKuerzel = "marke-kuerzel-195";
    private const string MarkeSuche = "Marke-Suche-195";

    public async Task DannHaengtDieAntwortNurAmPfadmusterAsync()
    {
        var mi = await MiAsync();
        var karte = await _welt.GegebenKarteInSpalteAsync("Orakelprobe", "Zu erledigen");
        var paare = new (string Methode, string Sichtbar, string Anderes)[]
        {
            ("PATCH", "/api/boards/entwicklung", "/api/boards/personal"),
            ("PATCH", "/api/boards/entwicklung", "/api/boards/gibt-es-nicht"),
            ("GET", "/api/benutzer/sa", $"/api/benutzer/{MarkeKuerzel}"),
            ("DELETE", $"/api/aufgaben/{karte}", $"/api/aufgaben/{Guid.NewGuid()}"),
            ("POST", "/api/boards/entwicklung/rechte", "/api/boards/personal/rechte"),
            ("POST", "/api/boards/entwicklung/rechte", "/api/boards/gibt-es-nicht/rechte")
        };
        foreach (var autorisierung in new string?[] { null, Bearer })
        {
            foreach (var (methode, sichtbar, anderes) in paare)
            {
                var cookie = autorisierung is null ? mi : null;
                var erste = await RufeRohAsync(methode, sichtbar, cookie, autorisierung);
                var zweite = await RufeRohAsync(methode, anderes, cookie, autorisierung);
                Assert.That(erste.Status, Is.EqualTo(405), $"{methode} {sichtbar}");
                Assert.That(zweite.Status, Is.EqualTo(erste.Status), $"{methode} {anderes}");
                Assert.That(zweite.Koerper, Is.EqualTo(erste.Koerper), $"{methode} {anderes}");
                Assert.That(zweite.VergleichbareKopfzeilen, Is.EqualTo(erste.VergleichbareKopfzeilen), $"{methode} {anderes}");
            }
        }
        foreach (var slug in new[] { "entwicklung", "personal", "gibt-es-nicht" })
        {
            Pruefe405(await RufeRohAsync("PATCH", $"/api/boards/{slug}", mi), Allow("GET", "DELETE"), $"PATCH /api/boards/{slug}");
        }
    }

    public async Task DannSchreibtJedeAbweisungGenauEineZeileOhneInhaltAsync()
    {
        var mi = await MiAsync();
        await RufeAsync("GET", "/api/vorlauf-gibt-es-nicht", mi);
        Assert.That(await _welt.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Text("pfad") == "/api/vorlauf-gibt-es-nicht"), Is.True);
        var vorher = Instanz.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "anfrage.abgewiesen");
        await RufeAsync("DELETE", $"/api/benutzer-suche?q={MarkeSuche}", mi);
        await RufeAsync("DELETE", "/api/gibt-es-nicht", mi);
        await RufeAsync("DELETE", $"/api/aufgaben/{Guid.NewGuid()}/herkunft/{MarkeVerweis}", mi);
        await RufeAsync("GET", $"/api/aufgaben/{Guid.NewGuid()}/herkunft/{MarkeVerweis}", mi);
        await RufeAsync("POST", $"/api/benutzer/{MarkeKuerzel}", mi);
        await RufeAsync("DELETE", "/api/benutzer-suche", autorisierung: Bearer);
        Assert.That(await _welt.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") == 404), Is.True);

        await Instanz.BeendeGeordnetAsync();
        var abweisungen = Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen").ToList();
        Assert.That(abweisungen.Count - vorher, Is.EqualTo(6), "sechs abgewiesene Anfragen, je genau eine Zeile");
        var suche = abweisungen.Where(zeile => zeile.Text("pfad") == "/api/benutzer-suche" && zeile.Text("methode") == "DELETE").ToList();
        Assert.That(suche, Has.Count.EqualTo(2), "je Anfrage genau eine Zeile (Sitzung und Key)");
        Assert.That(suche.Select(zeile => zeile.Zahl("status")), Has.All.EqualTo(405));
        Assert.That(suche.Select(zeile => zeile.Text("grund")), Has.All.EqualTo("methode.nicht-erlaubt"));
        var key = suche.Single(zeile => zeile.Text("zugang") == "key");
        Assert.That(key.Text("keyid"), Is.Not.Empty);
        var unbekannt = abweisungen.Where(zeile => zeile.Text("pfad") == "/api/gibt-es-nicht").ToList();
        Assert.That(unbekannt, Has.Count.EqualTo(1));
        Assert.That(unbekannt[0].Zahl("status"), Is.EqualTo(404));
        Assert.That(unbekannt[0].Text("grund"), Is.EqualTo("weg.unbekannt"));

        foreach (var zeilen in new[] { Instanz.Konsolenausgabe().ToArray(), Instanz.RoheDateizeilen().ToArray() })
        {
            foreach (var marke in new[] { MarkeVerweis, MarkeKuerzel, MarkeSuche, _schluessel })
            {
                Assert.That(zeilen.Count(zeile => zeile.Contains(marke, StringComparison.OrdinalIgnoreCase)), Is.Zero, marke);
            }
            Assert.That(zeilen.Count(zeile => zeile.Contains("Bearer ", StringComparison.OrdinalIgnoreCase)), Is.Zero);
        }
    }

    public async Task DannNenntDieBeschreibungDenFangwegNichtAsync()
    {
        var antwort = await Instanz.RufeAsync("/api/endpunkte");
        Assert.That(antwort.Status, Is.EqualTo(200));
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var pfade = dokument.RootElement.GetProperty("endpunkte").EnumerateArray().Select(weg => weg.GetProperty("pfad").GetString()).ToList();
        Assert.That(pfade, Has.None.Contain("{**rest}"));
        Assert.That(pfade, Has.Count.GreaterThan(20));
    }
}
