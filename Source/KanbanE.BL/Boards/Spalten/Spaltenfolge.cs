namespace KanbanE.BL.Boards.Spalten;

// Die Reihenfolge der aktiven Spalten eines Boards als Ids; Position ist immer der Rang 1…n in dieser Folge.
internal sealed record Spaltenfolge(IReadOnlyList<int> Ids)
{
    public int Anzahl => Ids.Count;

    // Der Index zählt die Spalten ohne die bewegte, beginnend bei 0; ein größerer Index heißt „ans Ende“ (kein Überlauf).
    public Spaltenfolge Setze(int id, int index)
    {
        var uebrige = Ids.Where(vorhanden => vorhanden != id).ToList();
        var ziel = Math.Min(index, uebrige.Count);
        uebrige.Insert(ziel, id);
        return new Spaltenfolge(uebrige);
    }

    public Spaltenfolge Ohne(int id) => new(Ids.Where(vorhanden => vorhanden != id).ToList());

    public int Index(int id)
    {
        for (var stelle = 0; stelle < Ids.Count; stelle++)
        {
            if (Ids[stelle] == id)
            {
                return stelle;
            }
        }

        return -1;
    }

    public bool IstGleich(Spaltenfolge andere) => Ids.SequenceEqual(andere.Ids);
}
