using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse.Nachtragen;

namespace KanbanE.BL.Aufgaben.Kommentare;

// Die handelnde Person kommt als Parameter, nie aus dem Benutzer (ADR-0072); die Antwort nennt das heutige Kürzel und den Namen. Zeitpunkt, Schreibzeit
// und „nachgetragen“ kommen allein aus der Zeitangabe der Nachtragsentscheidung (ADR-0080 Festlegung 7), nie als Literal.
internal sealed class KommentarRepository
{
    private const string HaengeAn = """
        DECLARE @Geschrieben TABLE (Id BIGINT NOT NULL, PersonId INT NOT NULL);

         INSERT INTO dbo.AufgabeKommentar (AufgabeId, Text, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId)
         OUTPUT INSERTED.Id, INSERTED.PersonId INTO @Geschrieben
         SELECT @AufgabeId, @Text, @Zeitpunkt, @GeschriebenAm, @Nachgetragen, b.Id, @PersonId
           FROM dbo.Benutzer b
          WHERE b.Id          = @BenutzerId
            AND b.GeloeschtAm IS NULL;

         SELECT g.Id, p.Kuerzel, p.Name,
                CASE
                    WHEN eigentuemer.Id = p.Id
                    THEN NULL
                    ELSE eigentuemer.Kuerzel
                END,
                CASE
                    WHEN eigentuemer.Id = p.Id
                    THEN NULL
                    ELSE eigentuemer.Name
                END
           FROM @Geschrieben g
           JOIN dbo.Person   p           ON p.Id = g.PersonId
           JOIN dbo.Benutzer b           ON b.Id = @BenutzerId
                                        AND b.GeloeschtAm IS NULL
           JOIN dbo.Person   eigentuemer ON eigentuemer.Id = b.PersonId;
        """;

    public async Task<Kommentar> HaengeAnAsync(SqlTransaktion tx, Guid aufgabe, int benutzerId, int personId, string text, Zeitangabe zeit,
        CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@AufgabeId", aufgabe), new("@Text", text), new("@Zeitpunkt", zeit.Zeitpunkt), new("@GeschriebenAm", zeit.GeschriebenAm),
            new("@Nachgetragen", zeit.Nachgetragen), new("@BenutzerId", benutzerId), new("@PersonId", personId)
        ];
        var kommentare = await tx.LiesAsync(HaengeAn, parameter, leser => LiesKommentar(leser, text, zeit), ct);
        return kommentare.Single();
    }

    private static Kommentar LiesKommentar(Microsoft.Data.SqlClient.SqlDataReader leser, string text, Zeitangabe zeit)
    {
        Kommentarperson? ueber = null;
        var hatFremdenEigentuemer = !leser.IsDBNull(3);
        if (hatFremdenEigentuemer)
        {
            ueber = new Kommentarperson(leser.GetString(3), leser.GetString(4));
        }

        return new Kommentar(leser.GetInt64(0), text, new Kommentarperson(leser.GetString(1), leser.GetString(2)), zeit, ueber);
    }
}
