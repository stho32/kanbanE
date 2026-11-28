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

    public static Testkonfiguration Schreibe(string verbindungszeichenfolge, string adresse, int port)
    {
        var ordner = Directory.CreateTempSubdirectory("kanbanE-Test-");
        var pfad = Path.Combine(ordner.FullName, "kanbanE.json");
        var inhalt = JsonSerializer.Serialize(
            new Dictionary<string, object>
            {
                ["datenbank"] = verbindungszeichenfolge,
                ["adresse"] = adresse,
                ["port"] = port
            },
            new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(pfad, inhalt);
        return new Testkonfiguration(ordner, pfad);
    }

    public ValueTask DisposeAsync()
    {
        _ordner.Delete(recursive: true);
        return ValueTask.CompletedTask;
    }
}
