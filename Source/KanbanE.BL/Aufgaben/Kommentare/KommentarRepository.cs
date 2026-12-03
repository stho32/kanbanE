using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben.Kommentare;

// Person per Primärschlüssel aus dem Benutzer, nie per Kürzel (ADR-0049); die Antwort nennt das heutige Kürzel und den Namen.
internal sealed class KommentarRepository
{
    private const string HaengeAn = """
        DECLARE @Geschrieben TABLE (Id BIGINT NOT NULL, PersonId INT NOT NULL);

         INSERT INTO dbo.AufgabeKommentar (AufgabeId, Text, Zeitpunkt, BenutzerId, PersonId)
         OUTPUT INSERTED.Id, INSERTED.PersonId INTO @Geschrieben
         SELECT @AufgabeId, @Text, @Jetzt, b.Id, b.PersonId
           FROM dbo.Benutzer b
          WHERE b.Id          = @BenutzerId
            AND b.GeloeschtAm IS NULL;

         SELECT g.Id, p.Kuerzel, p.Name
           FROM @Geschrieben g
           JOIN dbo.Person   p ON p.Id = g.PersonId;
        """;

    public async Task<Kommentar> HaengeAnAsync(SqlTransaktion tx, Guid aufgabe, int benutzerId, string text, DateTimeOffset jetzt,
        CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@AufgabeId", aufgabe), new("@Text", text), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId)];
        var kommentare = await tx.LiesAsync(HaengeAn, parameter,
            leser => new Kommentar(leser.GetInt64(0), text, new Kommentarperson(leser.GetString(1), leser.GetString(2)), jetzt), ct);
        return kommentare.Single();
    }
}
