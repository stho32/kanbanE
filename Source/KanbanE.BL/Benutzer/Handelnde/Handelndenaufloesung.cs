using KanbanE.BL.Personen;

namespace KanbanE.BL.Benutzer.Handelnde;

// Löst den Kopf X-KanbanE-Wer zur handelnden Person auf (A00120). Jeder Aufruf fragt frisch: Stilllegen, Zurückholen und Umbenennen wirken sofort.
public sealed class Handelndenaufloesung
{
    private readonly Func<string, CancellationToken, Task<PersonZuKuerzel?>> _liesPerson;
    private readonly Func<string, CancellationToken, Task<bool>> _istAbgeloest;

    public Handelndenaufloesung(PersonenkuerzelRepository personen)
        : this(personen.LiesPersonZuKuerzelAsync, personen.IstKuerzelAbgeloestAsync)
    {
    }

    internal Handelndenaufloesung(Func<string, CancellationToken, Task<PersonZuKuerzel?>> liesPerson,
        Func<string, CancellationToken, Task<bool>> istAbgeloest)
    {
        _liesPerson = liesPerson;
        _istAbgeloest = istAbgeloest;
    }

    public async Task<Handelndenergebnis> AufloesenAsync(AngemeldeterBenutzer key, IReadOnlyList<string> kopfwerte, CancellationToken ct)
    {
        var form = Kopfpruefung.Pruefe(kopfwerte);
        if (form.Art == Kopfart.Ungueltig)
        {
            return Handelndenergebnis.Abgewiesen(Wercodes.Ungueltig);
        }

        var handeltOhneKopf = form.Art == Kopfart.KeinKopf;
        if (handeltOhneKopf)
        {
            return Handelndenergebnis.Eigene;
        }

        var nenntDieEigenePerson = form.Kuerzel == key.Kuerzel;
        if (nenntDieEigenePerson)
        {
            return Handelndenergebnis.Eigene;
        }

        return await LoeseFremdesKuerzelAufAsync(form.Kuerzel!, ct);
    }

    public async Task<PersonZuKuerzel?> LiesEigenePersonAsync(AngemeldeterBenutzer key, CancellationToken ct) =>
        await _liesPerson(key.Kuerzel, ct);

    private async Task<Handelndenergebnis> LoeseFremdesKuerzelAufAsync(string kuerzel, CancellationToken ct)
    {
        var person = await _liesPerson(kuerzel, ct);
        if (person is null)
        {
            return await UnbekanntOderUmbenanntAsync(kuerzel, ct);
        }

        var istMensch = person.Art != Personenart.Agent;
        if (istMensch)
        {
            return Handelndenergebnis.Abgewiesen(Wercodes.KeineVertretung);
        }

        var istStillgelegt = person.StillgelegtAm is not null;
        if (istStillgelegt)
        {
            return Handelndenergebnis.Abgewiesen(Wercodes.Stillgelegt);
        }

        return Handelndenergebnis.Als(new Handelnder(person.Id, person.Kuerzel, person.Name, person.Art));
    }

    private async Task<Handelndenergebnis> UnbekanntOderUmbenanntAsync(string kuerzel, CancellationToken ct)
    {
        var warEinmalVergeben = await _istAbgeloest(kuerzel, ct);
        if (warEinmalVergeben)
        {
            return Handelndenergebnis.Abgewiesen(Wercodes.Umbenannt);
        }

        return Handelndenergebnis.Abgewiesen(Wercodes.Unbekannt);
    }
}
