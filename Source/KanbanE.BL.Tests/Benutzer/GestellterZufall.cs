using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Tests.Benutzer;

internal sealed class GestellterZufall : IZufall
{
    private readonly Queue<byte[]> _folgen;

    public GestellterZufall(params byte[][] folgen)
    {
        _folgen = new Queue<byte[]>(folgen);
    }

    public byte[] Bytes(int anzahl)
    {
        var folge = _folgen.Dequeue();
        if (folge.Length != anzahl)
        {
            throw new InvalidOperationException($"Gestellt waren {folge.Length} Byte, verlangt {anzahl}.");
        }

        return folge;
    }

    public static byte[] Aufsteigend(int beginn, int anzahl)
    {
        return Enumerable.Range(beginn, anzahl).Select(wert => (byte)wert).ToArray();
    }
}
