using KanbanE.BL.Benutzerverwaltung;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.Tests.Benutzerverwaltung;

internal sealed class ZaehlenderVerwaisteBoardsLeser(params (int BenutzerId, VerwaistesBoard Board)[] zuordnungen) : IVerwaisteBoardsLeser
{
    public List<IReadOnlyCollection<int>> Aufrufe { get; } = [];

    public Task<VerwaisteBoardsJeBenutzer> LiesAsync(IReadOnlyCollection<int> geloeschteBenutzerIds, CancellationToken ct)
    {
        Aufrufe.Add(geloeschteBenutzerIds.ToArray());
        return Task.FromResult(new VerwaisteBoardsJeBenutzer(zuordnungen, new Lesezaehlung(1, zuordnungen.Length)));
    }
}
