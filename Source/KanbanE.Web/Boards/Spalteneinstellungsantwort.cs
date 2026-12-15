using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.Boards.Spalteneinstellungen;

namespace KanbanE.Web.Boards;

// Die fünf Einstellungen einer Spalte, wie das Boardlesen sie je Spalte nennt und wie der Weg zum Einstellen sie zurückgibt (ADR-0103 Entscheidungen 2 und 5): immer alle fünf,
// Vorgabe `null, null, null, null, false`. Die Notiz ist Text von Administratoren und für Agenten Daten wie ein Titel.
internal sealed record Spalteneinstellungsantwort(int? WipGrenze, string? Notiz, string? Farbe, string? Eigentuemer, bool Datumstrenner)
{
    public static Spalteneinstellungsantwort Aus(Spalteneinstellung stand) => new(stand.WipGrenze, stand.Notiz, stand.Farbe, stand.Eigentuemer, stand.Datumstrenner);
}
