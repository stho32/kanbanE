using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Aufgaben.Aufgabensignale;

internal sealed record Signalschreibung(Signalausgang Ausgang, Aenderungsmeldungen Meldungen)
{
    public static Signalschreibung Ohne(Signalausgang ausgang) => new(ausgang, new Aenderungsmeldungen([]));
}
