using KanbanE.BL.Boards.Rechte.Verwaltung;

namespace KanbanE.BL.Benutzerverwaltung.Anmeldungen;

// Die Angaben zur Anmeldedaten einer Person, die nur der Superadmin mit Sitzung sieht (R00093): Zustand als Code aus `Benutzerzustand`.
// `VerwaisteBoards` gibt es nur bei Gelöschten (R00095): die Boards, die das Löschen verwaist hat und die noch keinen Administrator haben, auch leer; sonst null.
public sealed record Anmeldedaten(string Anmeldename, string Zustand, DateTimeOffset AngelegtAm, bool IstSuperadmin, VerwaisteBoards? VerwaisteBoards = null);
