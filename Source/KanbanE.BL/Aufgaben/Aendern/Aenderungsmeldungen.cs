using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Aendern;

// Je nicht gelöschtem Board der Aufgabe eine Meldung, gesendet erst nach dem Commit.
internal sealed class Aenderungsmeldungen
{
    private readonly GeschriebenesEreignis[] _meldungen;

    public Aenderungsmeldungen(IEnumerable<GeschriebenesEreignis> meldungen)
    {
        _meldungen = meldungen.ToArray();
    }

    public int Meldungsanzahl => _meldungen.Length;

    public IEnumerator<GeschriebenesEreignis> GetEnumerator() => ((IEnumerable<GeschriebenesEreignis>)_meldungen).GetEnumerator();
}
