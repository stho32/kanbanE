namespace KanbanE.BL.Aufgaben.Reservierung;

// Die zweite Ausdrucksform der Frist für Mengen (Lesen, Versuch, später der Filter reserviert=ja|nein): lebend ist, was nach jetzt minus 24 Stunden begann.
// @Jetzt kommt immer aus dem TimeProvider, nie aus der Uhr der Datenbank (ADR-0099 Festlegung 2); der Äquivalenztest hält diese Form und Reservierungsfrist.Gilt zusammen.
internal static class Reservierungssicht
{
    public static readonly string Lebend = $"r.Beginn > DATEADD(HOUR, -{Reservierungsfrist.Stunden}, @Jetzt)";

    public static readonly string GeloeschteLebend = $"deleted.Beginn > DATEADD(HOUR, -{Reservierungsfrist.Stunden}, @Jetzt)";
}
