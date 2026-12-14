using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Aufgaben.Sammeln;

// Was aus einem Eintrag wird: der gelesene Stand und die Felder, die sich ändern (null = der Eintrag ändert nichts).
internal sealed record Eintragsentscheidung(Sammeleintrag Eintrag, GesperrterAufgabenstand Stand, Feldaenderungen? Aenderungen);

internal abstract record Sammelentscheidungsergebnis
{
    private Sammelentscheidungsergebnis() { }

    public sealed record Entschieden(IReadOnlyList<Eintragsentscheidung> Eintraege) : Sammelentscheidungsergebnis;
    public sealed record Abgewiesen(Sammelaenderungsergebnis Ergebnis) : Sammelentscheidungsergebnis;
}

// Die Auflösung eines Klassenschlüssels über die Boards einer Aufgabe: null heißt unbekannt (ADR-0049, wie am Einzelweg).
internal delegate Task<int?> Klassenaufloesung(string schluessel, int[] boards);
