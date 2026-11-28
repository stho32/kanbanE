using System.Buffers.Text;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace KanbanE.BL.Boards.Ansicht;

public sealed partial record Kartencursor(int SpalteId, long Position)
{
    public string AlsText()
    {
        var klartext = string.Create(CultureInfo.InvariantCulture, $"{SpalteId}.{Position}");
        return Base64Url.EncodeToString(Encoding.ASCII.GetBytes(klartext));
    }

    internal static Kartencursor? AusText(string text)
    {
        var bestehtNurAusBase64UrlZeichen = Base64UrlZeichen().IsMatch(text);
        if (!bestehtNurAusBase64UrlZeichen)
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

        return AusKlartext(klartext);
    }

    private static Kartencursor? AusKlartext(string klartext)
    {
        var treffer = Klartextform().Match(klartext);
        if (!treffer.Success)
        {
            return null;
        }

        var istSpalteLesbar = int.TryParse(treffer.Groups["spalte"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var spalteId);
        var istPositionLesbar = long.TryParse(treffer.Groups["position"].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var position);
        if (!istSpalteLesbar || !istPositionLesbar)
        {
            return null;
        }

        return new Kartencursor(spalteId, position);
    }

    [GeneratedRegex("^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex Base64UrlZeichen();

    [GeneratedRegex("^(?<spalte>[0-9]{1,10})\\.(?<position>-?[0-9]{1,19})$", RegexOptions.CultureInvariant)]
    private static partial Regex Klartextform();
}
