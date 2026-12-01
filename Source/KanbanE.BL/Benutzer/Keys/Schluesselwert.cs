using System.Buffers;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace KanbanE.BL.Benutzer.Keys;

internal static class Schluesselwert
{
    public const int ZufallInByte = 32;
    private const string Praefix = "kbe_";
    private const int Nutzzeichen = 43;
    private static readonly SearchValues<char> Alphabet = SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_-");

    public static string StelleAus(byte[] zufall)
    {
        var hatVollenZufall = zufall.Length == ZufallInByte;
        if (!hatVollenZufall)
        {
            throw new ArgumentException($"Ein API-Key braucht {ZufallInByte} Byte Zufall.", nameof(zufall));
        }

        return Praefix + Base64Url.EncodeToString(zufall);
    }

    public static bool HatGueltigeForm(string wert)
    {
        var hatLaengeUndPraefix = wert.Length == Praefix.Length + Nutzzeichen && wert.StartsWith(Praefix, StringComparison.Ordinal);
        return hatLaengeUndPraefix && !wert.AsSpan(Praefix.Length).ContainsAnyExcept(Alphabet);
    }

    public static string HashVon(string wert)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(wert));
        return Convert.ToHexStringLower(hash);
    }
}
