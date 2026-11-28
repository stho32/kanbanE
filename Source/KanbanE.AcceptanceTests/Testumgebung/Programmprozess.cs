using System.Diagnostics;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal sealed class Programmprozess : IAsyncDisposable
{
    private static readonly HttpClient Client = new();

    private readonly Process _prozess;
    private readonly List<string> _ausgabe = [];
    private readonly List<string> _fehler = [];

    private Programmprozess(Process prozess, string adresse)
    {
        _prozess = prozess;
        Adresse = adresse;
    }

    public int ProzessId => _prozess.Id;

    public string Adresse { get; }

    public static Programmprozess Starte(Testkonfiguration konfiguration, string adresse, IReadOnlyDictionary<string, string>? umgebung, IReadOnlyList<string>? zusatzargumente, string? konfigurationspfad = null)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = konfiguration.Ordner
        };
        start.ArgumentList.Add(Programmpfad.Ermittle());
        start.ArgumentList.Add("--konfiguration");
        start.ArgumentList.Add(konfigurationspfad ?? konfiguration.Pfad);
        foreach (var argument in zusatzargumente ?? [])
        {
            start.ArgumentList.Add(argument);
        }

        foreach (var eintrag in umgebung ?? new Dictionary<string, string>())
        {
            start.Environment[eintrag.Key] = eintrag.Value;
        }

        var prozess = new Process { StartInfo = start };
        var lauf = new Programmprozess(prozess, adresse);
        prozess.OutputDataReceived += (_, ereignis) => Merke(lauf._ausgabe, ereignis.Data);
        prozess.ErrorDataReceived += (_, ereignis) => Merke(lauf._fehler, ereignis.Data);
        prozess.Start();
        prozess.BeginOutputReadLine();
        prozess.BeginErrorReadLine();
        return lauf;
    }

    public async Task WarteAufBereitschaftAsync()
    {
        var frist = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < frist)
        {
            if (_prozess.HasExited)
            {
                throw new InvalidOperationException($"Das Programm endete vor der Bereitschaft mit {_prozess.ExitCode}. {Befund()}");
            }

            try
            {
                using var antwort = await Client.GetAsync($"{Adresse}/api/instanz");
                if (antwort.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"Das Programm wurde nicht bereit. {Befund()}");
    }

    public async Task<string> WarteAufStartzeileAsync()
    {
        var frist = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < frist)
        {
            var zeile = Ausgabe().LastOrDefault(eintrag => eintrag.Contains("start.bereit", StringComparison.Ordinal)
                && eintrag.Contains(Adresse, StringComparison.Ordinal));
            if (zeile is not null)
            {
                return zeile;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException($"Keine Startzeile mit {Adresse}. {Befund()}");
    }

    public IReadOnlyList<string> Ausgabe()
    {
        lock (_ausgabe)
        {
            return _ausgabe.ToArray();
        }
    }

    public async Task BeendeAsync()
    {
        if (_prozess.HasExited)
        {
            return;
        }

        _prozess.Kill(entireProcessTree: true);
        await _prozess.WaitForExitAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await BeendeAsync();
        _prozess.Dispose();
    }

    private static void Merke(List<string> zeilen, string? zeile)
    {
        if (zeile is null)
        {
            return;
        }

        lock (zeilen)
        {
            zeilen.Add(zeile);
        }
    }

    private string Befund()
    {
        var fehler = _fehler.ToArray();
        return $"Ausgabe: {string.Join(" | ", Ausgabe())} · Fehler: {string.Join(" | ", fehler)}";
    }
}
