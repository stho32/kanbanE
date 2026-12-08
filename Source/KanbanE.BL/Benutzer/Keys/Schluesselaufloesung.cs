namespace KanbanE.BL.Benutzer.Keys;

public sealed class Schluesselaufloesung
{
    public const string FalscheForm = "key.form";
    public const string UnbekannterKey = "key.unbekannt";
    public const string WiderrufenerKey = "key.widerrufen";
    private readonly Func<string, CancellationToken, Task<Keybenutzer?>> _findeBenutzer;

    public Schluesselaufloesung(ApiKeyRepository repository) : this(repository.FindeBenutzerZumKeyAsync)
    {
    }

    internal Schluesselaufloesung(Func<string, CancellationToken, Task<Keybenutzer?>> findeBenutzer)
    {
        _findeBenutzer = findeBenutzer;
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

        var benutzer = new AngemeldeterBenutzer(gefunden.Id, gefunden.Anmeldename, gefunden.Kuerzel, gefunden.IstSuperadmin,
            "", gefunden.MussPasswortAendern, gefunden.PersonId, Zugangsart.Key, gefunden.KeyId);
        return new(benutzer, null);
    }
}
