using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.Benutzer.Anmelden;

namespace KanbanE.BL.Benutzer;

public interface IBenutzerRepository
{
    Task<bool> IstSuperadminVorhandenAsync(CancellationToken ct);

    Task<Festlegeergebnis> LegeSuperadminMitSitzungAnAsync(Passworthash hash, NeueSitzung sitzung, CancellationToken ct);

    Task<Anlegeausgang> LegeBenutzerMitPersonAnAsync(NeuerBenutzer neu, CancellationToken ct);

    Task<GespeicherteSitzung?> LiesSitzungAsync(string idHash, CancellationToken ct);

    Task VermerkeZuletztGesehenAsync(string idHash, DateTimeOffset zeitpunkt, CancellationToken ct);

    Task<Anmeldekandidat?> LiesAnmeldekandidatAsync(string anmeldename, CancellationToken ct);

    Task<bool> TauscheSitzungAsync(int benutzerId, Passworthash erwartet, NeueSitzung neu, string? alterIdHash, CancellationToken ct);

    Task<bool> LoescheSitzungAsync(string idHash, CancellationToken ct);

    Task<bool> ErsetzePasswortHashAsync(int benutzerId, Passworthash alt, Passworthash neu, CancellationToken ct);

    Task<int?> ErsetzeSuperadminPasswortAsync(Passworthash hash, string osBenutzer, DateTimeOffset jetzt, CancellationToken ct);
}
