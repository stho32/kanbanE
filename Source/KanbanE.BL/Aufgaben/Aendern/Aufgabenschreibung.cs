namespace KanbanE.BL.Aufgaben.Aendern;

internal sealed record Aufgabenschreibung(Schreibausgang Ausgang, Aenderungsmeldungen Meldungen, Feldaenderungen? Aenderungen)
{
    public static Aufgabenschreibung Ohne(Schreibausgang ausgang) => new(ausgang, new Aenderungsmeldungen([]), null);
}
