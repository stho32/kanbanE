using System.Globalization;
using System.Security.Cryptography;

namespace KanbanE.BL.Benutzer;

public sealed class Passwort
{
    private const string Verfahren = "pbkdf2-sha512";
    private const int Runden = 210_000;
    private const int SalzlaengeInByte = 16;
    private const int HashlaengeInByte = 32;
    private const char Trenner = '$';

    private readonly IZufall _zufall;

    public Passwort(IZufall zufall)
    {
        _zufall = zufall;
    }

    public Passworthash Hashe(string passwort)
    {
        var salz = _zufall.Bytes(SalzlaengeInByte);
        var hash = Leite(passwort, salz, Runden);
        return new Passworthash(string.Join(Trenner, Verfahren, Runden.ToString(CultureInfo.InvariantCulture), Convert.ToBase64String(salz), Convert.ToBase64String(hash)));
    }

    public bool Stimmt(Passworthash abgelegt, string passwort)
    {
        var teile = abgelegt.Wert.Split(Trenner);
        var hatVierTeileMitBekanntemVerfahren = teile.Length == 4 && teile[0] == Verfahren;
        if (!hatVierTeileMitBekanntemVerfahren)
        {
            return false;
        }

        var rundenSindLesbar = int.TryParse(teile[1], NumberStyles.None, CultureInfo.InvariantCulture, out var runden) && runden > 0;
        var salz = LiesBase64(teile[2]);
        var erwarteterHash = LiesBase64(teile[3]);
        var istVollstaendig = rundenSindLesbar && salz.Length > 0 && erwarteterHash.Length > 0;
        if (!istVollstaendig)
        {
            return false;
        }

        var berechneterHash = Leite(passwort, salz, runden, erwarteterHash.Length);
        return CryptographicOperations.FixedTimeEquals(berechneterHash, erwarteterHash);
    }

    private static byte[] Leite(string passwort, byte[] salz, int runden, int laengeInByte = HashlaengeInByte)
    {
        return Rfc2898DeriveBytes.Pbkdf2(passwort, salz, runden, HashAlgorithmName.SHA512, laengeInByte);
    }

    private static byte[] LiesBase64(string text)
    {
        var puffer = new byte[text.Length];
        var istBase64 = Convert.TryFromBase64String(text, puffer, out var anzahl);
        if (!istBase64)
        {
            return [];
        }

        return puffer[..anzahl];
    }
}
