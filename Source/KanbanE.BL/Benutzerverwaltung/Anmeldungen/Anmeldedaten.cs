namespace KanbanE.BL.Benutzerverwaltung.Anmeldungen;

// Die Angaben zur Anmeldedaten einer Person, die nur der Superadmin mit Sitzung sieht (R00093): Zustand als Code aus `Benutzerzustand`.
public sealed record Anmeldedaten(string Anmeldename, string Zustand, DateTimeOffset AngelegtAm, bool IstSuperadmin);
