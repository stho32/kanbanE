namespace KanbanE.BL.Transkripterfassung;

// Stand der Vorgabe „Transkripte erfassen“ der Instanz; ohne Setzer und Zeitpunkt, solange niemand sie gesetzt hat (Anfangswert „an“).
public sealed record Transkriptvorgabestand(bool Erfassen, DateTimeOffset? GesetztAm, Transkriptsetzer? GesetztVon);

public sealed record Transkriptsetzer(int BenutzerId, string Kuerzel);
