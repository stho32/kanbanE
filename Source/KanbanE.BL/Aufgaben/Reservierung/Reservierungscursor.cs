using KanbanE.BL.Abfragen;
using System.Buffers.Text;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace KanbanE.BL.Aufgaben.Reservierung;

// Die Position in der Liste der Reservierungen eines Boards (ADR-0119, Angriffsmatrix I0074 B2–B4, E1): (Beginn, Aufgabe), kanonisch, Base64Url über „1.Ticks.Guid“, nicht an das Board gebunden — ein
// fremder Cursor wirkt nur als Position innerhalb der Abfrage dieses Boards und sagt nichts über Existenz. Gelesen wird ordinal und streng; was nicht genau diese Form hat, ist ungültig.
public sealed partial record Reservierungscursor(long BeginnTicks, Guid Aufgabe)
{
    private const int HoechsteLaenge = 80;
    private const long HoechsteTicks = 3_155_378_975_999_999_999;

    public string AlsText()
    {
        var klartext = string.Create(CultureInfo.InvariantCulture, $"1.{BeginnTicks}.{Aufgabe:D}");
        return Base64Url.EncodeToString(Encoding.ASCII.GetBytes(klartext));
    }

    internal static Reservierungscursor? AusText(string text)
    {
        var hatDieErlaubteForm = text.Length <= HoechsteLaenge && Base64UrlZeichen().IsMatch(text);
        if (!hatDieErlaubteForm)
        {
            return null;
        }

        string klartext;
        try
        {
            klartext = Encoding.ASCII.GetString(Base64Url.DecodeFromChars(text));
        }
        catch (FormatException)
        {
            return null;
        }

        var treffer = Klartextform().Match(klartext);
        var gelesenTicks = Ziffernspanne.Lies(new Abfragewert(treffer.Groups["ticks"].Value, false), 0, 0, HoechsteTicks);
        var istAufgabeLesbar = Guid.TryParseExact(treffer.Groups["aufgabe"].Value, "D", out var aufgabe);
        if (!treffer.Success || gelesenTicks is null || !istAufgabeLesbar)
        {
            return null;
        }

        var cursor = new Reservierungscursor(gelesenTicks.Value, aufgabe);
        var istKanonisch = cursor.AlsText() == text;
        if (!istKanonisch)
        {
            return null;
        }

        return cursor;
    }

    [GeneratedRegex("\\A[A-Za-z0-9_-]+\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Base64UrlZeichen();

    // Kleinbuchstaben und Bindestriche, wie Guid.ToString("D") sie schreibt; \z statt $.
    [GeneratedRegex("\\A1\\.(?<ticks>0|[1-9][0-9]{0,18})\\.(?<aufgabe>[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Klartextform();
}
