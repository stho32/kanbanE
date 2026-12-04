using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

internal sealed record Teilaufgabenschreibung(Teilaufgabenausgang Ausgang, Teilaufgabeneintrag? Teilaufgabe, Aenderungsmeldungen Meldungen)
{
    public static Teilaufgabenschreibung Ohne(Teilaufgabenausgang ausgang) => new(ausgang, null, new Aenderungsmeldungen([]));

    public static Teilaufgabenschreibung Mit(Teilaufgabenausgang ausgang, Teilaufgabeneintrag teilaufgabe) =>
        new(ausgang, teilaufgabe, new Aenderungsmeldungen([]));
}
