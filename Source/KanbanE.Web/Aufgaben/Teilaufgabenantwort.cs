using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.Web.Aufgaben;

// Die eine Teilaufgabe, nie die Liste und nie die Aufgabe (Angriffsmatrix I0104 A7, B8).
internal sealed record Teilaufgabenantwort(string Id, string Text, bool Erledigt, int Version)
{
    public static Teilaufgabenantwort Aus(Teilaufgabeneintrag teilaufgabe) => new(teilaufgabe.Kennung, teilaufgabe.Text, teilaufgabe.Erledigt, teilaufgabe.Version);
}
