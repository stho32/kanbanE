using System.Globalization;
using System.Text.RegularExpressions;
using KanbanE.BL.Abfragen;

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

        var ticks = Ziffernspanne.Lies(new Abfragewert(treffer.Groups["ticks"].Value, false), 0, 0, DateTime.MaxValue.Ticks);
        var nr = Ziffernspanne.Lies(new Abfragewert(treffer.Groups["nr"].Value, false), 0, 0, long.MaxValue);
        if (ticks is null || nr is null)
        {
            return null;
        }

        return new Verlaufsschranke(ticks.Value, nr.Value);
    }

    [GeneratedRegex(@"\A(?<ticks>0|[1-9][0-9]{0,18})\.(?<nr>0|[1-9][0-9]{0,18})\z", RegexOptions.CultureInvariant)]
    private static partial Regex Form();
}
