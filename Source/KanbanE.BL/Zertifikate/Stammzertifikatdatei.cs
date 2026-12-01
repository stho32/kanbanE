using System.Text;
using KanbanE.BL.Start;

namespace KanbanE.BL.Zertifikate;

internal static class Stammzertifikatdatei
{
    private const UnixFileMode OeffentlichLesbar =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;

    internal static void Schreibe(Ausgabeziel ziel, Stammzertifikat zertifikat)
    {
        var zwischendatei = Path.Combine(ziel.Ordner, $".stammzertifikat-{Guid.NewGuid():N}.neu");
        try
        {
            SchreibeUndErsetze(zwischendatei, ziel.Pfad, zertifikat.Pem);
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
        {
            throw new StartVerweigertException(Startcode.Konfiguration,
                $"Stammzertifikat: {ziel.Ordner}: Zieldatei kann nicht geschrieben werden.", fehler);
        }
    }

    private static void SchreibeUndErsetze(string zwischendatei, string ziel, string pem)
    {
        var optionen = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        if (!OperatingSystem.IsWindows())
        {
            optionen.UnixCreateMode = OeffentlichLesbar;
        }

        var strom = new FileStream(zwischendatei, optionen);
        try
        {
            using (strom)
            {
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(strom.SafeFileHandle, OeffentlichLesbar);
                }
                strom.Write(Encoding.ASCII.GetBytes(pem));
                strom.Flush(flushToDisk: true);
            }
            File.Move(zwischendatei, ziel, overwrite: true);
        }
        catch
        {
            File.Delete(zwischendatei);
            throw;
        }
    }
}
