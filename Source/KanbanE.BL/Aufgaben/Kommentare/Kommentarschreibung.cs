using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Aufgaben.Kommentare;

internal sealed record Kommentarschreibung(Schreibausgang Ausgang, Kommentar? Kommentar, Aenderungsmeldungen Meldungen)
{
    public static Kommentarschreibung Ohne(Schreibausgang ausgang) => new(ausgang, null, new Aenderungsmeldungen([]));
}
