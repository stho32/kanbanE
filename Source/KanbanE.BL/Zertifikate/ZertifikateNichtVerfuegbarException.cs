namespace KanbanE.BL.Zertifikate;

public sealed class ZertifikateNichtVerfuegbarException : Exception
{
    public ZertifikateNichtVerfuegbarException(string ordner, string grund, Exception? ursache = null)
        : base($"Zertifikate: {ordner}: {grund}", ursache)
    {
    }
}
