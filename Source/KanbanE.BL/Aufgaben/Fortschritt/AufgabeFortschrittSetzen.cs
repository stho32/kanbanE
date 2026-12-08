using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Fortschritt;

public sealed class AufgabeFortschrittSetzen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
{
    private readonly AufgabeFortschrittAendern _schreibung = new(verbindung, uhr, verteiler);

    public Task<Fortschrittsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung aufgabe,
        Fortschrittsanfrage anfrage, CancellationToken ct) => _schreibung.SetzeAsync(benutzer, aufgabe, anfrage, ct);
}
