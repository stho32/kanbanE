namespace KanbanE.BL.Start;

public class StartVerweigertException(Startcode code, string grund, Exception? ursache = null) : Exception(grund, ursache)
{
    public Startcode Code { get; } = code;

    public Portbelegung? Portdiagnose { get; private init; }

    public static StartVerweigertException PortBelegt(string adresse, int port, Portquelle quelle, Exception ursache)
    {
        var diagnose = Portbelegung.Aus(quelle, ursache);
        return new StartVerweigertException(Startcode.PortBelegt, $"Port {port} auf {adresse} ist belegt.", ursache)
        {
            Portdiagnose = diagnose
        };
    }
}
