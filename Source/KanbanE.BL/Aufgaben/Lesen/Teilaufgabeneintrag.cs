namespace KanbanE.BL.Aufgaben.Lesen;

// Eine Teilaufgabe mit eigenem Stand (R00051): die Kennung ist der Primärschlüssel, nie die Position.
public sealed record Teilaufgabeneintrag(Guid Id, string Text, bool Erledigt, int Version)
{
    public string Kennung => Id.ToString("D");
}
