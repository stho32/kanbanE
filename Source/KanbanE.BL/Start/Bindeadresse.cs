using System.Net;

namespace KanbanE.BL.Start;

public sealed record Bindeadresse(IPAddress? IpAdresse, bool IstLocalhost)
{
    public static Bindeadresse Aus(string adresse)
    {
        var istLocalhost = string.Equals(adresse, "localhost", StringComparison.OrdinalIgnoreCase);
        IPAddress.TryParse(adresse, out var ipAdresse);
        return new Bindeadresse(ipAdresse, istLocalhost);
    }
}
