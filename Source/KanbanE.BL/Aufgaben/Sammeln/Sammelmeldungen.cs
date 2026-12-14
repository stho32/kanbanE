namespace KanbanE.BL.Aufgaben.Sammeln;

// Eine Meldung je betroffenem Board statt einer je Aufgabe (ADR-0098 Entscheidung 6, Muster „Weckruf, dann nachlesen“): das Board und die Zahl seiner geänderten
// Aufgaben, keine Kennung. Ein Board, das keine geänderte Aufgabe trägt, bekommt keine; die Folge ist die der Boardnummern.
internal static class Sammelmeldungen
{
    public static IReadOnlyList<(int BoardId, int Zahl)> JeBoard(IEnumerable<Guid> geaenderte, IReadOnlyDictionary<Guid, List<int>> boardsJeAufgabe)
    {
        var zahlen = new SortedDictionary<int, int>();
        foreach (var aufgabe in geaenderte)
        {
            foreach (var board in boardsJeAufgabe.GetValueOrDefault(aufgabe) ?? [])
            {
                zahlen[board] = zahlen.GetValueOrDefault(board) + 1;
            }
        }

        return zahlen.Select(eintrag => (eintrag.Key, eintrag.Value)).ToList();
    }
}
