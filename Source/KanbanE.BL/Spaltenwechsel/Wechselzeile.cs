namespace KanbanE.BL.Spaltenwechsel;

// Eine Zeile der Tabelle dbo.Spaltenwechsel, so wie sie gelesen wird: nur Kennungen, noch ohne Namen (die lösen die Besitzer der Namen auf, ADR-0111).
internal sealed record Wechselzeile(long Nr, Guid AufgabeId, int? VonSpalteId, int NachSpalteId, DateTimeOffset Zeitpunkt, DateTimeOffset GeschriebenAm, bool Nachgetragen,
    int BenutzerId, int? PersonId);
