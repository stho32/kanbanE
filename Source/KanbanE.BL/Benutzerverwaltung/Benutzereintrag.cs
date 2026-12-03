using KanbanE.BL.Boards.Rechte.Verwaltung;

namespace KanbanE.BL.Benutzerverwaltung;

// Löschzeit und verwaiste Boards gibt es nur bei Gelöschten (R00037). Den Superadmin erkennt die Oberfläche am Feld, nie am Kürzel (R00052).
public sealed record Benutzereintrag(string Kuerzel, string Name, string Anmeldename, string Zustand, DateTimeOffset AngelegtAm, bool IstSuperadmin,
    DateTimeOffset? GeloeschtAm = null, VerwaisteBoards? VerwaisteBoards = null);
