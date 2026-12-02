namespace KanbanE.BL.Aufgaben.Aendern;

internal sealed record Aufgabenschreibung(Schreibausgang Ausgang, Aenderungsmeldungen Meldungen)
{
    public static Aufgabenschreibung Ohne(Schreibausgang ausgang) => new(ausgang, new Aenderungsmeldungen([]));
}
