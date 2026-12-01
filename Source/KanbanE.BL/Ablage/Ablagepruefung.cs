using KanbanE.BL.Dateisystem;
using Serilog;

namespace KanbanE.BL.Ablage;

internal sealed class Ablagepruefung(GeschuetzteOrte orte, IAblagedateisystem system, TimeProvider uhr)
{
    private static readonly TimeSpan Frist = TimeSpan.FromSeconds(10);
    private readonly SemaphoreSlim _dateisystem = new(1, 1);

    internal async Task<Ablagefestlegung> PruefeAsync(string pfad, CancellationToken ct)
    {
        var normalisiert = Ablagepfad.Normalisiere(pfad, OperatingSystem.IsWindows());
        if (normalisiert is null)
        {
            return new(Ablageausgang.PfadUngueltig);
        }
        if (!orte.Erlaubt(normalisiert))
        {
            return new(Ablageausgang.NichtErlaubt);
        }
        if (!_dateisystem.Wait(0, ct))
        {
            return new(Ablageausgang.NichtSchreibbar);
        }

        using var abbrechen = new CancellationTokenSource();
        var frist = abbrechen.Token;
        var arbeit = Task.Run(() => Untersuche(pfad, frist), CancellationToken.None);
        try
        {
            return await arbeit.WaitAsync(Frist, uhr, ct);
        }
        catch (TimeoutException)
        {
            return new(Ablageausgang.NichtSchreibbar);
        }
        finally
        {
            await abbrechen.CancelAsync();
        }
    }

    private Ablagefestlegung Untersuche(string pfad, CancellationToken frist)
    {
        try
        {
            return UntersucheDateisystem(pfad, frist);
        }
        catch (UngueltigeVerweiskette)
        {
            return new(Ablageausgang.PfadUngueltig);
        }
        catch (OperationCanceledException) when (frist.IsCancellationRequested)
        {
            return new(Ablageausgang.NichtSchreibbar);
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Log.Debug("ablage.dateisystem ursache={Typ}", fehler.GetType().Name);
            return new(Ablageausgang.NichtSchreibbar);
        }
        finally
        {
            _dateisystem.Release();
        }
    }

    private Ablagefestlegung UntersucheDateisystem(string pfad, CancellationToken frist)
    {
        frist.ThrowIfCancellationRequested();
        var aufgeloest = Ablagepfad.Normalisiere(system.LoeseVerweiseAuf(pfad), OperatingSystem.IsWindows());
        if (aufgeloest is null)
        {
            return new(Ablageausgang.PfadUngueltig);
        }
        if (!orte.Erlaubt(aufgeloest))
        {
            return new(Ablageausgang.NichtErlaubt);
        }

        frist.ThrowIfCancellationRequested();
        var art = system.Art(aufgeloest);
        return art switch
        {
            Ablageort.Fehlt => new(Ablageausgang.NichtVorhanden),
            Ablageort.Datei => new(Ablageausgang.KeinOrdner),
            Ablageort.Ordner when system.Schreibprobe(aufgeloest, frist) => new(Ablageausgang.Festgelegt, aufgeloest),
            Ablageort.Ordner => new(Ablageausgang.NichtSchreibbar),
            _ => throw new ArgumentOutOfRangeException(nameof(art), art, null)
        };
    }
}
