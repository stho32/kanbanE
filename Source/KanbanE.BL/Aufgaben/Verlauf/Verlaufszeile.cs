namespace KanbanE.BL.Aufgaben.Verlauf;

// Eine gelesene Zeile des Verlaufs, wie sie die Datenbank liefert (Lesewert, nie ein Schreibwert): bei einem Spaltenwechsel ist die Art „aufgabe.bewegt“ (mit Von) oder „aufgabe.zugang“ (ohne Von);
// für „aufgabe.beschreibung“ und „aufgabe.commits“ steht nur die Länge bzw. die Zahl im Wert (V6), der Idempotenzschlüssel ist aus „aufgabe.angelegt“ schon entfernt.
// BoardIstSichtbar sagt, ob der Betrachter das Board der Zeile heute sieht (aktiv und mit Recht); SqlSicht ist die Einordnung, nach der die Abfrage selbst filtert — der Test hält sie gegen Verlaufssicht.
public sealed record Verlaufszeile(
    long Nr,
    DateTimeOffset Zeitpunkt,
    DateTimeOffset GeschriebenAm,
    bool Nachgetragen,
    int BenutzerId,
    int? PersonId,
    Verlaufsherkunft Herkunft,
    string Art,
    int? BoardId,
    bool BoardIstSichtbar,
    int? VonSpalteId,
    int? NachSpalteId,
    string? AlterWert,
    string? NeuerWert,
    Verlaufssichtart SqlSicht);
