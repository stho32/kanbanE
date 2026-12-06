using System.Net.Sockets;

namespace KanbanE.BL.Start;

public sealed record Portbelegung(Portquelle Quelle, SocketError? Socketfehler, int? Fehlernummer)
{
    internal static Portbelegung Aus(Portquelle quelle, Exception fehler)
    {
        for (Exception? ausnahme = fehler; ausnahme is not null; ausnahme = ausnahme.InnerException)
        {
            if (ausnahme is SocketException socketAusnahme)
            {
                return new Portbelegung(quelle, socketAusnahme.SocketErrorCode, socketAusnahme.NativeErrorCode);
            }
        }

        return new Portbelegung(quelle, null, null);
    }
}
