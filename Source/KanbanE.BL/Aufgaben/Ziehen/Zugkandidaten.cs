using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Aufgaben.Zustaendige;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben.Ziehen;

// Der Vorfilter des Ziehens (B1618, ADR-0110 Festlegung 3): genau eine lock-freie Lesung nach der nächsten Karte der Spalte (kleinste Position über der zuletzt geprüften), die der
// Aufrufer halten kann. Übersprungen werden, in der Abfrage selbst, fremd und lebend reservierte Karten und unziehbare (20 Zuständige, zu denen der Aufrufer nicht gehört) — die
// Arbeit und die Haltezeit der Boardsperre hängen so nicht von deren Zahl ab (Angriffsmatrix G1, G4). Nur die Karten dieser Spalte dieses Boards (Platz): eine Karte auf einem anderen
// Board zählt mit ihrer Position hier (H3). „Lebend“ kommt aus der einen Sicht der Frist, „eigen“ vergleicht Benutzer und Kennung wie der Versuch (ordinal, BIN2-Spalte).
// Der Baustein liest nur: geschrieben wird allein über die Besitzer der Tabellen (ADR-0110 Festlegung 10).
internal sealed class Zugkandidaten
{
    private static readonly string LiesNaechsten = $$"""
        SELECT TOP (1) p.AufgabeId, p.Position
          FROM dbo.Platz p
         WHERE p.BoardId = @BoardId
           AND p.SpalteId = @SpalteId
           AND p.Position > @NachPosition
           AND NOT EXISTS
               (
                   SELECT 1
                     FROM dbo.AufgabeReservierung r
                    WHERE r.AufgabeId = p.AufgabeId
                      AND {{Reservierungssicht.Lebend}}
                      AND NOT (r.BenutzerId = @BenutzerId AND r.Instanz = @Instanz)
               )
           AND NOT
               (
                   (
                       SELECT COUNT(*)
                         FROM dbo.AufgabeZustaendige z
                        WHERE z.AufgabeId = p.AufgabeId
                   ) >= @HoechstZustaendige
                   AND NOT EXISTS
                       (
                           SELECT 1
                             FROM dbo.AufgabeZustaendige g
                            WHERE g.AufgabeId = p.AufgabeId
                              AND g.PersonId = @PersonId
                       )
               )
         ORDER BY p.Position;
        """;

    public async Task<Zugkandidat?> LiesNaechstenAsync(SqlTransaktion tx, int boardId, int spalteId, Reservierungshalter halter, int personId, DateTimeOffset jetzt,
        long nachPosition, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@SpalteId", spalteId), new("@NachPosition", nachPosition), new("@BenutzerId", halter.BenutzerId), new("@Instanz", halter.Instanz),
            new("@Jetzt", jetzt), new("@PersonId", personId), new("@HoechstZustaendige", ZustaendigeTransaktion.HoechstensZustaendige)
        ];
        var kandidaten = await tx.LiesAsync(LiesNaechsten, parameter, leser => new Zugkandidat(leser.GetGuid(0), leser.GetInt64(1)), ct);
        return kandidaten.SingleOrDefault();
    }
}

internal sealed record Zugkandidat(Guid AufgabeId, long Position);
