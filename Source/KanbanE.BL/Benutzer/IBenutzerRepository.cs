namespace KanbanE.BL.Benutzer;

public interface IBenutzerRepository
{
    Task<bool> IstSuperadminVorhandenAsync(CancellationToken ct);

    Task<Festlegeergebnis> LegeSuperadminMitSitzungAnAsync(Passworthash hash, NeueSitzung sitzung, CancellationToken ct);

    Task<GespeicherteSitzung?> LiesSitzungAsync(string idHash, CancellationToken ct);

    Task VermerkeZuletztGesehenAsync(string idHash, DateTimeOffset zeitpunkt, CancellationToken ct);
}
