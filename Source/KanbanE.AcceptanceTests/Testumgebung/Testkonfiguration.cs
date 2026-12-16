using System.Text.Json;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal sealed class Testkonfiguration : IAsyncDisposable
{
    public const string Keygrenze = "key-anfragen-je-sekunde";
    public const int HoechstenKeytakt = 1000;
    private readonly DirectoryInfo _ordner;
    private FreierPort.Portreservierung? _portreservierung;

    private Testkonfiguration(DirectoryInfo ordner, string pfad)
    {
        _ordner = ordner;
        Pfad = pfad;
    }

    public string Pfad { get; }

    public string Ordner => _ordner.FullName;

    public string Logordner { get; private init; } = "";

    public string Tagesdatei => Path.Combine(Logordner, $"kanbanE-{DateTime.Now:yyyyMMdd}.json");

    public string Zertifikatsordner => Path.Combine(_ordner.FullName, "zertifikate");

    public string Stammzertifikat => Path.Combine(Zertifikatsordner, "ca.pem");

    public int? ReservierterPort => _portreservierung?.Nummer;

    public string LiesDatei()
    {
        return File.ReadAllText(Pfad);
    }

    public static Testkonfiguration SchreibeMitFreiemPort(string verbindungszeichenfolge, string adresse,
        out int port, string? logOrdner = null, string? logStufe = null)
    {
        var reservierung = FreierPort.Ermittle();
        try
        {
            port = reservierung.Nummer;
            var konfiguration = Schreibe(verbindungszeichenfolge, adresse, port, logOrdner, logStufe);
            konfiguration._portreservierung = reservierung;
            return konfiguration;
        }
        catch
        {
            reservierung.Dispose();
            throw;
        }
    }

    public static Testkonfiguration Schreibe(string verbindungszeichenfolge, string adresse, int? port, string? logOrdner = null, string? logStufe = null)
    {
        var ordner = Directory.CreateTempSubdirectory("kanbanE-Test-");
        var pfad = Path.Combine(ordner.FullName, "kanbanE.json");
        // Die Takt-Grenze je Key steht für die Tests auf ihrem Höchstwert: viele Tests rufen schnelle Folgen mit einem Key und prüfen etwas anderes als die Flut
        // (R00161); die Tests der Flut setzen ihre Grenze selbst.
        var schluessel = new Dictionary<string, object>
        {
            ["datenbank"] = verbindungszeichenfolge, ["adresse"] = adresse, [Keygrenze] = HoechstenKeytakt
        };
        if (port is int portnummer)
        {
            schluessel.Add("port", portnummer);
        }

        if (logOrdner is not null)
        {
            schluessel.Add("log-ordner", logOrdner);
        }

        if (logStufe is not null)
        {
            schluessel.Add("log-stufe", logStufe);
        }

        File.WriteAllText(pfad, JsonSerializer.Serialize(schluessel, new JsonSerializerOptions { WriteIndented = true }));
        return new Testkonfiguration(ordner, pfad) { Logordner = Path.GetFullPath(logOrdner ?? "log", ordner.FullName) };
    }

    public void SetzeLogStufe(string logStufe)
    {
        SetzeDateischluessel("log-stufe", logStufe);
    }

    public int WechsleReserviertenPort(IReadOnlyCollection<int> versuchtePorts)
    {
        var bisher = _portreservierung;
        if (bisher is null)
        {
            throw new InvalidOperationException("Nur ein selbst reservierter Port kann gewechselt werden.");
        }

        var neu = FreierPort.Ermittle(versuchtePorts);
        try
        {
            SetzeDateischluessel("port", neu.Nummer);
        }
        catch
        {
            neu.Dispose();
            throw;
        }

        _portreservierung = neu;
        bisher.Dispose();
        return neu.Nummer;
    }

    public void SetzeEinstellung(string schluesselname, object wert) => SetzeDateischluessel(schluesselname, wert);

    public void EntferneEinstellung(string schluesselname)
    {
        var schluessel = JsonSerializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(Pfad))!;
        schluessel.Remove(schluesselname);
        File.WriteAllText(Pfad, JsonSerializer.Serialize(schluessel, new JsonSerializerOptions { WriteIndented = true }));
    }

    private void SetzeDateischluessel(string schluesselname, object wert)
    {
        var schluessel = JsonSerializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(Pfad))!;
        schluessel[schluesselname] = wert;
        File.WriteAllText(Pfad, JsonSerializer.Serialize(schluessel, new JsonSerializerOptions { WriteIndented = true }));
    }

    public ValueTask DisposeAsync()
    {
        try
        {
            var zertifikatsordnerBesteht = Directory.Exists(Zertifikatsordner);
            if (zertifikatsordnerBesteht && !OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(Zertifikatsordner, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }

            _ordner.Delete(recursive: true);
            return ValueTask.CompletedTask;
        }
        finally
        {
            _portreservierung?.Dispose();
        }
    }
}
