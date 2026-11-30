using System.Globalization;

namespace KanbanE.AcceptanceTests.Treiber;

internal static class Prozessspeicher
{
    internal static void PruefeGegenVollpufferung(long zuwachsInByte)
    {
        // Die 32-MiB-Probe trennt Vollpufferung vom Grundrauschen der Laufzeit.
        const long obergrenzeInByte = 4 * 1024 * 1024;
        TestContext.Out.WriteLine($"Anonymer RSS-Zuwachs bei 32 MiB Körper: {zuwachsInByte} Byte");
        Assert.That(zuwachsInByte, Is.LessThan(obergrenzeInByte), $"Speicher wuchs bei 32 MiB Körper um {zuwachsInByte} Byte");
    }

    internal static long AnonymResidentInByte(int prozessId)
    {
        // Der Körper landet auf anonymen Seiten. smaps_rollup zählt die Seiten direkt statt über die verzögerten VmRSS-Zähler.
        var zeilen = File.ReadLines($"/proc/{prozessId}/smaps_rollup");
        var anonym = zeilen.Single(zeile => zeile.StartsWith("Anonymous:", StringComparison.Ordinal));
        var kilobyte = anonym.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1];
        return long.Parse(kilobyte, CultureInfo.InvariantCulture) * 1024;
    }
}
