using System.Buffers.Text;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace KanbanE.BL.Aufgaben.Liste;

// Der Cursor der Aufgabenliste (ADR-0097 Entscheidung 2): Base64Url über „Version.Eingang“ der letzten gelieferten Zeile, höchstens 64 Zeichen, nicht signiert,
// ohne Filter und ohne Benutzer — jede Seite wird neu gegen Sichtbarkeit und Filter des Aufrufers gelesen, der Cursor schaltet nichts frei.
// Jede lesbare Zahl ist gültig (auch 0, negativ, long.MaxValue: nie ein Überlauf, höchstens eine leere Seite); was über long hinausgeht, wird auf dessen Grenze gesetzt,
// denn „Eingang < sehr groß“ trifft dieselben Zeilen wie „Eingang < long.MaxValue“.
public sealed partial record Aufgabencursor(long Eingang)
{
    private const int Version = 1;
    private const int HoechsteLaenge = 64;

    public string AlsText()
    {
        var klartext = string.Create(CultureInfo.InvariantCulture, $"{Version}.{Eingang}");
        return Base64Url.EncodeToString(Encoding.ASCII.GetBytes(klartext));
    }

    internal static Aufgabencursor? AusText(string text)
    {
        var hatDieLaenge = text.Length <= HoechsteLaenge;
        var bestehtNurAusBase64UrlZeichen = hatDieLaenge && Base64UrlZeichen().IsMatch(text);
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

    private static Aufgabencursor? AusKlartext(string klartext)
    {
        var treffer = Klartextform().Match(klartext);
        if (!treffer.Success)
        {
            return null;
        }

        var zahl = BigInteger.Parse(treffer.Groups["eingang"].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        return new Aufgabencursor((long)BigInteger.Clamp(zahl, long.MinValue, long.MaxValue));
    }

    [GeneratedRegex("\\A[A-Za-z0-9_-]+\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Base64UrlZeichen();

    // Kanonisch: keine führende Null, kein „+“, kein „-0“, nur ASCII-Ziffern; \z statt $, denn $ ließe ein Zeilenende hinter der Zahl durch.
    [GeneratedRegex("\\A1\\.(?<eingang>0|-?[1-9][0-9]{0,18})\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Klartextform();
}
