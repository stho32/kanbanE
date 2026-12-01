using Serilog;

namespace KanbanE.BL.Benutzer.Keys;

public sealed class ApiKeyAnlegen(ApiKeyRepository repository, IZufall zufall, TimeProvider uhr, ILogger protokoll)
{
    public async Task<Keyanlageergebnis> AnlegenAsync(AngemeldeterBenutzer aufrufer, string roherName, CancellationToken ct)
    {
        var name = Keyname.GueltigerWert(roherName);
        if (name is null)
        {
            return new(Keyanlegeausgang.Ungueltig);
        }

        var zufallsbytes = zufall.Bytes(Schluesselwert.ZufallInByte);
        var schluessel = Schluesselwert.StelleAus(zufallsbytes);
        var hash = Schluesselwert.HashVon(schluessel);
        var eintrag = new Keyeintrag(Guid.NewGuid(), name, uhr.GetUtcNow(), null);
        var ausgang = await repository.LegeAnAsync(aufrufer.Id, eintrag, hash, ct);
        var istAngelegt = ausgang == Keyanlegeausgang.Angelegt;
        if (!istAngelegt)
        {
            return new(ausgang);
        }

        protokoll.Information("key.angelegt keyId={KeyId}", eintrag.Id);
        return new(ausgang, eintrag, schluessel);
    }

    public Task<Keyliste> LiesEigeneAsync(AngemeldeterBenutzer aufrufer, CancellationToken ct) =>
        repository.LiesEigeneAsync(aufrufer.Id, ct);
}
