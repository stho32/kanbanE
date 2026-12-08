using KanbanE.BL.Dateisystem;
using Serilog;

namespace KanbanE.BL.Ablage;

// Erreichbarkeit bei jedem Abruf, Schreibprobe je Ordner höchstens einmal in 60 s und nie länger als 10 s (R00041);
// je Ablage läuft höchstens eine Untersuchung zugleich, auch wenn das Dateisystem hängt (ADR-0058).
internal sealed class Ablagezustand(GeschuetzteOrte orte, IAblagedateisystem system, TimeProvider uhr, ILogger protokoll)
{
    private static readonly TimeSpan Gedaechtnisdauer = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan Frist = TimeSpan.FromSeconds(10);
    private readonly Lock _sperre = new();
    private readonly Dictionary<int, Schreibprobe> _probeJeAblage = [];
    private readonly Dictionary<int, bool> _erreichbarJeAblage = [];
    private readonly Dictionary<int, Task<Ortsbefund>> _untersuchungJeAblage = [];

    internal int LaufendeUntersuchungen
    {
        get
        {
            lock (_sperre)
            {
                return _untersuchungJeAblage.Values.Count(untersuchung => !untersuchung.IsCompleted);
            }
        }
    }

    internal async Task<Ablagezustandsbild> LiesAsync(Ablagezeile zeile, CancellationToken ct)
    {
        var ort = await UntersucheInnerhalbDerFristAsync(zeile, ct);
        ProtokolliereWechsel(zeile, ort.IstErreichbar);
        if (!ort.IstErreichbar)
        {
            return new(false, false, GemerkteProbe(zeile.Id)?.GestartetAm);
        }
        if (!ort.IstErlaubt)
        {
            return new(true, false, null);
        }

        var probe = HoleOderStarteProbe(zeile.Id, ort.AufgeloesterPfad!);
        var schreibbar = await ErgebnisInnerhalbDerFristAsync(probe, ct);
        return new(true, schreibbar, probe.GestartetAm);
    }

    private async Task<Ortsbefund> UntersucheInnerhalbDerFristAsync(Ablagezeile zeile, CancellationToken ct)
    {
        var untersuchung = HoleOderStarteUntersuchung(zeile);
        try
        {
            return await untersuchung.WaitAsync(Frist, uhr, ct);
        }
        catch (TimeoutException)
        {
            return new(false, false, null);
        }
    }

    private Task<Ortsbefund> HoleOderStarteUntersuchung(Ablagezeile zeile)
    {
        lock (_sperre)
        {
            var laeuftNoch = _untersuchungJeAblage.TryGetValue(zeile.Id, out var untersuchung) && !untersuchung.IsCompleted;
            if (laeuftNoch)
            {
                return untersuchung!;
            }

            var neue = Task.Run(() => Untersuche(zeile.Pfad), CancellationToken.None);
            _untersuchungJeAblage[zeile.Id] = neue;
            return neue;
        }
    }

    private Ortsbefund Untersuche(string pfad)
    {
        try
        {
            var aufgeloest = Ablagepfad.Normalisiere(system.LoeseVerweiseAuf(pfad), OperatingSystem.IsWindows());
            if (aufgeloest is null)
            {
                return new(false, false, null);
            }

            var istOrdner = system.Art(aufgeloest) == Ablageort.Ordner;
            return new(istOrdner, orte.Erlaubt(aufgeloest), aufgeloest);
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            protokoll.Debug("ablage.dateisystem ursache={Typ}", fehler.GetType().Name);
            return new(false, false, null);
        }
    }

    private void ProtokolliereWechsel(Ablagezeile zeile, bool istErreichbar)
    {
        bool warErreichbar;
        lock (_sperre)
        {
            var istBekannt = _erreichbarJeAblage.TryGetValue(zeile.Id, out warErreichbar);
            if (!istBekannt)
            {
                warErreichbar = true;
            }
            _erreichbarJeAblage[zeile.Id] = istErreichbar;
        }

        var istWeggefallen = warErreichbar && !istErreichbar;
        var istWiedergekommen = !warErreichbar && istErreichbar;
        if (istWeggefallen)
        {
            protokoll.Warning("ablage.nicht-erreichbar ablage={Ablage}", zeile.Id);
        }
        if (istWiedergekommen)
        {
            protokoll.Information("ablage.wieder-erreichbar ablage={Ablage}", zeile.Id);
        }
    }

    private Schreibprobe? GemerkteProbe(int ablageId)
    {
        lock (_sperre)
        {
            _probeJeAblage.TryGetValue(ablageId, out var probe);
            return probe;
        }
    }

    private Schreibprobe HoleOderStarteProbe(int ablageId, string ordner)
    {
        lock (_sperre)
        {
            var jetzt = uhr.GetUtcNow();
            var hatProbe = _probeJeAblage.TryGetValue(ablageId, out var probe);
            var istNochGueltig = hatProbe && jetzt - probe!.GestartetAm < Gedaechtnisdauer;
            var laeuftNoch = hatProbe && !probe!.Arbeit.IsCompleted;
            if (istNochGueltig || laeuftNoch)
            {
                return probe!;
            }

            var neue = new Schreibprobe(jetzt, Task.Run(() => system.Schreibprobe(ordner, CancellationToken.None), CancellationToken.None));
            _probeJeAblage[ablageId] = neue;
            return neue;
        }
    }

    private async Task<bool> ErgebnisInnerhalbDerFristAsync(Schreibprobe probe, CancellationToken ct)
    {
        try
        {
            return await probe.Arbeit.WaitAsync(Frist, uhr, ct);
        }
        catch (TimeoutException)
        {
            return false;
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
        {
            protokoll.Debug("ablage.dateisystem ursache={Typ}", fehler.GetType().Name);
            return false;
        }
    }

    private sealed record Ortsbefund(bool IstErreichbar, bool IstErlaubt, string? AufgeloesterPfad);

    private sealed record Schreibprobe(DateTimeOffset GestartetAm, Task<bool> Arbeit);
}
