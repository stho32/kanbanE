namespace KanbanE.Web.Protokoll;

// Reicht den Anfragekörper unverändert durch und zählt die Bytes, die ein Leser tatsächlich davon bekommen hat. Was Kestrel selbst vom Socket holt oder nach
// der Antwort verwirft, zählt nicht: das Feld `koerper_gelesen` der Zeile `anfrage.beantwortet` sagt, ob und wie viel ein Weg vom Körper gelesen hat.
internal sealed class Koerperzaehler(Stream inneres) : Stream
{
    private long _gelesen;

    public long Gelesen => Interlocked.Read(ref _gelesen);

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count) => Zaehle(inneres.Read(buffer, offset, count));

    public override int Read(Span<byte> buffer) => Zaehle(inneres.Read(buffer));

    public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) =>
        Zaehle(await inneres.ReadAsync(buffer.AsMemory(offset, count), ct));

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default) =>
        Zaehle(await inneres.ReadAsync(buffer, ct));

    public override void Flush() => throw new NotSupportedException();

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    private int Zaehle(int gelesen)
    {
        Interlocked.Add(ref _gelesen, gelesen);
        return gelesen;
    }
}
