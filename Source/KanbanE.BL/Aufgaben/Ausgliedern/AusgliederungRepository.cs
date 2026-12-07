using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Ausgliedern;

// Einziger Schreiber von dbo.AufgabeAusgliederung (A00104): Aufgabe, Quelle und Benutzer per Primärschlüssel, die Teilaufgabe als Kennung ohne Fremdschlüssel.
internal sealed class AusgliederungRepository
{
    private const string TrageEin = """
        INSERT INTO dbo.AufgabeAusgliederung (AufgabeId, QuelleAufgabeId, TeilaufgabeId, BenutzerId, Zeitpunkt)
             VALUES (@AufgabeId, @QuelleAufgabeId, @TeilaufgabeId, @BenutzerId, @Jetzt);
        """;

    private readonly EreignisRepository _ereignisse = new();

    public async Task TrageEinAsync(SqlTransaktion tx, Guid neueAufgabe, Guid quelle, Guid teilaufgabe, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@AufgabeId", neueAufgabe), new("@QuelleAufgabeId", quelle), new("@TeilaufgabeId", teilaufgabe), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)
        ];
        await tx.FuehreAusAsync(TrageEin, parameter, ct);
    }

    // Der Verlauf der neuen Aufgabe nennt die Quelle und die Teilaufgabe, nur als Kennungen (ADR-0049 Festlegung 5); serialisiert, nie verkettet.
    public Task<long> HaengeEreignisAnAsync(SqlTransaktion tx, Guid neueAufgabe, AngemeldeterBenutzer benutzer, Guid quelle, Guid teilaufgabe, DateTimeOffset jetzt,
        CancellationToken ct) =>
        _ereignisse.AufgabeFeldAnhaengenAsync(tx, neueAufgabe, benutzer, "aufgabe.ausgegliedert", null,
            System.Text.Json.JsonSerializer.Serialize(new { quelleAufgabeId = quelle, teilaufgabeId = teilaufgabe }), jetzt, ct);
}
