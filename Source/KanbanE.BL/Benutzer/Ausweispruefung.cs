using KanbanE.BL.Benutzer.Keys;

namespace KanbanE.BL.Benutzer;

// Beantwortet für einen offenen Strom, ob der Ausweis des Halters noch gilt: Sitzung und Key an einem Ort, ohne Vermerk, ohne Zwischenspeicher (ADR-0068).
public sealed class Ausweispruefung
{
    public const string SitzungVerloren = "sitzung";
    public const string KeyVerloren = "key";
    private readonly Func<string, CancellationToken, Task<AngemeldeterBenutzer?>> _pruefeSitzung;
    private readonly Func<Guid, CancellationToken, Task<AngemeldeterBenutzer?>> _pruefeKey;

    public Ausweispruefung(Sitzung sitzung, Schluesselaufloesung keys)
        : this(sitzung.PruefeOhneVermerkAsync, keys.PruefeAsync)
    {
    }

    internal Ausweispruefung(Func<string, CancellationToken, Task<AngemeldeterBenutzer?>> pruefeSitzung,
        Func<Guid, CancellationToken, Task<AngemeldeterBenutzer?>> pruefeKey)
    {
        _pruefeSitzung = pruefeSitzung;
        _pruefeKey = pruefeKey;
    }

    public async Task<Ausweisstand> PruefeOhneVermerkAsync(AngemeldeterBenutzer benutzer, CancellationToken ct)
    {
        switch (benutzer.Zugang)
        {
            case Zugangsart.Sitzung:
                var frischeSitzung = await _pruefeSitzung(benutzer.IdHash, ct);
                return Entscheide(benutzer, frischeSitzung, SitzungVerloren);
            case Zugangsart.Key:
                return await PruefeKeyAsync(benutzer, ct);
            default:
                throw new ArgumentOutOfRangeException(nameof(benutzer), benutzer.Zugang, "Unbekannter Zugang: der Strom endet.");
        }
    }

    private async Task<Ausweisstand> PruefeKeyAsync(AngemeldeterBenutzer benutzer, CancellationToken ct)
    {
        var hatKeyId = benutzer.KeyId is not null;
        if (!hatKeyId)
        {
            return new Ausweisstand(null, KeyVerloren);
        }

        var frischerKey = await _pruefeKey(benutzer.KeyId!.Value, ct);
        return Entscheide(benutzer, frischerKey, KeyVerloren);
    }

    // Gleichheit von Id und KeyId: ein anderer Benutzer oder ein anderer Key hinter derselben Kennung rettet den Strom nicht.
    private static Ausweisstand Entscheide(AngemeldeterBenutzer beimOeffnen, AngemeldeterBenutzer? frisch, string verlustgrund)
    {
        if (frisch is null)
        {
            return new Ausweisstand(null, verlustgrund);
        }

        var istDerselbeAusweis = frisch.Id == beimOeffnen.Id && frisch.KeyId == beimOeffnen.KeyId;
        if (!istDerselbeAusweis)
        {
            return new Ausweisstand(null, verlustgrund);
        }

        return new Ausweisstand(frisch, null);
    }
}
