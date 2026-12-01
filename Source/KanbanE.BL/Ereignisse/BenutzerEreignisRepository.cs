using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Ereignisse;

internal sealed class BenutzerEreignisRepository
{
    private const string FuegeBenutzerereignisAn = """
        DECLARE @Geschrieben TABLE (Nr BIGINT NOT NULL);

        INSERT INTO dbo.BenutzerEreignis (BetroffenerBenutzerId, Zeitpunkt, GeschriebenAm, Nachgetragen,
                                         BenutzerId, Art, NeuerWert)
             OUTPUT INSERTED.Nr INTO @Geschrieben
             VALUES (@BetroffenerBenutzerId, @Jetzt, @Jetzt, 0, @BenutzerId, @Art, @NeuerWert);

        SELECT Nr
          FROM @Geschrieben;
        """;

    public async Task<long> AnhaengenAsync(SqlTransaktion transaktion, string art, int betroffenerBenutzerId,
        int? handelnderBenutzerId, string neuerWert, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@BetroffenerBenutzerId", betroffenerBenutzerId), new("@Jetzt", jetzt),
            new("@BenutzerId", OptionaleId(handelnderBenutzerId)), new("@Art", art), new("@NeuerWert", neuerWert)
        ];
        var nummern = await transaktion.LiesAsync(FuegeBenutzerereignisAn, parameter, leser => leser.GetInt64(0), ct);
        return nummern.Single();
    }

    private static object OptionaleId(int? id)
    {
        if (id is int wert)
        {
            return wert;
        }

        return DBNull.Value;
    }
}
