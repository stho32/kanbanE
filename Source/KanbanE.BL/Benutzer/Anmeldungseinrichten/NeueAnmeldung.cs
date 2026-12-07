namespace KanbanE.BL.Benutzer.Anmeldungseinrichten;

// Die Anmeldung einer bestehenden Person: PersonId, Anmeldename, Hash des Erstpassworts, der Superadmin, der sie einrichtet, und der Zeitpunkt.
public sealed record NeueAnmeldung(int PersonId, string Anmeldename, Passworthash Hash, int EingerichtetVonBenutzerId, DateTimeOffset EingerichtetAm);
