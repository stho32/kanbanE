using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Klassenvorgabe.Boardklassen;

namespace KanbanE.BL.Klassenvorgabe;

// Welche Identität ein Klassenschlüssel für die Boards einer Aufgabe hat: die wirksamen Klassen der Boards, die der Aufrufer an der Aufgabe sieht (ADR-0082 Entscheidung 3,
// Angriffsmatrix I0101 KL3, I0077 E1) — der eine Baustein, nie die Vorgabe oder die Zeilen eines Boards selbst. Ein Schlüssel, den nur ein nicht sichtbares Board führt, ist unbekannt.
internal sealed class KlassenwahlRepository
{
    // BIN2 faltet nicht („BUG“ ist nicht „bug“), aber SQL ignoriert Leerzeichen am Ende — deshalb fragt nur, was die Form eines
    // Schlüssels hat (Angriffsmatrix I0101 KL1).
    private const string LiesKlasseDerBoards = $"""
        WITH {WirksameKlassen.Baustein}
        SELECT TOP (1) w.KlasseId
          FROM Wirksam w
         WHERE w.Schluessel = @Schluessel
         ORDER BY w.Ordnung;
        """;

    public async Task<int?> KlasseFuerBoardsAsync(SqlTransaktion tx, string schluessel, IReadOnlyCollection<int> boards, CancellationToken ct)
    {
        var kannEinSchluesselSein = Klassenschluessel.Pruefe(schluessel) is null;
        if (!kannEinSchluesselSein)
        {
            return null;
        }

        Abfrageparameter[] parameter = [new("@Schluessel", schluessel), .. WirksameKlassen.Parameter(boards)];
        var klassen = await tx.LiesAsync(LiesKlasseDerBoards, parameter, leser => leser.GetInt32(0), ct);
        if (klassen.Count == 0)
        {
            return null;
        }

        return klassen[0];
    }
}
