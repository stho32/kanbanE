namespace KanbanE.BL.Boards;

internal sealed class Spaltenabbildung(IEnumerable<Spaltenpaar> paare)
{
    private readonly Dictionary<int, int> _neueIdJeVorlagenId =
        paare.ToDictionary(paar => paar.VorlagenId, paar => paar.NeueId);

    // Die Zuordnung als Folge der Paare, etwa für einen mengenorientierten Kopierschritt, der die neue Spalte in einer Anweisung auflöst.
    public IEnumerable<Spaltenpaar> Paare => _neueIdJeVorlagenId.Select(eintrag => new Spaltenpaar(eintrag.Key, eintrag.Value));

    public int Anzahl => _neueIdJeVorlagenId.Count;

    public int this[int vorlagenId] => _neueIdJeVorlagenId[vorlagenId];
}

internal sealed record Spaltenpaar(int VorlagenId, int NeueId);

internal sealed record KopierteSpalten(Boardspalten Spalten, Spaltenabbildung Abbildung);
