using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Aufgaben.Aufgabenherkunft;

internal sealed record Herkunftsschreibung(Herkunftsausgang Ausgang, Aenderungsmeldungen Meldungen)
{
    public static Herkunftsschreibung Ohne(Herkunftsausgang ausgang) => new(ausgang, new Aenderungsmeldungen([]));
}
