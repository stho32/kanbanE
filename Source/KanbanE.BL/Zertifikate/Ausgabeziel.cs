using KanbanE.BL.Start;

namespace KanbanE.BL.Zertifikate;

internal sealed class Ausgabeziel
{
    private const int MaximaleVerweise = 40;

    private Ausgabeziel(string pfad, string ordner)
    {
        Pfad = pfad;
        Ordner = ordner;
    }

    internal string Pfad { get; }
    internal string Ordner { get; }

    internal static Ausgabeziel Pruefe(string datei, string zertifikatsordner)
    {
        var zielFehlt = string.IsNullOrWhiteSpace(datei);
        if (zielFehlt)
        {
            throw Fehler(zertifikatsordner, "Zieldatei fehlt.");
        }

        try
        {
            var ziel = Path.GetFullPath(datei);
            var quellordner = Path.TrimEndingDirectorySeparator(Path.GetFullPath(zertifikatsordner));
            PruefeAbstand(ziel, quellordner);
            PruefeAbstand(LoeseVerweiseAuf(ziel), LoeseVerweiseAuf(quellordner));
            var zielordner = ErmittleZielordner(ziel);
            return new Ausgabeziel(ziel, zielordner);
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw Fehler(zertifikatsordner, "Ausgabeziel kann nicht geprüft werden.", fehler);
        }
    }

    private static void PruefeAbstand(string ziel, string zertifikatsordner)
    {
        var relativ = Path.GetRelativePath(zertifikatsordner, ziel);
        var ausserhalb = Path.IsPathRooted(relativ) || relativ == ".." ||
            relativ.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
        if (!ausserhalb)
        {
            throw Fehler(ziel, $"Ausgabeziel liegt im Zertifikatsordner {zertifikatsordner}.");
        }
    }

    private static string LoeseVerweiseAuf(string pfad, int verbleibendeVerweise = MaximaleVerweise)
    {
        var uebergeordnet = Path.GetDirectoryName(pfad);
        if (uebergeordnet is null)
        {
            return pfad;
        }

        var ordner = LoeseVerweiseAuf(uebergeordnet, verbleibendeVerweise);
        var eintrag = BildeEintrag(ordner, Path.GetFileName(pfad));
        return FolgeVerweis(eintrag, ordner, verbleibendeVerweise);
    }

    private static string BildeEintrag(string ordner, string name)
    {
        switch (name)
        {
            case ".":
                return ordner;
            case "..":
                var elternordner = Path.GetDirectoryName(ordner);
                if (elternordner is null)
                {
                    return ordner;
                }
                return elternordner;
            default:
                return Path.Combine(ordner, name);
        }
    }

    private static string FolgeVerweis(string eintrag, string ordner, int verbleibendeVerweise)
    {
        FileSystemInfo info = new FileInfo(eintrag);
        if (Directory.Exists(eintrag))
        {
            info = new DirectoryInfo(eintrag);
        }
        var verweis = info.LinkTarget;
        if (verweis is null)
        {
            return eintrag;
        }
        var zuVieleVerweise = verbleibendeVerweise == 0;
        if (zuVieleVerweise)
        {
            throw new IOException("Zu viele Verweise im Ausgabeziel.");
        }

        return LoeseVerweiseAuf(Path.Combine(ordner, verweis), verbleibendeVerweise - 1);
    }

    private static string ErmittleZielordner(string ziel)
    {
        var zielIstOrdner = Path.EndsInDirectorySeparator(ziel) || Directory.Exists(ziel);
        if (zielIstOrdner)
        {
            throw Fehler(ziel, "Ausgabeziel ist ein Verzeichnis.");
        }

        var ordner = Path.GetDirectoryName(ziel);
        if (ordner is null)
        {
            throw Fehler(ziel, "Ausgabeziel ist kein Dateipfad.");
        }
        var zielordnerFehlt = !Directory.Exists(ordner);
        if (zielordnerFehlt)
        {
            throw Fehler(ziel, "Zielordner fehlt oder ist nicht zugänglich.");
        }

        return ordner;
    }

    private static StartVerweigertException Fehler(string ort, string grund, Exception? ursache = null) =>
        new(Startcode.Konfiguration, $"Stammzertifikat: {ort}: {grund}", ursache);
}
