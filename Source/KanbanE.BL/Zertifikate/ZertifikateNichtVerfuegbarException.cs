using KanbanE.BL.Start;

namespace KanbanE.BL.Zertifikate;

public sealed class ZertifikateNichtVerfuegbarException : StartVerweigertException
{
    public ZertifikateNichtVerfuegbarException(string ordner, string grund, Exception? ursache = null)
        : base(Startcode.Konfiguration, $"Zertifikate: {ordner}: {grund}", ursache)
    {
    }
}
