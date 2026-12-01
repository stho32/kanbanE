using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.IntegrationTests.Zertifikate;

internal sealed class StammzertifikatTestbestand : IDisposable
{
    private readonly DirectoryInfo _ordner = Directory.CreateTempSubdirectory("kanbanE-CA-");

    public string Ordner => _ordner.FullName;
    public string Konfiguration => Path.Combine(Ordner, "kanbanE.json");
    public Zertifikatsablage Ablage => Zertifikatsablage.NebenDerKonfiguration(Konfiguration);
    public string CaPem => Path.Combine(Ablage.Ordner, "ca.pem");
    public string CaSchluessel => Path.Combine(Ablage.Ordner, "ca.key");
    public string Ziel => Path.Combine(Ordner, "kanbanE-ca.pem");

    public Zertifizierungsstelle StelleCaAus(int jahr, bool mitAngehaengtemSchluessel = false)
    {
        var jetzt = new DateTimeOffset(jahr, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var ca = new Zertifikatsaussteller().StelleZertifizierungsstelleAus("test", jetzt);
        var pem = ca.ZertifikatPem;
        if (mitAngehaengtemSchluessel)
        {
            pem += "\n" + ca.SchluesselPem;
        }
        Directory.CreateDirectory(Ablage.Ordner);
        File.WriteAllText(CaPem, pem);
        File.WriteAllText(CaSchluessel, ca.SchluesselPem);
        return ca;
    }

    public string[] DateienImZertifikatsordner()
    {
        if (Directory.Exists(Ablage.Ordner))
        {
            return Directory.GetFileSystemEntries(Ablage.Ordner).Order(StringComparer.Ordinal).ToArray();
        }
        return [];
    }

    public void Dispose() => _ordner.Delete(recursive: true);
}
