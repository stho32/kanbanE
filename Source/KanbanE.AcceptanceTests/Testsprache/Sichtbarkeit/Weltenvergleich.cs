using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

// Dieselbe Anfrage an beide Welten, dieselben Ausweise (Matrix F2): jb, ae und fr mit Sitzung; Marker gesucht, Unterschiede außerhalb der festen Ausnahmen gemeldet.
internal sealed class Weltenvergleich(Sichtbarkeitswelt mit, Sichtbarkeitswelt ohne)
{
    public async Task<IReadOnlyList<string>> VergleicheAsync(string wegmuster, string pfad, string? koerper = null, string methode = "GET", string? pfadOhne = null)
    {
        var befunde = new List<string>();
        foreach (var (name, sitzungMit, sitzungOhne) in new[] { ("jb", mit.JbSitzung, ohne.JbSitzung), ("ae", mit.AeSitzung, ohne.AeSitzung), ("fr", mit.FrSitzung, ohne.FrSitzung) })
        {
            var antwortMit = await mit.SendeAsync(methode, pfad, koerper, sitzungMit);
            var antwortOhne = await ohne.SendeAsync(methode, pfadOhne ?? pfad, koerper, sitzungOhne);
            befunde.AddRange(Markerscan.Funde(antwortMit, Marker.Suchwerte).Select(fund => $"{name} {methode} {pfad}: Marker — {fund}"));
            befunde.AddRange(Antwortvergleich.Unterschiede(wegmuster, antwortMit, antwortOhne, mit.Guidnamen(), ohne.Guidnamen()).Select(unterschied => $"{name} {pfad}: {unterschied}"));
        }

        return befunde;
    }

    public static string Klasse(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var hat = dokument.RootElement.TryGetProperty("klasse", out var klasse);
        return hat ? klasse.GetRawText() : "(kein Feld klasse)";
    }
}
