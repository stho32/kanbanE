using KanbanE.BL.Benutzer.Neusetzen;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung;

// Führt den Haken einmal zwischen dem Lesen des Ziels und dem Schreiben aus (Prüfen-dann-Handeln deterministisch proben).
internal sealed class PasswortsetzRepositoryMitHaken(IPasswortsetzRepository echtes, Func<Task> zwischenLesenUndSchreiben) : IPasswortsetzRepository
{
    public bool Gelaufen { get; private set; }

    public Task<Passwortziel?> LiesZielAsync(string kuerzel, CancellationToken ct) => echtes.LiesZielAsync(kuerzel, ct);

    public async Task<int?> SetzePasswortUndBeendeSitzungenAsync(Passwortsetzung setzung, CancellationToken ct)
    {
        if (!Gelaufen)
        {
            Gelaufen = true;
            await zwischenLesenUndSchreiben();
        }

        return await echtes.SetzePasswortUndBeendeSitzungenAsync(setzung, ct);
    }
}
