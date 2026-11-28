using System.Security.Cryptography;

namespace KanbanE.BL.Benutzer;

public sealed class Zufall : IZufall
{
    public byte[] Bytes(int anzahl)
    {
        return RandomNumberGenerator.GetBytes(anzahl);
    }
}
