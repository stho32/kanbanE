using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.Web.Aufgaben;

// Die eine Teilaufgabe, nie die Liste und nie die Aufgabe (Angriffsmatrix I0104 A7, B8).
internal sealed record Teilaufgabenantwort(string Id, string Text, bool Erledigt, int Version)
{
    public static Teilaufgabenantwort Aus(Teilaufgabeneintrag teilaufgabe) => new(teilaufgabe.Kennung, teilaufgabe.Text, teilaufgabe.Erledigt, teilaufgabe.Version);
}

// Die Antwort des Entfernens: die Entfernten in der Reihenfolge der Aufgabe, ohne Stelle und ohne Angaben aus der Historie.
internal sealed record Teilaufgabenentferntantwort(IReadOnlyList<Teilaufgabenantwort> Entfernt);

// Die Antwort des Wiederherstellens: alle genannten Teilaufgaben, auch die unveränderten, in der Reihenfolge der Aufgabe.
internal sealed record Teilaufgabenwiederhergestelltantwort(IReadOnlyList<Teilaufgabenantwort> Teilaufgaben);
