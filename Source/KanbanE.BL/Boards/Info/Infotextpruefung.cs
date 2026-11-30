using System.Buffers;
using System.Text;
using System.Text.Json;

namespace KanbanE.BL.Boards.Info;

internal static class Infotextpruefung
{
    private const int HoechstensCodepunkte = 10_000;

    public static string? PruefeText(string? rohtext, out string text, out int laenge)
    {
        text = "";
        laenge = 0;
        if (rohtext is null)
        {
            return "info.text-ungueltig";
        }

        text = VereinheitlicheZeilenenden(rohtext);
        var rest = text.AsSpan();
        while (!rest.IsEmpty)
        {
            var status = Rune.DecodeFromUtf16(rest, out var zeichen, out var verbraucht);
            var istUngueltig = status != OperationStatus.Done || zeichen.Value == 0;
            if (istUngueltig)
            {
                return "info.text-ungueltig";
            }

            rest = rest[verbraucht..];
            laenge++;
        }

        if (laenge > HoechstensCodepunkte)
        {
            return "info.text-zu-lang";
        }

        return null;
    }

    public static bool LiesVersion(JsonElement? rohversion, out int? version)
    {
        version = null;
        if (rohversion is not JsonElement feld)
        {
            return true;
        }

        var istGueltig = feld.ValueKind == JsonValueKind.Number && feld.TryGetInt32(out var zahl) && zahl >= 0;
        if (!istGueltig)
        {
            return false;
        }

        version = feld.GetInt32();
        return true;
    }

    private static string VereinheitlicheZeilenenden(string text) =>
        text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
}
