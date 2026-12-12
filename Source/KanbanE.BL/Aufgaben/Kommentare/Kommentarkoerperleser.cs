using System.Text.Json;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Aufgaben.Kommentare;

// Liest den Körper eines Kommentars hinter der JSON-Tür (ADR-0052, ADR-0080 Festlegung 3), ohne Jsonanfrage.Textfeld: dort wären 5, null und „fehlt“
// dasselbe (Angriffsmatrix I0105 C5). „fehlt“ und null sind leerer Text (kommentar.leer über die Textregel), jeder andere Typ kommentar.ungueltig.
// Erlaubt sind genau zwei Felder: text (genau dieser Name, höchstens einmal) und zeitpunkt in jeder Schreibweise — über seine Lesart urteilt allein
// Nachtragswunsch.Lies (ein Name, höchstens einmal, feste Formen), damit Anlegen, Bewegen und Kommentieren dasselbe lesen. Reihenfolge der Form:
// Feldmenge (anfrage.ungueltig), dann zeitpunkt (zeitpunkt.ungueltig), dann text (kommentar.ungueltig) — Angriffsmatrix I0241 B2.
public static class Kommentarkoerperleser
{
    private const string Textfeld = "text";
    private const string FremdesFeld = "anfrage.ungueltig";

    public static Kommentarkoerper Lies(JsonElement objekt)
    {
        var hatNurErlaubteFelder = HatNurDieErlaubtenFelder(objekt);
        if (!hatNurErlaubteFelder)
        {
            return Kommentarkoerper.Abgewiesen(FremdesFeld);
        }

        var nachtrag = Nachtragswunsch.Lies(objekt);
        if (nachtrag is Nachtragslesung.Ungueltig)
        {
            return Kommentarkoerper.Abgewiesen(Nachtragscodes.Ungueltig);
        }

        var wunsch = (nachtrag as Nachtragslesung.Gelesen)?.Wunsch;
        var istGesendet = objekt.TryGetProperty(Textfeld, out var text);
        if (!istGesendet)
        {
            return new Kommentarkoerper("", wunsch, null);
        }

        return LiesText(text, wunsch);
    }

    private static bool HatNurDieErlaubtenFelder(JsonElement objekt)
    {
        var textfelder = 0;
        foreach (var feld in objekt.EnumerateObject())
        {
            var name = LiesName(feld);
            var istDasTextfeld = string.Equals(name, Textfeld, StringComparison.Ordinal);
            var istEinZeitpunktfeld = string.Equals(name, Jsonkoerper.Nachtragsfeld, StringComparison.OrdinalIgnoreCase);
            if (!istDasTextfeld && !istEinZeitpunktfeld)
            {
                return false;
            }

            if (istDasTextfeld)
            {
                textfelder++;
            }
        }

        return textfelder <= 1;
    }

    // Ein einzelnes Ersatzzeichen im Feldnamen lässt Name werfen; ein solcher Name ist nie ein erlaubtes Feld.
    private static string? LiesName(JsonProperty feld)
    {
        try
        {
            return feld.Name;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static Kommentarkoerper LiesText(JsonElement text, Nachtragswunsch? wunsch)
    {
        if (text.ValueKind == JsonValueKind.Null)
        {
            return new Kommentarkoerper("", wunsch, null);
        }

        if (text.ValueKind != JsonValueKind.String)
        {
            return Kommentarkoerper.Abgewiesen("kommentar.ungueltig");
        }

        try
        {
            return new Kommentarkoerper(text.GetString(), wunsch, null);
        }
        catch (InvalidOperationException)
        {
            return Kommentarkoerper.Abgewiesen("kommentar.ungueltig");
        }
    }
}

// Entweder Text und Wunsch oder der Grund der Abweisung (400); nie beides.
public sealed record Kommentarkoerper(string? Text, Nachtragswunsch? Wunsch, string? Grund)
{
    public static Kommentarkoerper Abgewiesen(string grund) => new(null, null, grund);
}
