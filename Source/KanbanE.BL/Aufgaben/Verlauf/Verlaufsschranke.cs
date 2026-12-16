using System.Globalization;
using System.Text.RegularExpressions;

namespace KanbanE.BL.Aufgaben.Verlauf;

// Der Cursor des Verlaufs: UTC-Ticks des fachlichen Zeitpunkts und Ereignisnummer der letzten gelieferten Zeile, als „<Ticks>.<Nr>“ (ADR-0121 Festlegung 1). Er ist nur eine Schranke im Pfad
// der einen Aufgabe, nie ein Schlüssel: ein fremder Wert öffnet keine Zeile einer anderen Aufgabe. Nur die kanonische Form gilt (ASCII-Ziffern, keine führende Null, kein Vorzeichen, die Ticks im
// darstellbaren Bereich); \z statt $, denn $ ließe ein Zeilenende hinter der Zahl durch.
public sealed partial record Verlaufsschranke(long Ticks, long Nr)
{
    public string AlsText() => string.Create(CultureInfo.InvariantCulture, $"{Ticks}.{Nr}");

    public static Verlaufsschranke? Aus(string? text)
    {
        var treffer = text is null ? null : Form().Match(text);
        if (treffer is not { Success: true })
        {
            return null;
        }

        var istTicksLesbar = long.TryParse(treffer.Groups["ticks"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var ticks);
        var istNrLesbar = long.TryParse(treffer.Groups["nr"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var nr);
        var istImBereich = istTicksLesbar && istNrLesbar && ticks <= DateTime.MaxValue.Ticks;
        if (!istImBereich)
        {
            return null;
        }

        return new Verlaufsschranke(ticks, nr);
    }

    [GeneratedRegex(@"\A(?<ticks>0|[1-9][0-9]{0,18})\.(?<nr>0|[1-9][0-9]{0,18})\z", RegexOptions.CultureInvariant)]
    private static partial Regex Form();
}
