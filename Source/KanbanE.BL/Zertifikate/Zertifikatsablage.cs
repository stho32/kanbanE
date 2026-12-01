using System.Text;

namespace KanbanE.BL.Zertifikate;

public sealed class Zertifikatsablage : IZertifikatsablage
{
    private const UnixFileMode Ordnerrechte = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    private const UnixFileMode NurEigentuemer = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const UnixFileMode FuerAlleLesbar = NurEigentuemer | UnixFileMode.GroupRead | UnixFileMode.OtherRead;

    private const string Zertifikatsordner = "zertifikate";
    private const string CaZertifikat = "ca.pem";
    private const string CaSchluessel = "ca.key";
    private const string ServerZertifikat = "server.pem";
    private const string ServerSchluessel = "server.key";

    public Zertifikatsablage(string ordner)
    {
        Ordner = ordner;
    }

    public string Ordner { get; }

    public static Zertifikatsablage NebenDerKonfiguration(string konfigurationsdatei)
    {
        var konfigurationsordner = Path.GetDirectoryName(Path.GetFullPath(konfigurationsdatei));
        if (konfigurationsordner is null)
        {
            throw new ZertifikateNichtVerfuegbarException(konfigurationsdatei, "die Konfigurationsdatei liegt in keinem Ordner");
        }

        return new Zertifikatsablage(Path.Combine(konfigurationsordner, Zertifikatsordner));
    }

    public Zertifikatsbestand Lies()
    {
        try
        {
            return new Zertifikatsbestand(LiesDatei(CaZertifikat), LiesDatei(CaSchluessel),
                LiesErsetzbareServerdatei(ServerZertifikat), LiesErsetzbareServerdatei(ServerSchluessel));
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
        {
            throw new ZertifikateNichtVerfuegbarException(Ordner, $"nicht lesbar ({fehler.Message})", fehler);
        }
    }

    public string LiesStammzertifikat()
    {
        var pfad = Path.Combine(Ordner, CaZertifikat);
        try
        {
            var dateiIstVerweis = File.GetAttributes(pfad).HasFlag(FileAttributes.ReparsePoint);
            if (dateiIstVerweis)
            {
                throw new ZertifikateNichtVerfuegbarException(Ordner, "ca.pem darf kein Verweis sein.");
            }
            return File.ReadAllText(pfad, Encoding.ASCII);
        }
        catch (Exception fehler) when (fehler is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new ZertifikateNichtVerfuegbarException(Ordner, "ca.pem fehlt. Instanz zuerst einmal starten.", fehler);
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
        {
            throw new ZertifikateNichtVerfuegbarException(Ordner, "ca.pem ist nicht lesbar.", fehler);
        }
    }

    public void SchreibeNeu(Zertifizierungsstelle zertifizierungsstelle, Serverzertifikat serverzertifikat)
    {
        SchreibeGemeinsam(
        [
            new Zertifikatsdatei(CaSchluessel, zertifizierungsstelle.SchluesselPem, NurEigentuemer),
            new Zertifikatsdatei(CaZertifikat, zertifizierungsstelle.ZertifikatPem, FuerAlleLesbar),
            new Zertifikatsdatei(ServerSchluessel, serverzertifikat.SchluesselPem, NurEigentuemer),
            new Zertifikatsdatei(ServerZertifikat, serverzertifikat.ZertifikatPem, FuerAlleLesbar)
        ]);
    }

    public void ErsetzeServer(Serverzertifikat serverzertifikat)
    {
        ErsetzeServer(serverzertifikat, null);
    }

    internal void ErsetzeServer(Serverzertifikat serverzertifikat, Action? nachSchluesseltausch)
    {
        SchreibeGemeinsam(
        [
            new Zertifikatsdatei(ServerSchluessel, serverzertifikat.SchluesselPem, NurEigentuemer),
            new Zertifikatsdatei(ServerZertifikat, serverzertifikat.ZertifikatPem, FuerAlleLesbar)
        ], nachSchluesseltausch);
    }

    private string? LiesDatei(string name)
    {
        var pfad = Path.Combine(Ordner, name);
        try
        {
            return File.ReadAllText(pfad, Encoding.ASCII);
        }
        catch (Exception fehler) when (fehler is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    private string? LiesErsetzbareServerdatei(string name)
    {
        try
        {
            return LiesDatei(name);
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
        {
            // Für die Paarprüfung zählt eine nicht lesbare Serverdatei wie ein ungültiges PEM.
            return string.Empty;
        }
    }

    private void SchreibeGemeinsam(IReadOnlyList<Zertifikatsdatei> dateien, Action? nachErsterUmbenennung = null)
    {
        var zwischendateien = new List<string>();
        try
        {
            StelleOrdnerSicher();
            foreach (var datei in dateien)
            {
                zwischendateien.Add(SchreibeZwischendatei(datei));
            }

            for (var index = 0; index < dateien.Count; index++)
            {
                File.Move(zwischendateien[index], Path.Combine(Ordner, dateien[index].Name), overwrite: true);
                if (index == 0)
                {
                    nachErsterUmbenennung?.Invoke();
                }
            }
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
        {
            EntferneZwischendateien(zwischendateien);
            throw new ZertifikateNichtVerfuegbarException(Ordner, $"nicht beschreibbar ({fehler.Message})", fehler);
        }
    }

    private void StelleOrdnerSicher()
    {
        var ordnerBesteht = Directory.Exists(Ordner);
        if (ordnerBesteht)
        {
            return;
        }

        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(Ordner);
            return;
        }

        Directory.CreateDirectory(Ordner, Ordnerrechte);
        File.SetUnixFileMode(Ordner, Ordnerrechte);
    }

    private string SchreibeZwischendatei(Zertifikatsdatei datei)
    {
        var zwischendatei = Path.Combine(Ordner, $".{datei.Name}.{Guid.NewGuid():N}.neu");
        var optionen = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        if (!OperatingSystem.IsWindows())
        {
            optionen.UnixCreateMode = datei.Rechte;
        }

        using var strom = new FileStream(zwischendatei, optionen);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(strom.SafeFileHandle, datei.Rechte);
        }

        strom.Write(Encoding.ASCII.GetBytes(datei.Inhalt));
        strom.Flush(flushToDisk: true);
        return zwischendatei;
    }

    private static void EntferneZwischendateien(IEnumerable<string> zwischendateien)
    {
        foreach (var zwischendatei in zwischendateien)
        {
            File.Delete(zwischendatei);
        }
    }

    private sealed record Zertifikatsdatei(string Name, string Inhalt, UnixFileMode Rechte);
}
