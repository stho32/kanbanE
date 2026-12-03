using System.Buffers;
using System.Text.Json;
using System.Text.Unicode;

namespace KanbanE.BL.Fremdtext;

// Die JSON-Tür (ADR-0052): ein Körper, in dem eine Zeichenkette oder ein Feldname kein gültiges Unicode ist, ist kein Text.
// Danach können GetString, Name, NameEquals und TryGetProperty nicht mehr werfen. Nichtzeichen sind gültige Skalarwerte und gehen durch.
public static class Jsonkoerper
{
    private static readonly JsonDocumentOptions Dokumentoptionen = new();

    private static readonly JsonReaderOptions Leseoptionen = new()
    {
        MaxDepth = Dokumentoptionen.MaxDepth,
        CommentHandling = Dokumentoptionen.CommentHandling,
        AllowTrailingCommas = Dokumentoptionen.AllowTrailingCommas
    };

    public static JsonDocument? LiesObjekt(byte[] inhalt) => LiesObjekt(inhalt, IstTextgueltig);

    internal static JsonDocument? LiesObjekt(byte[] inhalt, Textpruefung pruefe)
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
            if (!istObjekt)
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
