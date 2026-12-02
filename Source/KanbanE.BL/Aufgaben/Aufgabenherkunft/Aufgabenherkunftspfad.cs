using System.Text;

namespace KanbanE.BL.Aufgaben.Aufgabenherkunft;

// Kestrel dekodiert den Pfad vor dem Routing teilweise (auch %25) und löst Punktsegmente auf — aus dem Routenwert ist die Rohform nicht
// zurückzugewinnen (Angriffsmatrix I0108 E2, P1–P8). Darum werden Kennung und Element aus derselben Zerlegung des rohen Request-Targets
// gelesen: genau die Segmente api/aufgaben/<kennung>/herkunft/<element>, jedes andere Bild ist kein Weg; das Element wird genau einmal
// streng dekodiert (% mit zwei Hexziffern, Bytes als gültiges UTF-8), sonst ist es ungültig.
public static class Aufgabenherkunftspfad
{
    // Längste gültige Rohform: 8 Zeichen Kürzel, %3A und 100 Codepunkte zu je 4 Bytes, jedes als %XX (8 + 3 + 1200).
    public const int HoechstensRohzeichen = 1211;
    private static readonly UTF8Encoding StrengesUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static Herkunftspfad Zerlege(string rohziel)
    {
        var pfad = rohziel;
        var abfrage = rohziel.IndexOf('?', StringComparison.Ordinal);
        if (abfrage >= 0)
        {
            pfad = rohziel[..abfrage];
        }

        var segmente = pfad.Split('/');
        var hatDieForm = segmente.Length == 6 && segmente[0].Length == 0
            && string.Equals(segmente[1], "api", StringComparison.OrdinalIgnoreCase)
            && string.Equals(segmente[2], "aufgaben", StringComparison.OrdinalIgnoreCase)
            && string.Equals(segmente[4], "herkunft", StringComparison.OrdinalIgnoreCase);
        if (!hatDieForm)
        {
            return new Herkunftspfad.KeinWeg();
        }

        var element = Dekodiere(segmente[5]);
        var istPunktsegment = element is "." or ".." || Dekodiere(segmente[3]) is "." or "..";
        if (istPunktsegment)
        {
            return new Herkunftspfad.KeinWeg();
        }

        return new Herkunftspfad.Weg(segmente[3], element);
    }

    // Genau einmal und streng: jedes Zeichen außer %XX muss sichtbares ASCII sein; die Bytes müssen gültiges UTF-8 ergeben.
    public static string? Dekodiere(string roh)
    {
        var istZuLang = roh.Length > HoechstensRohzeichen;
        if (istZuLang)
        {
            return null;
        }

        var bytes = new List<byte>(roh.Length);
        var stelle = 0;
        while (stelle < roh.Length)
        {
            var zeichen = roh[stelle];
            if (zeichen == '%')
            {
                var wert = Hexbyte(roh, stelle + 1);
                if (wert is not byte gelesen)
                {
                    return null;
                }

                bytes.Add(gelesen);
                stelle += 3;
                continue;
            }

            var istSichtbaresAscii = zeichen is > ' ' and < '\u007F';
            if (!istSichtbaresAscii)
            {
                return null;
            }

            bytes.Add((byte)zeichen);
            stelle++;
        }

        try
        {
            return StrengesUtf8.GetString(bytes.ToArray());
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    private static byte? Hexbyte(string roh, int stelle)
    {
        var reichtAus = stelle + 2 <= roh.Length;
        if (!reichtAus)
        {
            return null;
        }

        var hoch = Hexziffer(roh[stelle]);
        var tief = Hexziffer(roh[stelle + 1]);
        if (hoch < 0 || tief < 0)
        {
            return null;
        }

        return (byte)(hoch * 16 + tief);
    }

    private static int Hexziffer(char zeichen) => zeichen switch
    {
        >= '0' and <= '9' => zeichen - '0',
        >= 'a' and <= 'f' => zeichen - 'a' + 10,
        >= 'A' and <= 'F' => zeichen - 'A' + 10,
        _ => -1
    };
}
