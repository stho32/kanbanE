namespace KanbanE.BL.Benutzer.Neusetzen;

public interface IPasswortsetzRepository
{
    Task<Passwortziel?> LiesZielAsync(string kuerzel, CancellationToken ct);

    // Liefert die Zahl der beendeten Sitzungen oder null, wenn das Ziel kein gewöhnlicher Benutzer mehr ist (unter der Zeilensperre des UPDATE gelöscht).
    Task<int?> SetzePasswortUndBeendeSitzungenAsync(Passwortsetzung setzung, CancellationToken ct);
}
