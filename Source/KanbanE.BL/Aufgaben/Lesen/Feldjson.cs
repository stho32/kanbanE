using System.Text.Json;
using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.BL.Aufgaben.Lesen;

// Liest die FOR-JSON-Teile der Felderabfrage; ohne Zeile liefert SQL Server NULL statt einer leeren Liste.
internal static class Feldjson
{
    public static Labeltexte Labels(string? json)
    {
        var labels = new List<string>();
        if (json is null)
        {
            return new Labeltexte(labels);
        }

        using var dokument = JsonDocument.Parse(json);
        foreach (var zeile in dokument.RootElement.EnumerateArray())
        {
            labels.Add(zeile.GetProperty("label").GetString()!);
        }

        return new Labeltexte(labels);
    }

    public static Klassenliste Klassen(string? json)
    {
        var klassen = new List<Klasse>();
        if (json is null)
        {
            return new Klassenliste(klassen);
        }

        // Dieselbe Klasse auf mehreren Boards: das erste Board in der Reihenfolge der Leseantwort gewinnt (ADR-0082 Entscheidung 3).
        var gesehen = new HashSet<string>(StringComparer.Ordinal);
        using var dokument = JsonDocument.Parse(json);
        foreach (var zeile in dokument.RootElement.EnumerateArray())
        {
            var schluessel = Text(zeile, "schluessel");
            var istNeu = gesehen.Add(schluessel);
            if (istNeu)
            {
                klassen.Add(new Klasse(schluessel, Text(zeile, "bezeichnung"), Text(zeile, "farbe")));
            }
        }

        return new Klassenliste(klassen);
    }

    private static string Text(JsonElement zeile, string feld) => zeile.GetProperty(feld).GetString()!;
}
