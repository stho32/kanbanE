using System.Diagnostics;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal sealed class Programmprozess : IAsyncDisposable
{
    private readonly Process _prozess;
    private readonly List<string> _ausgabe = [];
    private readonly List<string> _fehler = [];

    private Programmprozess(Process prozess)
    {
        _prozess = prozess;
    }

    public int ProzessId => _prozess.Id;

    public bool IstBeendet => _prozess.HasExited;

    public static Programmprozess Starte(Testkonfiguration konfiguration, IReadOnlyDictionary<string, string>? umgebung, IReadOnlyList<string>? zusatzargumente, string? konfigurationspfad = null)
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
        var lauf = new Programmprozess(prozess);
        prozess.OutputDataReceived += (_, ereignis) => Merke(lauf._ausgabe, ereignis.Data);
        prozess.ErrorDataReceived += (_, ereignis) => Merke(lauf._fehler, ereignis.Data);
        prozess.Start();
        prozess.BeginOutputReadLine();
        prozess.BeginErrorReadLine();
        return lauf;
    }

    public async Task WarteAufBereitschaftAsync(Func<Task<bool>> istBereit)
    {
        var frist = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < frist)
        {
            if (_prozess.HasExited)
            {
                throw new InvalidOperationException($"Das Programm endete vor der Bereitschaft mit {_prozess.ExitCode}. {Befund()}");
            }

            var antwortetBereit = await istBereit();
            if (antwortetBereit)
            {
                return;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"Das Programm wurde nicht bereit. {Befund()}");
    }

    public async Task<int> WarteAufEndeAsync()
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        try
        {
            await _prozess.WaitForExitAsync(frist.Token);
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException($"Das Programm endete nicht. {Befund()}");
        }

        return _prozess.ExitCode;
    }

    public async Task<string> WarteAufStartzeileAsync(string adresse)
    {
        var frist = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < frist)
        {
            var zeile = Ausgabe().LastOrDefault(eintrag => IstStartzeileFuer(eintrag, adresse));
            if (zeile is not null)
            {
                return zeile;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException($"Keine Startzeile mit {adresse}. {Befund()}");
    }

    private static bool IstStartzeileFuer(string eintrag, string adresse)
    {
        var zeile = Protokollzeile.Lies(eintrag);
        return zeile is not null && zeile.Ereignis == "start.bereit" && zeile.Text("adresse") == adresse;
    }

    public IReadOnlyList<string> Ausgabe()
    {
        lock (_ausgabe)
        {
            return _ausgabe.ToArray();
        }
    }

    public IReadOnlyList<string> Fehlerausgabe()
    {
        lock (_fehler)
        {
            return _fehler.ToArray();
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

    public async Task BeendeGeordnetAsync()
    {
        if (_prozess.HasExited)
        {
            return;
        }

        var signal = new ProcessStartInfo("kill") { UseShellExecute = false };
        signal.ArgumentList.Add("-TERM");
        signal.ArgumentList.Add(_prozess.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        using var sender = Process.Start(signal) ?? throw new InvalidOperationException("kill ließ sich nicht starten.");
        await sender.WaitForExitAsync();
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await _prozess.WaitForExitAsync(frist.Token);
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
        return $"Ausgabe: {string.Join(" | ", Ausgabe())} · Fehler: {string.Join(" | ", Fehlerausgabe())}";
    }
}
