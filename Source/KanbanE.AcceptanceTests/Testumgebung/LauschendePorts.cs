using System.Globalization;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class LauschendePorts
{
    private const string ZustandLauschend = "0A";

    public static IReadOnlyList<int> DesProzesses(int prozessId)
    {
        var socketsDesProzesses = SocketKennungen(prozessId);
        var ports = new SortedSet<int>();
        foreach (var tabelle in new[] { "tcp", "tcp6" })
        {
            foreach (var zeile in File.ReadAllLines($"/proc/{prozessId}/net/{tabelle}").Skip(1))
            {
                var felder = zeile.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var lokaleAdresse = felder[1];
                var zustand = felder[3];
                var kennung = felder[9];
                var gehoertDemProzessUndLauscht = zustand == ZustandLauschend && socketsDesProzesses.Contains(kennung);
                if (gehoertDemProzessUndLauscht)
                {
                    var portHex = lokaleAdresse[(lokaleAdresse.LastIndexOf(':') + 1)..];
                    ports.Add(int.Parse(portHex, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                }
            }
        }

        return ports.ToList();
    }

    private static HashSet<string> SocketKennungen(int prozessId)
    {
        var kennungen = new HashSet<string>();
        foreach (var deskriptor in Directory.EnumerateFiles($"/proc/{prozessId}/fd"))
        {
            var ziel = new FileInfo(deskriptor).LinkTarget;
            if (ziel is null)
            {
                continue;
            }

            var istSocket = ziel.StartsWith("socket:[", StringComparison.Ordinal);
            if (istSocket)
            {
                kennungen.Add(ziel["socket:[".Length..^1]);
            }
        }

        return kennungen;
    }
}
