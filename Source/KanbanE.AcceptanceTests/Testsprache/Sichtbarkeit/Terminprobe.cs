using System.Text.Json;

namespace KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

// Matrix N5 (Elternobjekt vertauscht): ae ist Administrator von „Entwicklung“ ohne Recht auf „Personal“ und ruft die Termin-Id von „Personal“ unter dem Slug von „Entwicklung“.
// Die Antwort gleicht der für eine nicht vergebene Id, und der Termin von „Personal“ bleibt unverändert.
internal sealed class Terminprobe(Sichtbarkeitswelt welt)
{
    public async Task<IReadOnlyList<string>> PruefeAsync()
    {
        var befunde = new List<string>();
        var vorher = await welt.LiesAsync($"/api/boards/{Marker.Slug}/termine", welt.Mi);
        using var dokument = JsonDocument.Parse(vorher.Inhalt);
        var idVonPersonal = dokument.RootElement.GetProperty("termine")[0].GetProperty("id").GetInt32();
        var aenderung = Sichtbarkeitswelt.Koerper(new { name = "Fremd", datum = "2026-12-20", farbe = "red", linie = "gepunktet", staerke = "dick", version = 1 });
        foreach (var methode in new[] { "PUT", "DELETE" })
        {
            var inhalt = methode == "PUT" ? aenderung : null;
            var abfrage = methode == "PUT" ? "" : "?version=1";
            var fremd = await welt.SendeAsync(methode, $"/api/boards/{Marker.Entwicklung}/termine/{idVonPersonal}{abfrage}", inhalt, welt.AeSitzung);
            var nichtVergeben = await welt.SendeAsync(methode, $"/api/boards/{Marker.Entwicklung}/termine/{idVonPersonal + 100000}{abfrage}", inhalt, welt.AeSitzung);
            befunde.AddRange(Antwortvergleich.Unterschiede($"{methode} /api/boards/{{slug}}/termine/{{id}}", fremd, nichtVergeben, new Dictionary<Guid, string>(), new Dictionary<Guid, string>()));
            if (fremd.Status != 404 || Sichtbarkeitsprobe.Fehlercode(fremd) != "termin.nicht-gefunden")
            {
                befunde.Add($"N5 {methode}: erwartet 404 termin.nicht-gefunden, war {fremd.Status} {fremd.Inhalt}");
            }
        }

        var nachher = await welt.LiesAsync($"/api/boards/{Marker.Slug}/termine", welt.Mi);
        if (vorher.Inhalt != nachher.Inhalt)
        {
            befunde.Add($"N5: der Termin von „Personal“ hat sich verändert: {vorher.Inhalt} gegen {nachher.Inhalt}");
        }

        return befunde;
    }
}
