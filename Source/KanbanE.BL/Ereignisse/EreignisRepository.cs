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

    // OUTPUT nur mit INTO: eine Ereignistabelle darf Trigger tragen (Fehler 334 sonst).
    private const string FuegeAufgabenereignisAn = """
        DECLARE @Geschrieben TABLE (Nr BIGINT NOT NULL);

        INSERT INTO dbo.AufgabeEreignis (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, Art, AufgabeId, BoardId, NeuerWert)
             OUTPUT INSERTED.Nr INTO @Geschrieben
             VALUES (@Jetzt, @Jetzt, 0, @BenutzerId, @Art, @AufgabeId, @BoardId, @NeuerWert);

        SELECT Nr
          FROM @Geschrieben;
        """;

    private const string FuegeZugangAn = """
        DECLARE @Geschrieben TABLE (Nr BIGINT NOT NULL);

        INSERT INTO dbo.Spaltenwechsel (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, AufgabeId, BoardId, VonSpalteId, NachSpalteId)
             OUTPUT INSERTED.Nr INTO @Geschrieben
             VALUES (@Jetzt, @Jetzt, 0, @BenutzerId, @AufgabeId, @BoardId, NULL, @NachSpalteId);

        SELECT Nr
          FROM @Geschrieben;
        """;

    // Der Wert hält Titel, Zuständige, Board und Spalte fest; die Nummer steht in der Zeile der Aufgabe.
    public async Task<GeschriebenesEreignis> AufgabeAngelegtAnhaengenAsync(SqlTransaktion transaktion, Aufgabenanlage anlage,
        CancellationToken ct)
    {
        const string art = "aufgabe.angelegt";
        var wert = JsonSerializer.Serialize(new
        {
            titel = anlage.Titel,
            zustaendige = anlage.Zustaendige,
            boardId = anlage.BoardId,
            spalteId = anlage.SpalteId
        });
        Abfrageparameter[] parameter =
        [
            new("@Jetzt", anlage.Zeitpunkt), new("@BenutzerId", anlage.BenutzerId), new("@Art", art),
            new("@AufgabeId", anlage.AufgabeId), new("@BoardId", anlage.BoardId), new("@NeuerWert", wert)
        ];
        var nummern = await transaktion.LiesAsync(FuegeAufgabenereignisAn, parameter, leser => leser.GetInt64(0), ct);
        return new GeschriebenesEreignis(nummern.Single(), anlage.BoardId, art, anlage.Zeitpunkt, anlage.AufgabeId, anlage.SpalteId);
    }

    // Ein Zugang ist ein Spaltenwechsel ohne Herkunftsspalte: die Aufgabe kommt auf das Board.
    public async Task<long> ZugangAnhaengenAsync(SqlTransaktion transaktion, Aufgabenanlage anlage, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@Jetzt", anlage.Zeitpunkt), new("@BenutzerId", anlage.BenutzerId), new("@AufgabeId", anlage.AufgabeId),
            new("@BoardId", anlage.BoardId), new("@NachSpalteId", anlage.SpalteId)
        ];
        var nummern = await transaktion.LiesAsync(FuegeZugangAn, parameter, leser => leser.GetInt64(0), ct);
        return nummern.Single();
    }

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
