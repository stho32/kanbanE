using Serilog;

namespace KanbanE.BL.Benutzer.Keys;

public sealed class Schluesselaufloesung
{
    public const string FalscheForm = "key.form";
    public const string UnbekannterKey = "key.unbekannt";
    public const string WiderrufenerKey = "key.widerrufen";
    private static readonly TimeSpan Vermerkfrist = TimeSpan.FromSeconds(ApiKeyRepository.VermerkfristInSekunden);
    private readonly Func<string, CancellationToken, Task<Keybenutzer?>> _findeBenutzer;
    private readonly Func<Guid, CancellationToken, Task<Keybenutzer?>> _findeNachKeyId;
    private readonly Func<Guid, DateTimeOffset, int?, CancellationToken, Task> _merkeNutzung;
    private readonly TimeProvider _uhr;
    private readonly ILogger _protokoll;

    public Schluesselaufloesung(ApiKeyRepository repository, TimeProvider uhr, ILogger protokoll)
        : this(repository.FindeBenutzerZumKeyAsync, repository.FindeBenutzerZurKeyIdAsync, repository.VermerkeNutzungAsync, uhr, protokoll)
    {
    }

    internal Schluesselaufloesung(Func<string, CancellationToken, Task<Keybenutzer?>> findeBenutzer,
        Func<Guid, DateTimeOffset, int?, CancellationToken, Task> merkeNutzung, TimeProvider uhr, ILogger protokoll)
        : this(findeBenutzer, (_, _) => throw new InvalidOperationException("Diese Auflösung kennt keine Prüfung nach KeyId."),
            merkeNutzung, uhr, protokoll)
    {
    }

    internal Schluesselaufloesung(Func<string, CancellationToken, Task<Keybenutzer?>> findeBenutzer,
        Func<Guid, CancellationToken, Task<Keybenutzer?>> findeNachKeyId,
        Func<Guid, DateTimeOffset, int?, CancellationToken, Task> merkeNutzung, TimeProvider uhr, ILogger protokoll)
    {
        _findeBenutzer = findeBenutzer;
        _findeNachKeyId = findeNachKeyId;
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

        return new(AlsAngemeldeterBenutzer(gefunden), null, new Keynutzung(gefunden.KeyId, gefunden.ZuletztBenutztAm));
    }

    // Genau einmal je Aufruf mit gültigem Key, nach der Kopfauflösung und vor der Abweisung (ADR-0072 Frage 8, A00110): der Zeitpunkt wird auch bei einer
    // Abweisung vermerkt, die Person nur bei einem zugelassenen Aufruf (personId null lässt sie stehen). Höchstens eine Schreibung je Key und Minute.
    public async Task VermerkeNutzungAsync(Keynutzung nutzung, int? personId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var minute = SchneideAufMinuteAb(_uhr.GetUtcNow());
        var istDieseMinuteSchonVermerkt = nutzung.ZuletztBenutztAm is not null && nutzung.ZuletztBenutztAm >= minute;
        if (istDieseMinuteSchonVermerkt)
        {
            return;
        }

        await VermerkeMitFristAsync(nutzung.KeyId, minute, personId, ct);
    }

    // Für einen offenen Strom (ADR-0068): jedes Mal frisch aus der Datenbank, ohne Nutzungsvermerk, ohne Zwischenspeicher.
    public async Task<AngemeldeterBenutzer?> PruefeAsync(Guid keyId, CancellationToken ct)
    {
        var gefunden = await _findeNachKeyId(keyId, ct);
        if (gefunden is null)
        {
            return null;
        }

        var istWiderrufen = gefunden.IstWiderrufen;
        if (istWiderrufen)
        {
            return null;
        }

        return AlsAngemeldeterBenutzer(gefunden);
    }

    private static AngemeldeterBenutzer AlsAngemeldeterBenutzer(Keybenutzer key) =>
        new(key.Id, key.Anmeldename, key.Kuerzel, key.IstSuperadmin, "", key.MussPasswortAendern, key.PersonId, Zugangsart.Key, key.KeyId);

    private static DateTimeOffset SchneideAufMinuteAb(DateTimeOffset zeit) =>
        zeit.AddTicks(-(zeit.Ticks % TimeSpan.TicksPerMinute));

    private async Task VermerkeMitFristAsync(Guid keyId, DateTimeOffset minute, int? personId, CancellationToken ct)
    {
        using var vermerkfrist = new CancellationTokenSource(Vermerkfrist, _uhr);
        using var abbruch = CancellationTokenSource.CreateLinkedTokenSource(ct, vermerkfrist.Token);
        try
        {
            await _merkeNutzung(keyId, minute, personId, abbruch.Token);
        }
        catch (Exception fehler) when (IstFehlerDesVermerkens(fehler, vermerkfrist.IsCancellationRequested))
        {
            ct.ThrowIfCancellationRequested();
            var grund = GrundDesFehlers(fehler, vermerkfrist.IsCancellationRequested);
            _protokoll.Warning("key.nutzung-nicht-vermerkt keyId={KeyId} grund={Grund}", keyId, grund);
        }

        ct.ThrowIfCancellationRequested();
    }

    private static bool IstFehlerDesVermerkens(Exception fehler, bool fristAbgelaufen) =>
        fehler is Nutzungsvermerkfehler or TimeoutException || (fristAbgelaufen && fehler is OperationCanceledException);

    private static string GrundDesFehlers(Exception fehler, bool fristAbgelaufen)
    {
        var istZeitueberschreitung = fristAbgelaufen || fehler is TimeoutException;
        if (istZeitueberschreitung)
        {
            return "zeitueberschreitung";
        }

        return "datenbankfehler";
    }
}
