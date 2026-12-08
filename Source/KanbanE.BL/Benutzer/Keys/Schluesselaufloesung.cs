using Microsoft.Data.SqlClient;
using Serilog;

namespace KanbanE.BL.Benutzer.Keys;

public sealed class Schluesselaufloesung
{
    public const string FalscheForm = "key.form";
    public const string UnbekannterKey = "key.unbekannt";
    public const string WiderrufenerKey = "key.widerrufen";
    private const int SqlBefehlsfristAbgelaufen = -2;
    private static readonly TimeSpan Vermerkfrist = TimeSpan.FromSeconds(ApiKeyRepository.VermerkfristInSekunden);
    private readonly Func<string, CancellationToken, Task<Keybenutzer?>> _findeBenutzer;
    private readonly Func<Guid, DateTimeOffset, int, CancellationToken, Task> _merkeNutzung;
    private readonly TimeProvider _uhr;
    private readonly ILogger _protokoll;

    public Schluesselaufloesung(ApiKeyRepository repository, TimeProvider uhr, ILogger protokoll)
        : this(repository.FindeBenutzerZumKeyAsync, repository.VermerkeNutzungAsync, uhr, protokoll)
    {
    }

    internal Schluesselaufloesung(Func<string, CancellationToken, Task<Keybenutzer?>> findeBenutzer,
        Func<Guid, DateTimeOffset, int, CancellationToken, Task> merkeNutzung, TimeProvider uhr, ILogger protokoll)
    {
        _findeBenutzer = findeBenutzer;
        _merkeNutzung = merkeNutzung;
        _uhr = uhr;
        _protokoll = protokoll;
    }

    public async Task<Keyaufloesung> AufloesenAsync(string wert, CancellationToken ct)
    {
        var hatGueltigeForm = Schluesselwert.HatGueltigeForm(wert);
        if (!hatGueltigeForm)
        {
            return new(null, FalscheForm);
        }

        var hash = Schluesselwert.HashVon(wert);
        var gefunden = await _findeBenutzer(hash, ct);
        if (gefunden is null)
        {
            return new(null, UnbekannterKey);
        }

        var istWiderrufen = gefunden.IstWiderrufen;
        if (istWiderrufen)
        {
            return new(null, WiderrufenerKey);
        }

        await VermerkeWennNoetigAsync(gefunden, ct);
        var benutzer = new AngemeldeterBenutzer(gefunden.Id, gefunden.Anmeldename, gefunden.Kuerzel, gefunden.IstSuperadmin,
            "", gefunden.MussPasswortAendern, gefunden.PersonId, Zugangsart.Key, gefunden.KeyId);
        return new(benutzer, null);
    }

    private async Task VermerkeWennNoetigAsync(Keybenutzer key, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var minute = SchneideAufMinuteAb(_uhr.GetUtcNow());
        var brauchtVermerk = BrauchtNutzungsvermerk(key, minute);
        if (brauchtVermerk)
        {
            await VermerkeMitFristAsync(key, minute, ct);
        }
    }

    private static DateTimeOffset SchneideAufMinuteAb(DateTimeOffset zeit) =>
        zeit.AddTicks(-(zeit.Ticks % TimeSpan.TicksPerMinute));

    private static bool BrauchtNutzungsvermerk(Keybenutzer key, DateTimeOffset minute) =>
        key.ZuletztBenutztAm is null
        || key.ZuletztBenutztAm < minute
        || (key.ZuletztBenutztAm == minute && key.ZuletztAlsPersonId != key.PersonId);

    private async Task VermerkeMitFristAsync(Keybenutzer key, DateTimeOffset minute, CancellationToken ct)
    {
        using var vermerkfrist = new CancellationTokenSource(Vermerkfrist, _uhr);
        using var abbruch = CancellationTokenSource.CreateLinkedTokenSource(ct, vermerkfrist.Token);
        try
        {
            await _merkeNutzung(key.KeyId, minute, key.PersonId, abbruch.Token);
        }
        catch (Exception fehler) when (IstFehlerDesVermerkens(fehler, vermerkfrist.IsCancellationRequested))
        {
            ct.ThrowIfCancellationRequested();
            var grund = GrundDesFehlers(fehler, vermerkfrist.IsCancellationRequested);
            _protokoll.Warning("key.nutzung-nicht-vermerkt keyId={KeyId} grund={Grund}", key.KeyId, grund);
        }

        ct.ThrowIfCancellationRequested();
    }

    private static bool IstFehlerDesVermerkens(Exception fehler, bool fristAbgelaufen) =>
        fehler is SqlException or TimeoutException || (fristAbgelaufen && fehler is OperationCanceledException);

    private static string GrundDesFehlers(Exception fehler, bool fristAbgelaufen)
    {
        var istZeitueberschreitung = fristAbgelaufen || fehler is TimeoutException or SqlException { Number: SqlBefehlsfristAbgelaufen };
        if (istZeitueberschreitung)
        {
            return "zeitueberschreitung";
        }

        return "datenbankfehler";
    }
}
