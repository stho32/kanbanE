using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Aufgaben.Sammeln;

// Haken für Proben zwischen Prüfen und Handeln und im Schreiben (Angriffsmatrix I0036 G3, G7, B9): nach dem Sperren aller Scheiben, nach jedem Schreibblock
// (1 Stände, 2 Labels, 3 Beschreibungen, 4 Historie) und bei der Frage nach einer Klasse.
internal sealed record Sammelhaken(Func<CancellationToken, Task>? NachDemSperren, Func<int, CancellationToken, Task>? NachSchreibblock,
    Action<IReadOnlyCollection<int>>? BeiKlassenfrage)
{
    public static Sammelhaken Keine { get; } = new(null, null, null);

    // Haken des Anlegens (Angriffsmatrix I0096 B10, F3, I2): nach der Tür (zwischen Recht und Transaktion), nach der Reservierung der Nummern und vor dem Commit.
    public Func<CancellationToken, Task>? NachDerTuer { get; init; }

    public Func<CancellationToken, Task>? NachDerReservierung { get; init; }

    public Func<CancellationToken, Task>? VorDemCommit { get; init; }

    public Aenderungshaken AlsAenderungshaken() => new(NachDemSperren, BeiKlassenfrage);
}
