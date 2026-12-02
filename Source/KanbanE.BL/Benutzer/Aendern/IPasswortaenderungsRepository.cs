namespace KanbanE.BL.Benutzer.Aendern;

public interface IPasswortaenderungsRepository
{
    Task<Passworthash?> LiesPasswortHashAsync(int benutzerId, CancellationToken ct);

    Task<int?> AendereHashUndBeendeAndereSitzungenAsync(int benutzerId, Passworthash alt, Passworthash neu, string aktuellerIdHash,
        Pflichtwechsel pflichtwechsel, CancellationToken ct);
}
