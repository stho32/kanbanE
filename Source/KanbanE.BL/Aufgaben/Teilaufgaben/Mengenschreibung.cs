using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Das Ergebnis einer Transaktion über mehrere Teilaufgaben: die betroffenen Teilaufgaben in der Reihenfolge der Aufgabe und höchstens eine Meldung je Board.
internal sealed record Mengenschreibung(Teilaufgabenausgang Ausgang, IReadOnlyList<Teilaufgabeneintrag> Teilaufgaben, Aenderungsmeldungen Meldungen, int Geschriebene = 0)
{
    public static Mengenschreibung Ohne(Teilaufgabenausgang ausgang) => new(ausgang, [], new Aenderungsmeldungen([]));

    public static Mengenschreibung Mit(Teilaufgabenausgang ausgang, IReadOnlyList<Teilaufgabeneintrag> teilaufgaben) =>
        new(ausgang, teilaufgaben, new Aenderungsmeldungen([]));
}
