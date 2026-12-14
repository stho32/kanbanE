using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Aufgaben.Sammeln;

// Haken für Proben zwischen Prüfen und Handeln und im Schreiben (Angriffsmatrix I0036 G3, G7, B9): nach dem Sperren aller Scheiben, nach jedem Schreibblock
// (1 Stände, 2 Labels, 3 Beschreibungen, 4 Historie) und bei der Frage nach einer Klasse.
internal sealed record Sammelhaken(Func<CancellationToken, Task>? NachDemSperren, Func<int, CancellationToken, Task>? NachSchreibblock,
    Action<IReadOnlyCollection<int>>? BeiKlassenfrage)
{
    public static Sammelhaken Keine { get; } = new(null, null, null);

    public Aenderungshaken AlsAenderungshaken() => new(NachDemSperren, BeiKlassenfrage);
}
