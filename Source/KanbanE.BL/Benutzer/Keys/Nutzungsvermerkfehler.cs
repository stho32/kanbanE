namespace KanbanE.BL.Benutzer.Keys;

internal sealed class Nutzungsvermerkfehler(Exception ursache)
    : Exception("Die Nutzung konnte nicht gespeichert werden.", ursache);
