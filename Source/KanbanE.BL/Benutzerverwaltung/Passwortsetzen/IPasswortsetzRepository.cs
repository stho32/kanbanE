namespace KanbanE.BL.Benutzerverwaltung.Passwortsetzen;

public interface IPasswortsetzRepository
{
    Task<Passwortziel?> LiesZielAsync(string kuerzel, CancellationToken ct);

    // Liefert die Zahl der beendeten Sitzungen oder null, wenn das Ziel kein gewöhnlicher Benutzer mehr ist.
    Task<int?> SetzePasswortUndBeendeSitzungenAsync(Passwortsetzung setzung, CancellationToken ct);
}
