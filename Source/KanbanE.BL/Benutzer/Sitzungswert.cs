using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace KanbanE.BL.Benutzer;

public static class Sitzungswert
{
    public const int ZufallInByte = 32;
    public static readonly TimeSpan Leerlauf = TimeSpan.FromHours(12);
    public static readonly TimeSpan Hoechstdauer = TimeSpan.FromDays(7);

    public static NeueSitzung StelleAus(byte[] zufall, DateTimeOffset jetzt)
    {
        var istVollerZufall = zufall.Length == ZufallInByte;
        if (!istVollerZufall)
        {
            throw new ArgumentException($"Ein Sitzungswert braucht {ZufallInByte} Byte Zufall, nicht {zufall.Length}.", nameof(zufall));
        }

        var wert = Base64Url.EncodeToString(zufall);
        return new NeueSitzung(wert, IdHashVon(wert), jetzt, jetzt + Leerlauf, jetzt + Hoechstdauer);
    }

    public static string IdHashVon(string wert)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(wert));
        return Convert.ToHexStringLower(hash);
    }
}
