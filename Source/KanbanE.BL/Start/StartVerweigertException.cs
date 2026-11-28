namespace KanbanE.BL.Start;

public class StartVerweigertException(Startcode code, string grund, Exception? ursache = null) : Exception(grund, ursache)
{
    public Startcode Code { get; } = code;

    public static StartVerweigertException PortBelegt(string adresse, int port, Exception ursache)
    {
        return new StartVerweigertException(Startcode.PortBelegt, $"Port {port} auf {adresse} ist belegt.", ursache);
    }
}
