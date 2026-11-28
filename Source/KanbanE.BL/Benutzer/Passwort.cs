using System.Globalization;
using System.Security.Cryptography;
using KanbanE.BL.Benutzer.Anmelden;

namespace KanbanE.BL.Benutzer;

public sealed class Passwort : IPasswortverfahren
{
    private const string Verfahren = "pbkdf2-sha512";
    private const int Runden = 210_000;
    private const int SalzlaengeInByte = 16;
    private const int HashlaengeInByte = 32;
    private const int ScheinpasswortInByte = 32;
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

    public Passworthash ErzeugeScheinhash()
    {
        var zufallspasswort = Convert.ToBase64String(_zufall.Bytes(ScheinpasswortInByte));
        return Hashe(zufallspasswort);
    }

    public bool BrauchtNeuHash(Passworthash abgelegt)
    {
        var zerlegt = Zerlege(abgelegt.Wert);
        if (zerlegt is null)
        {
            return false;
        }

        return zerlegt.Runden < Runden;
    }

    public bool Stimmt(Passworthash abgelegt, string passwort)
    {
        var zerlegt = Zerlege(abgelegt.Wert);
        if (zerlegt is null)
        {
            return false;
        }

        var berechneterHash = Leite(passwort, zerlegt.Salz, zerlegt.Runden, zerlegt.Hash.Length);
        return CryptographicOperations.FixedTimeEquals(berechneterHash, zerlegt.Hash);
    }

    private static ZerlegterHash? Zerlege(string wert)
    {
        var teile = wert.Split(Trenner);
        var hatVierTeileMitBekanntemVerfahren = teile.Length == 4 && teile[0] == Verfahren;
        if (!hatVierTeileMitBekanntemVerfahren)
        {
            return null;
        }

        var rundenSindLesbar = int.TryParse(teile[1], NumberStyles.None, CultureInfo.InvariantCulture, out var runden) && runden > 0;
        var salz = LiesBase64(teile[2]);
        var hash = LiesBase64(teile[3]);
        var istVollstaendig = rundenSindLesbar && salz.Length > 0 && hash.Length > 0;
        if (!istVollstaendig)
        {
            return null;
        }

        return new ZerlegterHash(runden, salz, hash);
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

    private sealed record ZerlegterHash(int Runden, byte[] Salz, byte[] Hash);
}
