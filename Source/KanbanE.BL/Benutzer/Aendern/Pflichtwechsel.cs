namespace KanbanE.BL.Benutzer.Aendern;

// Ersetzt der Wechsel ein vom Superadmin vergebenes Passwort (Passwortpflicht, R00039)? Nur dann setzt er die Pflicht
// zurück und schreibt die Ereigniszeile `benutzer.passwort-ersetzt`; das gewöhnliche Ändern lässt die Spalte unberührt.
public sealed record Pflichtwechsel(bool ErsetztVergebenes, DateTimeOffset Zeitpunkt);
