using System.Security.Cryptography;
using KanbanE.BL.Dateisystem;
using Serilog;

namespace KanbanE.BL.Ablage;

internal sealed class Ablagedateisystem : IAblagedateisystem
{
    private readonly Func<string> _probename;

    internal Ablagedateisystem() : this(() => $".kanbane-probe-{Convert.ToHexString(RandomNumberGenerator.GetBytes(16))}")
    {
    }

    internal Ablagedateisystem(Func<string> probename)
    {
        _probename = probename;
    }

    public string LoeseVerweiseAuf(string pfad)
    {
        if (OperatingSystem.IsWindows())
        {
            var aufgeloest = Verweispfad.LoeseAuf(pfad);
            return WindowsEndpfad.LiesWennVorhanden(aufgeloest) ?? aufgeloest;
        }

        return Verweispfad.LoeseAuf(pfad);
    }

    public Ablageort Art(string pfad)
    {
        try
        {
            return File.GetAttributes(pfad).HasFlag(FileAttributes.Directory) ? Ablageort.Ordner : Ablageort.Datei;
        }
        catch (Exception fehler) when (fehler is FileNotFoundException or DirectoryNotFoundException)
        {
            return Ablageort.Fehlt;
        }
    }

    public bool Schreibprobe(string ordner, CancellationToken frist)
    {
        var name = _probename();
        var pfad = Path.Combine(ordner, name);
        var erstellt = false;
        var inhaltStimmt = false;
        var geloescht = false;
        try
        {
            frist.ThrowIfCancellationRequested();
            using var datei = new FileStream(pfad, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
            erstellt = true;
            inhaltStimmt = SchreibeUndLies(datei, frist);
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
        {
            return false;
        }
        finally
        {
            if (erstellt)
            {
                geloescht = LoescheProbe(pfad, ordner, name);
            }
        }

        return inhaltStimmt && geloescht && !frist.IsCancellationRequested;
    }

    private static bool SchreibeUndLies(FileStream datei, CancellationToken frist)
    {
        ReadOnlySpan<byte> original = "kanbanE"u8;
        frist.ThrowIfCancellationRequested();
        datei.Write(original);
        datei.Flush(flushToDisk: true);
        frist.ThrowIfCancellationRequested();
        datei.Position = 0;
        Span<byte> gelesen = stackalloc byte[original.Length];
        datei.ReadExactly(gelesen);
        return original.SequenceEqual(gelesen);
    }

    private static bool LoescheProbe(string pfad, string ordner, string name)
    {
        try
        {
            File.Delete(pfad);
            return true;
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
        {
            Log.Warning("ablage.probe-rest ordner={Ordner} datei={Name}", ordner, name);
            return false;
        }
    }
}
