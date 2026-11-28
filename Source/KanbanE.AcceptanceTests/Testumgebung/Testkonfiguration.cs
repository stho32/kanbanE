using System.Text.Json;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal sealed class Testkonfiguration : IAsyncDisposable
{
    private readonly DirectoryInfo _ordner;

    private Testkonfiguration(DirectoryInfo ordner, string pfad)
    {
        _ordner = ordner;
        Pfad = pfad;
    }

    public string Pfad { get; }

    public string Ordner => _ordner.FullName;

    public string Zertifikatsordner => Path.Combine(_ordner.FullName, "zertifikate");

    public string Stammzertifikat => Path.Combine(Zertifikatsordner, "ca.pem");

    public string LiesDatei()
    {
        return File.ReadAllText(Pfad);
    }

    public static Testkonfiguration Schreibe(string verbindungszeichenfolge, string adresse, int? port)
    {
        var ordner = Directory.CreateTempSubdirectory("kanbanE-Test-");
        var pfad = Path.Combine(ordner.FullName, "kanbanE.json");
        var schluessel = new Dictionary<string, object> { ["datenbank"] = verbindungszeichenfolge, ["adresse"] = adresse };
        if (port is int portnummer)
        {
            schluessel.Add("port", portnummer);
        }

        var inhalt = JsonSerializer.Serialize(schluessel, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(pfad, inhalt);
        return new Testkonfiguration(ordner, pfad);
    }

    public ValueTask DisposeAsync()
    {
        var zertifikatsordnerBesteht = Directory.Exists(Zertifikatsordner);
        if (zertifikatsordnerBesteht)
        {
            File.SetUnixFileMode(Zertifikatsordner, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        _ordner.Delete(recursive: true);
        return ValueTask.CompletedTask;
    }
}
