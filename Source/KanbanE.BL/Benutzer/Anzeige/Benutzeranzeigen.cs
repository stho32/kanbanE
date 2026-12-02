using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Benutzer.Anzeige;

public sealed class Benutzeranzeigen
{
    private readonly Dictionary<int, Benutzeranzeige> _anzeigeNachBenutzerId;

    internal Benutzeranzeigen(IEnumerable<(int BenutzerId, Benutzeranzeige Anzeige)> anzeigen, Lesemass lesemass)
    {
        _anzeigeNachBenutzerId = anzeigen.ToDictionary(eintrag => eintrag.BenutzerId, eintrag => eintrag.Anzeige);
        Lesemass = lesemass;
    }

    public Lesemass Lesemass { get; }

    public int Anzahl => _anzeigeNachBenutzerId.Count;

    public Benutzeranzeige this[int benutzerId] => _anzeigeNachBenutzerId[benutzerId];
}
