using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Klassenvorgabe;

// Welche Identität ein Klassenschlüssel für die Boards einer Aufgabe hat. Heute gilt für jedes Board die Vorgabe der Instanz,
// ab I0077 die Klassen des Boards; die Boards kommen schon jetzt aus der Menge, die der Aufrufer sieht (Angriffsmatrix I0101 KL3).
internal sealed class KlassenwahlRepository
{
    // BIN2 faltet nicht („BUG“ ist nicht „bug“), aber SQL ignoriert Leerzeichen am Ende — deshalb fragt nur, was die Form eines
    // Schlüssels hat (Angriffsmatrix I0101 KL1).
    private const string LiesKlasseDerVorgabe = """
        SELECT k.Id
          FROM dbo.Klasse         k
          JOIN dbo.Klassenvorgabe v ON v.KlasseId = k.Id
         WHERE k.Schluessel = @Schluessel;
        """;

    public async Task<int?> KlasseFuerBoardsAsync(SqlTransaktion tx, string schluessel, IReadOnlyCollection<int> boards, CancellationToken ct)
    {
        var kannEinSchluesselSein = Klassenschluessel.Pruefe(schluessel) is null;
        if (!kannEinSchluesselSein)
        {
            return null;
        }

        var klassen = await tx.LiesAsync(LiesKlasseDerVorgabe, [new("@Schluessel", schluessel)], leser => leser.GetInt32(0), ct);
        if (klassen.Count == 0)
        {
            return null;
        }

        return klassen[0];
    }
}
