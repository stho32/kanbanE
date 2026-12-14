using System.Text.Json;

namespace KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

// Matrix Teil 6 (G1–G7): `entwicklung#3` liegt auf „Entwicklung“ und „Personal“ und trägt den Klassenschlüssel, den nur „Personal“ führt. jb sieht den Schlüssel ohne
// Eintrag, byte-gleich der Welt, in der kein Board den Schlüssel führt; die Klasse bleibt beim Speichern anderer Felder, „keine“ entfernt sie.
internal sealed class Klassenprobe(Sichtbarkeitswelt mit, Sichtbarkeitswelt ohne)
{
    public async Task<IReadOnlyList<string>> PruefeAsync()
    {
        var befunde = new List<string>();
        var vergleich = new Weltenvergleich(mit, ohne);
        var guidMit = mit.Aufgaben[$"{Marker.Entwicklung}#3"];
        var guidOhne = ohne.Aufgaben[$"{Marker.Entwicklung}#3"];
        befunde.AddRange(await vergleich.VergleicheAsync("GET /api/aufgaben/{guid}", $"/api/aufgaben/{guidMit}", pfadOhne: $"/api/aufgaben/{guidOhne}"));
        var lesen = await mit.LiesAsync($"/api/aufgaben/{guidMit}", mit.JbSitzung);
        var klasse = Weltenvergleich.Klasse(lesen);
        if (!klasse.Contains(Marker.Klasse, StringComparison.Ordinal) || klasse.Contains(Marker.Text, StringComparison.OrdinalIgnoreCase))
        {
            befunde.Add($"G1: jb sieht an der Aufgabe nur den Schlüssel „{Marker.Klasse}“, war {klasse}");
        }

        var alsMi = await mit.LiesAsync($"/api/aufgaben/{guidMit}", mit.Mi);
        var istSichtbarFuerMi = Markerscan.Funde(alsMi, [Marker.Text]).Count > 0;
        if (!istSichtbarFuerMi)
        {
            befunde.Add($"G7: Positivkontrolle — mi sieht die Bezeichnung der Klasse nicht: {Weltenvergleich.Klasse(alsMi)}");
        }

        foreach (var weg in new[] { $"/api/boards/{Marker.Entwicklung}", $"/api/boards/{Marker.Entwicklung}/spalten/{mit.Spalte}/karten" })
        {
            befunde.AddRange(await vergleich.VergleicheAsync("GET " + weg.Split("/spalten")[0].Replace(Marker.Entwicklung, "{slug}", StringComparison.Ordinal), weg));
        }

        befunde.AddRange(await PruefeSpeichernAsync(guidMit, guidOhne));
        return befunde;
    }

    // G4–G6 als ae (Administrator von „Entwicklung“, kein Recht auf „Personal“): ein anderes Feld speichert (200), die Klasse bleibt, ein Schlüssel von „Personal“ ist
    // unbekannt wie in der Welt ohne „Personal“, „keine“ entfernt die Klasse.
    private async Task<IReadOnlyList<string>> PruefeSpeichernAsync(Guid guidMit, Guid guidOhne)
    {
        var befunde = new List<string>();
        var anderesFeld = Sichtbarkeitswelt.Koerper(new { beschreibung = "Ein anderes Feld" });
        var a = await mit.SendeAsync("PATCH", $"/api/aufgaben/{guidMit}", anderesFeld, mit.AeSitzung);
        var b = await ohne.SendeAsync("PATCH", $"/api/aufgaben/{guidOhne}", anderesFeld, ohne.AeSitzung);
        befunde.AddRange(Antwortvergleich.Unterschiede("PATCH /api/aufgaben/{guid}", a, b, mit.Guidnamen(), ohne.Guidnamen()));
        if (a.Status != 200)
        {
            befunde.Add($"G4: Speichern eines anderen Felds erwartet 200, war {a.Status} {a.Inhalt}");
        }

        var danach = Weltenvergleich.Klasse(await mit.LiesAsync($"/api/aufgaben/{guidMit}", mit.AeSitzung));
        if (!danach.Contains(Marker.Klasse, StringComparison.Ordinal))
        {
            befunde.Add($"G4: die Klasse blieb nicht erhalten: {danach}");
        }

        var setzen = Sichtbarkeitswelt.Koerper(new { klasse = "gibt-es-nicht-klasse" });
        var c = await mit.SendeAsync("PATCH", $"/api/aufgaben/{guidMit}", setzen, mit.AeSitzung);
        var d = await ohne.SendeAsync("PATCH", $"/api/aufgaben/{guidOhne}", setzen, ohne.AeSitzung);
        befunde.AddRange(Antwortvergleich.Unterschiede("PATCH /api/aufgaben/{guid}", c, d, mit.Guidnamen(), ohne.Guidnamen()));
        if (c.Status != 400)
        {
            befunde.Add($"G5: eine nicht wählbare Klasse erwartet 400, war {c.Status} {c.Inhalt}");
        }

        var wegnehmen = Sichtbarkeitswelt.Koerper(new { klasse = (string?)null });
        var e = await mit.SendeAsync("PATCH", $"/api/aufgaben/{guidMit}", wegnehmen, mit.AeSitzung);
        var f = await ohne.SendeAsync("PATCH", $"/api/aufgaben/{guidOhne}", wegnehmen, ohne.AeSitzung);
        befunde.AddRange(Antwortvergleich.Unterschiede("PATCH /api/aufgaben/{guid}", e, f, mit.Guidnamen(), ohne.Guidnamen()));
        var entfernt = e.Status == 200 && JsonDocument.Parse(e.Inhalt).RootElement.GetProperty("klasse").ValueKind == JsonValueKind.Null;
        if (!entfernt)
        {
            befunde.Add($"G6: „keine“ erwartet 200 und klasse null, war {e.Status} {e.Inhalt}");
        }

        return befunde;
    }
}
