namespace KanbanE.BL.Aufgaben.Aendern;

// Haken für Proben zwischen Prüfen und Handeln: nach dem Sperren der Aufgabe und bei der Frage nach einer Klasse (Angriffsmatrix I0101 P2, KL3).
internal sealed record Aenderungshaken(Func<CancellationToken, Task>? NachDemSperren, Action<IReadOnlyCollection<int>>? BeiKlassenfrage)
{
    public static Aenderungshaken Keine { get; } = new(null, null);
}
