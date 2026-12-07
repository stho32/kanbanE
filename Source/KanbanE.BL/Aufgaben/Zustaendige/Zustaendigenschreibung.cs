using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Aufgaben.Zustaendige;

internal sealed record Zustaendigenschreibung(Zustaendigenausgang Ausgang, int? PersonId, Aenderungsmeldungen Meldungen)
{
    public static Zustaendigenschreibung Ohne(Zustaendigenausgang ausgang, int? personId = null) =>
        new(ausgang, personId, new Aenderungsmeldungen([]));
}
