using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.Benutzer.Anmelden;

namespace KanbanE.BL.Tests.Benutzer;

internal sealed class TestBenutzerRepository : IBenutzerRepository
{
    public bool SuperadminIstVorhanden { get; set; }

    public int AnzahlZustandsabfragen { get; private set; }

    public int AnzahlAnlegeversuche { get; private set; }

    public Festlegeergebnis AntwortBeimAnlegen { get; set; } = Festlegeergebnis.Festgelegt;

    public Task<bool> IstSuperadminVorhandenAsync(CancellationToken ct)
    {
        AnzahlZustandsabfragen++;
        return Task.FromResult(SuperadminIstVorhanden);
    }

    public Task<Festlegeergebnis> LegeSuperadminMitSitzungAnAsync(Passworthash hash, NeueSitzung sitzung, CancellationToken ct)
    {
        AnzahlAnlegeversuche++;
        return Task.FromResult(AntwortBeimAnlegen);
    }

    public Task<Anlegeausgang> LegeBenutzerMitPersonAnAsync(NeuerBenutzer neu, CancellationToken ct)
    {
        throw new NotSupportedException("Die Einrichtung legt keinen Benutzer an.");
    }

    public Task<GespeicherteSitzung?> LiesSitzungAsync(string idHash, CancellationToken ct)
    {
        throw new NotSupportedException("Die Einrichtung liest keine Sitzung.");
    }

    public Task VermerkeZuletztGesehenAsync(string idHash, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        throw new NotSupportedException("Die Einrichtung vermerkt keine Sitzung.");
    }

    public Task<Anmeldekandidat?> LiesAnmeldekandidatAsync(string anmeldename, CancellationToken ct)
    {
        throw new NotSupportedException("Die Einrichtung liest keinen Anmeldekandidaten.");
    }

    public Task<bool> TauscheSitzungAsync(int benutzerId, Passworthash erwartet, NeueSitzung neu, string? alterIdHash, CancellationToken ct)
    {
        throw new NotSupportedException("Die Einrichtung tauscht keine Sitzung.");
    }

    public Task<bool> LoescheSitzungAsync(string idHash, CancellationToken ct)
    {
        throw new NotSupportedException("Die Einrichtung löscht keine Sitzung.");
    }

    public Task<bool> ErsetzePasswortHashAsync(int benutzerId, Passworthash alt, Passworthash neu, CancellationToken ct)
    {
        throw new NotSupportedException("Die Einrichtung ersetzt keinen Hash.");
    }

    public Task<int?> ErsetzeSuperadminPasswortAsync(Passworthash hash, string osBenutzer, DateTimeOffset jetzt, CancellationToken ct) =>
        throw new NotSupportedException("Die Einrichtung ersetzt kein Superadmin-Passwort.");
}
