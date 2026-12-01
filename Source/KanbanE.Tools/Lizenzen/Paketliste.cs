using System.Text.Json;

namespace KanbanE.Tools.Lizenzen;

internal static class Paketliste
{
    public static NuGetPaket[] Lies(string programmbeschreibung)
    {
        using var beschreibung = JsonDocument.Parse(programmbeschreibung);
        var bibliotheken = beschreibung.RootElement.GetProperty("libraries");
        var nugetBibliotheken = bibliotheken.EnumerateObject().Where(IstNuGetPaket);
        var pakete = nugetBibliotheken.Select(LiesPaket);
        return pakete.OrderBy(paket => paket.Name, StringComparer.Ordinal).ThenBy(paket => paket.Version, StringComparer.Ordinal).ToArray();
    }

    private static bool IstNuGetPaket(JsonProperty bibliothek) => bibliothek.Value.GetProperty("type").GetString() == "package";

    private static NuGetPaket LiesPaket(JsonProperty bibliothek)
    {
        var teile = bibliothek.Name.Split('/');
        var hatNameUndVersion = teile.Length == 2 && !teile.Any(string.IsNullOrWhiteSpace);
        if (!hatNameUndVersion)
        {
            throw new InvalidDataException($"Ungültiger NuGet-Eintrag: {bibliothek.Name}");
        }

        return new NuGetPaket(teile[0], teile[1]);
    }
}
