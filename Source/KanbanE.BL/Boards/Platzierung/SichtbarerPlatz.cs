namespace KanbanE.BL.Boards.Platzierung;

// Bearbeitbar: der Benutzer hat auf diesem Board mindestens die Stufe Bearbeiten; Administrierbar: die Stufe Administrator (ADR-0080 Festlegung 4).
// Beides aus derselben Abfrage der sichtbaren, aktiven Plätze der Aufgabe.
public sealed record SichtbarerPlatz(int BoardId, string Slug, string Boardtitel, int SpalteId, string Spaltenname, bool Bearbeitbar,
    bool Administrierbar);
