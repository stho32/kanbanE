namespace KanbanE.BL.Vorlieben;

public interface IVorliebenzugriff
{
    // Null, wenn der Benutzer noch keine Zeile hat. Legt beim Lesen nie eine Zeile an.
    Task<Anzeigevorlieben?> LiesAsync(int benutzerId, CancellationToken ct);

    // Legt die Zeile an oder ändert sie; liefert den Satz, der danach gilt. Wirft VorliebenUeberlastetException, wenn die Datenbank nicht antwortet.
    Task<Anzeigevorlieben> SetzeThemaAsync(int benutzerId, Thema thema, DateTimeOffset jetzt, CancellationToken ct);
}

public sealed class VorliebenUeberlastetException(Exception ursache) : Exception("Die Datenbank der Vorlieben antwortet nicht.", ursache);
