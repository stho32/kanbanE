namespace KanbanE.BL.Boards;

internal sealed class Spaltenabbildung(IEnumerable<Spaltenpaar> paare)
{
    private readonly Dictionary<int, int> _neueIdJeVorlagenId =
        paare.ToDictionary(paar => paar.VorlagenId, paar => paar.NeueId);

    public int Anzahl => _neueIdJeVorlagenId.Count;

    public int this[int vorlagenId] => _neueIdJeVorlagenId[vorlagenId];
}

internal sealed record Spaltenpaar(int VorlagenId, int NeueId);

internal sealed record KopierteSpalten(Boardspalten Spalten, Spaltenabbildung Abbildung);
