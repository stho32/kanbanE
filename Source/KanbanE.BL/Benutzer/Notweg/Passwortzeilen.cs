using System.Buffers;
using System.Text;

namespace KanbanE.BL.Benutzer.Notweg;

public static class Passwortzeilen
{
    internal const int Zeilenanschlag = 4096;

    public static Passwortpaar Lies(Stream strom)
    {
        try
        {
            var erstesZeichen = LiesUtf8Zeichen(strom);
            if (erstesZeichen?.Value == 0xFEFF)
            {
                erstesZeichen = LiesUtf8Zeichen(strom);
            }

            var passwort = LiesZeile(strom, erstesZeichen);
            if (passwort.IstZuLang || passwort.Wert is null)
            {
                return new Passwortpaar(null, null, passwort.IstZuLang);
            }

            var wiederholung = LiesZeile(strom, LiesUtf8Zeichen(strom));
            return new Passwortpaar(passwort.Wert, wiederholung.Wert, wiederholung.IstZuLang);
        }
        catch (InvalidDataException)
        {
            return new Passwortpaar(null, null);
        }
    }

    private static Zeile LiesZeile(Stream strom, Rune? zeichen)
    {
        if (zeichen is null)
        {
            return new Zeile(null, false);
        }

        var inhalt = new StringBuilder();
        var zeichenanzahl = 0;
        Span<char> utf16 = stackalloc char[2];
        while (zeichen is { } rune)
        {
            if (rune.Value == '\n')
            {
                EntferneWagenruecklauf(inhalt);
                break;
            }

            zeichenanzahl++;
            if (zeichenanzahl == Zeilenanschlag)
            {
                return new Zeile(null, true);
            }

            var laenge = rune.EncodeToUtf16(utf16);
            inhalt.Append(utf16[..laenge]);
            zeichen = LiesUtf8Zeichen(strom);
        }

        return new Zeile(inhalt.ToString(), false);
    }

    private static void EntferneWagenruecklauf(StringBuilder inhalt)
    {
        var endetMitWagenruecklauf = inhalt.Length > 0 && inhalt[^1] == '\r';
        if (endetMitWagenruecklauf)
        {
            inhalt.Length--;
        }
    }

    // Pufferleser könnten hinter der Grenze bereits weitere Bytes aus der Pipe holen.
    private static Rune? LiesUtf8Zeichen(Stream strom)
    {
        var erstesByte = strom.ReadByte();
        if (erstesByte < 0)
        {
            return null;
        }

        Span<byte> bytes = stackalloc byte[4];
        bytes[0] = (byte)erstesByte;
        for (var laenge = 1; laenge <= bytes.Length; laenge++)
        {
            var ergebnis = Rune.DecodeFromUtf8(bytes[..laenge], out var zeichen, out _);
            if (ergebnis == OperationStatus.Done)
            {
                return zeichen;
            }

            var brauchtWeiteresByte = ergebnis == OperationStatus.NeedMoreData && laenge < bytes.Length;
            if (!brauchtWeiteresByte)
            {
                break;
            }

            var folgebyte = strom.ReadByte();
            if (folgebyte < 0)
            {
                break;
            }

            bytes[laenge] = (byte)folgebyte;
        }

        throw new InvalidDataException("Die Passworteingabe ist kein gültiges UTF-8.");
    }

    private readonly record struct Zeile(string? Wert, bool IstZuLang);
}
