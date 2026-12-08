using Serilog;

namespace KanbanE.BL.Benutzer.Keys;

public sealed class ApiKeyWiderrufen(ApiKeyRepository repository, TimeProvider uhr, ILogger protokoll)
{
    private const int LaengeEinerKennung = 36;

    public async Task<Keywiderrufausgang> AusfuehrenAsync(AngemeldeterBenutzer aufrufer, string kennung, CancellationToken ct)
    {
        var keyId = LiesKennung(kennung);
        if (keyId is null)
        {
            return Keywiderrufausgang.Unbekannt;
        }

        var ausgang = await repository.WiderrufeEinenAsync(aufrufer.Id, keyId.Value, uhr.GetUtcNow(), ct);
        return Beantworte(ausgang, keyId.Value);
    }

    private static Guid? LiesKennung(string kennung)
    {
        var hatKanonischeLaenge = kennung.Length == LaengeEinerKennung;
        var istKennung = Guid.TryParseExact(kennung, "D", out var keyId);
        if (!hatKanonischeLaenge || !istKennung)
        {
            return null;
        }

        return keyId;
    }

    private Keywiderrufausgang Beantworte(Widerrufsversuch ausgang, Guid keyId)
    {
        switch (ausgang)
        {
            case Widerrufsversuch.Widerrufen:
                protokoll.Information("key.widerrufen keyId={KeyId}", keyId);
                return Keywiderrufausgang.Widerrufen;
            case Widerrufsversuch.SchonWiderrufen:
                return Keywiderrufausgang.Widerrufen;
            case Widerrufsversuch.Unbekannt:
                return Keywiderrufausgang.Unbekannt;
            default:
                throw new InvalidOperationException("Inkonsistentes Ergebnis des Key-Widerrufs.");
        }
    }
}
