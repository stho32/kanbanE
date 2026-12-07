namespace KanbanE.BL.Anwendungsregister.Remotes;

// Eine Zuordnung in Leseform: das Kürzel des Remotes, der Pfad und die zusammengesetzte Adresse (nie gespeichert), ob von hier geklont wird.
public sealed record Zuordnung(string Remote, string Pfad, string Adresse, bool KlonenVon);

public sealed record Zuordnungsergebnis(Anwendungsansicht? Anwendung, string? Fehlercode);

internal enum Zuordnungsausgang { Erfolg, AnwendungUnbekannt, RemoteUnbekannt, RemoteGeaendert }

internal sealed record Zuordnungsstand(Zuordnungsausgang Ausgang, Anwendungsansicht? Anwendung);
