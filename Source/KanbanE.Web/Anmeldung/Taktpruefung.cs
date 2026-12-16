using KanbanE.BL.Benutzer;
using KanbanE.BL.Flut;

namespace KanbanE.Web.Anmeldung;

// Die einzige Stelle des Hosts, die die Taktgrenze ruft (ADR-0115 Festlegung 3, Architekturtest): je Anfrage mit gültigem Key genau eine Prüfung, Schlüssel ist die Kennung des
// aufgelösten Keys, nie der Text des Kopfes. Sitzungen und anonyme Wege zählen nicht (PO #47 (1)); der Superadmin hat keine Ausnahme.
internal sealed class Taktpruefung(Taktgrenze<Guid> grenze)
{
    public bool WeistAb(AngemeldeterBenutzer benutzer)
    {
        var kommtMitKey = benutzer.Zugang == Zugangsart.Key && benutzer.KeyId is not null;
        return kommtMitKey && !grenze.Pruefe(benutzer.KeyId!.Value);
    }
}
