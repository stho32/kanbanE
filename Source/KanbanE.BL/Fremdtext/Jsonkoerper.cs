using System.Buffers;
using System.Text.Json;
using System.Text.Unicode;

namespace KanbanE.BL.Fremdtext;

// Die JSON-Tür (ADR-0052): ein Körper, in dem eine Zeichenkette oder ein Feldname kein gültiges Unicode ist, ist kein Text.
// Danach können GetString, Name, NameEquals und TryGetProperty nicht mehr werfen. Nichtzeichen sind gültige Skalarwerte und gehen durch.
public static class Jsonkoerper
{
    // Der eine Name des Nachtragsfeldes (ADR-0074); der Leser des Wunsches und diese Tür lesen ihn von hier.
    public const string Nachtragsfeld = "zeitpunkt";

    private static readonly JsonDocumentOptions Dokumentoptionen = new();

    private static readonly JsonReaderOptions Leseoptionen = new()
    {
        MaxDepth = Dokumentoptionen.MaxDepth,
        CommentHandling = Dokumentoptionen.CommentHandling,
        AllowTrailingCommas = Dokumentoptionen.AllowTrailingCommas
    };

    // Die Tür aller Wege außer Anlegen und Bewegen: ein Körper mit dem Feld `zeitpunkt` (in jeder Schreibweise, mit jedem Wert, auch null)
    // ist kein Körper dieser Wege (ADR-0074 Festlegung 2), damit kein Weg es still überliest.
    public static JsonDocument? LiesObjekt(byte[] inhalt) => LiesObjekt(inhalt, IstTextgueltig);

    // Die Tür der zwei Wege, die einen Nachtrag lesen dürfen; ihr Leser (`Nachtragswunsch.Lies`) urteilt über das Feld.
    public static JsonDocument? LiesObjektMitNachtrag(byte[] inhalt) => LiesObjekt(inhalt, IstTextgueltig, nachtragErlaubt: true);

    internal static JsonDocument? LiesObjekt(byte[] inhalt, Textpruefung pruefe, bool nachtragErlaubt = false)
    {
        var istText = pruefe(inhalt);
        if (!istText)
        {
            return null;
        }

        try
        {
            var dokument = JsonDocument.Parse(inhalt, Dokumentoptionen);
            var istObjekt = dokument.RootElement.ValueKind == JsonValueKind.Object;
            var tragtFremdesNachtragsfeld = istObjekt && !nachtragErlaubt && EnthaeltNachtragsfeld(dokument.RootElement);
            if (!istObjekt || tragtFremdesNachtragsfeld)
            {
                dokument.Dispose();
                return null;
            }

            return dokument;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool EnthaeltNachtragsfeld(JsonElement objekt)
    {
        foreach (var eigenschaft in objekt.EnumerateObject())
        {
            var heisstWieDasNachtragsfeld = string.Equals(eigenschaft.Name, Nachtragsfeld, StringComparison.OrdinalIgnoreCase);
            if (heisstWieDasNachtragsfeld)
            {
                return true;
            }
        }

        return false;
    }

    // Die Leseoptionen der Tür für Leser mit eigenem Utf8JsonReader (Zählung der Sammelwege): eine Quelle der Optionen, nie eigene daneben.
    internal static Utf8JsonReader NeuerLeser(ReadOnlySpan<byte> inhalt) => new(inhalt, Leseoptionen);

    public static bool IstTextgueltig(ReadOnlySpan<byte> inhalt)
    {
        var leser = new Utf8JsonReader(inhalt, Leseoptionen);
        try
        {
            while (leser.Read())
            {
                var traegtText = leser.TokenType is JsonTokenType.String or JsonTokenType.PropertyName;
                if (traegtText && !IstGueltigesUnicode(ref leser))
                {
                    return false;
                }
            }

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool IstGueltigesUnicode(ref Utf8JsonReader leser)
    {
        if (!leser.ValueIsEscaped)
        {
            return Utf8.IsValid(leser.ValueSpan);
        }

        var puffer = ArrayPool<char>.Shared.Rent(leser.ValueSpan.Length);
        try
        {
            leser.CopyString(puffer);
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        finally
        {
            ArrayPool<char>.Shared.Return(puffer);
        }
    }
}

internal delegate bool Textpruefung(ReadOnlySpan<byte> inhalt);
