using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Klassenvorgabe.Boardklassen;

namespace KanbanE.BL.Klassenvorgabe;

// Welche Identität ein Klassenschlüssel für die Boards einer Aufgabe hat: die wirksamen Klassen der Boards, die der Aufrufer an der Aufgabe sieht (ADR-0082 Entscheidung 3,
// Angriffsmatrix I0101 KL3, I0077 E1) — der eine Baustein, nie die Vorgabe oder die Zeilen eines Boards selbst. Ein Schlüssel, den nur ein nicht sichtbares Board führt, ist unbekannt.
internal sealed record Klassentreffer(string Schluessel, int KlasseId, string Bezeichnung, string Farbe);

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

    // Die Klassen der Schnelleingabe und der Felder beim Anlegen (I0095): die wirksamen Klassen genau des Anlageboards, die genannten Schlüssel in einer Abfrage, binär verglichen.
    private const string LiesKlassenDesBoards = $"""
        WITH {WirksameKlassen.Baustein}
        SELECT w.Schluessel, w.KlasseId, w.Bezeichnung, w.Farbe
          FROM Wirksam                                          w
          JOIN OPENJSON(@Schluessel) WITH (Schluessel VARCHAR(24) '$') j ON w.Schluessel COLLATE Latin1_General_100_BIN2 = j.Schluessel COLLATE Latin1_General_100_BIN2
                                                                        AND DATALENGTH(w.Schluessel) = DATALENGTH(j.Schluessel);
        """;

    public async Task<IReadOnlyList<Klassentreffer>> SchlageNachAsync(SqlTransaktion tx, IReadOnlyList<string> schluessel, int boardId, CancellationToken ct)
    {
        var formen = schluessel.Where(wert => Klassenschluessel.Pruefe(wert) is null).Distinct(StringComparer.Ordinal).ToList();
        var hatKandidaten = formen.Count > 0;
        if (!hatKandidaten)
        {
            return [];
        }

        Abfrageparameter[] parameter = [new("@Schluessel", System.Text.Json.JsonSerializer.Serialize(formen)), .. WirksameKlassen.Parameter([boardId])];
        return await tx.LiesAsync(LiesKlassenDesBoards, parameter,
            leser => new Klassentreffer(leser.GetString(0), leser.GetInt32(1), leser.GetString(2), leser.GetString(3)), ct);
    }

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
