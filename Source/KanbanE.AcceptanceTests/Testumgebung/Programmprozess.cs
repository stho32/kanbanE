using System.Diagnostics;
using System.Globalization;
using KanbanE.BL.Start;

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

    public static Programmprozess Starte(Testkonfiguration konfiguration, IReadOnlyDictionary<string, string>? umgebung, IReadOnlyList<string>? zusatzargumente, string? konfigurationspfad = null, bool mitStandardeingabe = false)
    {
        var start = BereiteProgrammstartVor(konfiguration, umgebung, zusatzargumente, konfigurationspfad);
        start.RedirectStandardInput = mitStandardeingabe;
        var prozess = new Process { StartInfo = start };
        var lauf = new Programmprozess(prozess);
        prozess.OutputDataReceived += (_, ereignis) => Merke(lauf._ausgabe, ereignis.Data);
        prozess.ErrorDataReceived += (_, ereignis) => Merke(lauf._fehler, ereignis.Data);
        prozess.Start();
        prozess.BeginOutputReadLine();
        prozess.BeginErrorReadLine();
        return lauf;
    }

    public async Task SchreibeStandardeingabeAsync(byte[] eingabe)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await using var strom = _prozess.StandardInput.BaseStream;
        try
        {
            await strom.WriteAsync(eingabe, frist.Token);
        }
        catch (IOException)
        {
            // Ein ablehnender Sonderlauf darf die Pipe schließen, ohne die restliche Eingabe zu lesen.
        }
    }

    private static ProcessStartInfo BereiteProgrammstartVor(Testkonfiguration konfiguration, IReadOnlyDictionary<string, string>? umgebung, IReadOnlyList<string>? zusatzargumente, string? konfigurationspfad)
    {
        var paketprogramm = Programmpfad.Veroeffentlicht();
        var start = new ProcessStartInfo
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = konfiguration.Ordner
        };
        if (paketprogramm is null)
        {
            start.FileName = "dotnet";
            start.ArgumentList.Add(Programmpfad.EntwicklungsDll());
        }
        else
        {
            start.FileName = paketprogramm;
        }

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

        if (paketprogramm is not null)
        {
            BereinigeDotnetUmgebung(start);
        }

        return start;
    }

    private static void BereinigeDotnetUmgebung(ProcessStartInfo start)
    {
        var dotnetVariablen = start.Environment.Keys.Where(IstDotnetPfadvorgabe).ToArray();
        foreach (var variable in dotnetVariablen)
        {
            start.Environment.Remove(variable);
        }

        var hatPfad = start.Environment.TryGetValue("PATH", out var pfad);
        if (!hatPfad || pfad is null)
        {
            pfad = "";
        }

        var ordner = pfad.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
        // Ein leerer PATH kann die Shell auf ihre Standardpfade zurückfallen lassen.
        var ordnerOhneDotnet = ordner.Where(eintrag => HatKeinDotnet(eintrag, start.WorkingDirectory)).DefaultIfEmpty(start.FileName);
        start.Environment["PATH"] = string.Join(Path.PathSeparator, ordnerOhneDotnet);
    }

    private static bool IstDotnetPfadvorgabe(string name)
    {
        return name.StartsWith("DOTNET_ROOT", StringComparison.OrdinalIgnoreCase)
            || name.Equals("DOTNET_HOST_PATH", StringComparison.OrdinalIgnoreCase);
    }

    private static bool HatKeinDotnet(string eintrag, string arbeitsordner)
    {
        var ordner = Path.GetFullPath(eintrag.Trim('"'), arbeitsordner);
        return !File.Exists(Path.Combine(ordner, "dotnet")) && !File.Exists(Path.Combine(ordner, "dotnet.exe"));
    }

    public async Task WarteAufBereitschaftAsync(Func<Task<bool>> istBereit)
    {
        var frist = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < frist)
        {
            if (_prozess.HasExited)
            {
                await _prozess.WaitForExitAsync();
                var exitcode = _prozess.ExitCode;
                var zeilen = Protokollleser.AusKonsole(Ausgabe());
                var verweigerung = zeilen.LastOrDefault(zeile => zeile.Ereignis == "start.verweigert" && zeile.Zahl("code") == exitcode);
                throw new VorBereitschaftBeendetException(exitcode, verweigerung?.Text("ursache"), Befund());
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

    internal sealed class VorBereitschaftBeendetException(int exitcode, string? ursache, string befund)
        : InvalidOperationException($"Das Programm endete vor der Bereitschaft mit {exitcode}. {befund}")
    {
        public bool BetrifftBelegtenPort(int port)
        {
            var portnummer = port.ToString(CultureInfo.InvariantCulture);
            return exitcode == (int)Startcode.PortBelegt
                && ursache is not null
                && ursache.StartsWith($"Port {portnummer} auf ", StringComparison.Ordinal)
                && ursache.EndsWith(" ist belegt.", StringComparison.Ordinal);
        }
    }
}
