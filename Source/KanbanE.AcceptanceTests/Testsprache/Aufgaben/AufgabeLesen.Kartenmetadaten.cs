using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

internal sealed partial class AufgabeLesen
{
    public async Task<JsonElement[]> WennDasBoardUndSeineKartenseitenGelesenWerdenAsync()
    {
        var mi = await MiAsync();
        const string board = AufgabeAnlegen.Board;
        var api = new BoardApi(_welt.Instanz);
        var antwort = await api.LiesAsync(board, mi);
        Assert.That(antwort.Status, Is.EqualTo(200));
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var spalten = dokument.RootElement.GetProperty("spalten");
        var karten = spalten.EnumerateArray().SelectMany(spalte => spalte.GetProperty("karten").EnumerateArray());
        var ergebnisse = new List<JsonElement> { JsonSerializer.SerializeToElement(karten) };
        foreach (var spalte in spalten.EnumerateArray())
        {
            var id = spalte.GetProperty("id").GetInt32();
            var seite = await api.LiesSeiteAsync(board, id, mi);
            Assert.That(seite.Status, Is.EqualTo(200));
            using var seitendokument = JsonDocument.Parse(seite.Inhalt);
            ergebnisse.Add(seitendokument.RootElement.GetProperty("karten").Clone());
        }

        return ergebnisse.ToArray();
    }
}
