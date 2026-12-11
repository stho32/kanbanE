namespace KanbanE.BL.Benutzer.Keys;

// Der Stand der Nutzung beim Auflösen: daran entscheidet der Vermerk ohne weitere Abfrage, ob diese Minute schon geschrieben ist.
public sealed record Keynutzung(Guid KeyId, DateTimeOffset? ZuletztBenutztAm);
