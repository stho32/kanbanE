using System.Text.Json;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Ereignisse;

internal sealed class EreignisRepository
{
    private const string FuegeBoardereignisAn = """
        INSERT INTO dbo.BoardEreignis (BoardId, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, Art, NeuerWert)
             OUTPUT INSERTED.Nr
             VALUES (@BoardId, @Jetzt, @Jetzt, 0, @BenutzerId, @Art, @NeuerWert);
        """;

    public async Task<GeschriebenesEreignis> BoardAngelegtAnhaengenAsync(SqlTransaktion transaktion,
        int boardId, int benutzerId, string slug, string titel, DateTimeOffset jetzt, CancellationToken ct)
    {
        const string art = "board.angelegt";
        var wert = JsonSerializer.Serialize(new { slug, titel });
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId),
            new("@Art", art), new("@NeuerWert", wert)
        ];
        var nummern = await transaktion.LiesAsync(FuegeBoardereignisAn, parameter, leser => leser.GetInt64(0), ct);
        return new GeschriebenesEreignis(nummern.Single(), boardId, art, jetzt);
    }
}
