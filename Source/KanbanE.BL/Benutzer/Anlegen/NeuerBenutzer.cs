namespace KanbanE.BL.Benutzer.Anlegen;

public sealed record NeuerBenutzer(Benutzerangaben Angaben, Passworthash Hash, int AngelegtVonBenutzerId, DateTimeOffset AngelegtAm);
