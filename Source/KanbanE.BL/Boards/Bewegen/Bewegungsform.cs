using System.Text.Json;
using KanbanE.BL.Ereignisse.Nachtragen;

namespace KanbanE.BL.Boards.Bewegen;

internal static class Bewegungsform
{
    public static (Bewegungsanfrage? Anfrage, string? Grund) Pruefe(JsonElement roh)
    {
        var istObjekt = roh.ValueKind == JsonValueKind.Object;
        if (!istObjekt)
        {
            return (null, "anfrage.ungueltig");
        }

        var aufgabe = LiesAufgabe(roh);
        if (aufgabe is null)
        {
            return (null, "aufgabe.ungueltig");
        }

        var hatSpalte = roh.TryGetProperty("spalte", out var spalte);
        var hatGueltigeSpalte = hatSpalte && spalte.ValueKind == JsonValueKind.Number && spalte.TryGetInt32(out _);
        if (!hatGueltigeSpalte)
        {
            return (null, "spalte.ungueltig");
        }

        var nachtrag = Nachtragswunsch.Lies(roh);
        if (nachtrag is Nachtragslesung.Ungueltig)
        {
            return (null, Nachtragscodes.Ungueltig);
        }

        var wunsch = (nachtrag as Nachtragslesung.Gelesen)?.Wunsch;
        var hatIndex = roh.TryGetProperty("index", out var index) && index.ValueKind != JsonValueKind.Null;
        if (!hatIndex)
        {
            return (new(aufgabe.Value, spalte.GetInt32(), 0, wunsch), null);
        }

        var istGueltigerIndex = index.ValueKind == JsonValueKind.Number && index.TryGetInt32(out _) && index.GetInt32() >= 0;
        if (!istGueltigerIndex)
        {
            return (null, "index.ungueltig");
        }

        return (new(aufgabe.Value, spalte.GetInt32(), index.GetInt32(), wunsch), null);
    }

    private static Guid? LiesAufgabe(JsonElement roh)
    {
        var hatAufgabe = roh.TryGetProperty("aufgabe", out var aufgabe) && aufgabe.ValueKind == JsonValueKind.String;
        if (!hatAufgabe)
        {
            return null;
        }

        try
        {
            if (aufgabe.TryGetGuid(out var id))
            {
                return id;
            }
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        return null;
    }
}

internal sealed record Bewegungsanfrage(Guid Aufgabe, int Spalte, int Index, Nachtragswunsch? Nachtrag = null);
