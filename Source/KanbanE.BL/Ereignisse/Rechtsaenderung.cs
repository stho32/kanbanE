namespace KanbanE.BL.Ereignisse;

// Ziel nur über das unveränderliche Kürzel, nie über Anmeldename oder Id; Stufen als Wort.
internal sealed record Rechtsaenderung(string Art, int BoardId, string Kuerzel, string? AlteStufe, string? NeueStufe, int BenutzerId,
    int? PersonId, DateTimeOffset Zeitpunkt);
