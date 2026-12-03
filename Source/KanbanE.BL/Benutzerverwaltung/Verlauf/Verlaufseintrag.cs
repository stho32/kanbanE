namespace KanbanE.BL.Benutzerverwaltung.Verlauf;

// Durch ist null, wenn kein Benutzer handelte (Notweg am Server); Kuerzel nur beim Kürzelwechsel.
public sealed record Verlaufseintrag(DateTimeOffset Zeitpunkt, string Art, Verlaufshandelnder? Durch, Verlaufszusatz Zusatz,
    Verlaufskuerzelwechsel? Kuerzel = null);
