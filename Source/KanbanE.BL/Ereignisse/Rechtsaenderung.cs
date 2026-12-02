namespace KanbanE.BL.Ereignisse;

// Das Ziel steht als Benutzer-Id (der Primärschlüssel), nie als Kürzel oder Anmeldename: das Ereignis ist unveränderlich,
// Kürzel und Name werden erst beim Lesen aufgelöst. Stufen als Wort.
internal sealed record Rechtsaenderung(string Art, int BoardId, int ZielBenutzerId, string? AlteStufe, string? NeueStufe, int BenutzerId,
    int? PersonId, DateTimeOffset Zeitpunkt);
