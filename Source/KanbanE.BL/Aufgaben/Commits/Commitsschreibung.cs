using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Aufgaben.Commits;

internal sealed record Commitsschreibung(Commitsausgang Ausgang, int Neue, int Uebersprungen, Aenderungsmeldungen Meldungen)
{
    public static Commitsschreibung Ohne(Commitsausgang ausgang) => new(ausgang, 0, 0, new Aenderungsmeldungen([]));
}
