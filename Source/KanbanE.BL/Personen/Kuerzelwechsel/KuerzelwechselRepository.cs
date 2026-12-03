using System.Text.Json;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Personen.Kuerzelwechsel;

// Kürzel werden binär und mit gleicher Länge verglichen: unter BIN2 füllt SQL Server beim Vergleich sonst Leerzeichen auf.
internal sealed class KuerzelwechselRepository
{
    public const string EreignisartKuerzelGeaendert = "benutzer.kuerzel-geaendert";

    private const string SperrePersonNachKuerzel = """
        SELECT p.Id, p.Kuerzel, p.Name, p.Art, b.Id
          FROM dbo.Person   p WITH (UPDLOCK, HOLDLOCK)
          LEFT JOIN dbo.Benutzer b ON b.PersonId = p.Id
         WHERE p.Kuerzel COLLATE Latin1_General_100_BIN2 = @Kuerzel COLLATE Latin1_General_100_BIN2
           AND DATALENGTH(p.Kuerzel)                     = DATALENGTH(@Kuerzel);
        """;

    // Eine Erwähnung ist @ und das Kürzel ohne Unterschied der Groß- und Kleinschreibung, danach Textende oder ein Zeichen
    // außer a–z und 0–9 (R00052, Angriffsmatrix E5). Das Muster entsteht aus dem gespeicherten
    // Kürzel der Person, nie aus der Eingabe (Z4), und enthält damit keine Platzhalter.
    private const string ZaehleFolgen = """
        SELECT (
                   SELECT COUNT(*)
                     FROM dbo.AufgabeZustaendige
                    WHERE PersonId = @PersonId
               ),
               (
                   SELECT COUNT(*)
                     FROM dbo.Aufgabe                  a
                     LEFT JOIN dbo.AufgabeBeschreibung b ON b.AufgabeId = a.Id
                    WHERE LOWER(a.Titel) COLLATE Latin1_General_100_BIN2 LIKE @AmEnde
                       OR LOWER(a.Titel) COLLATE Latin1_General_100_BIN2 LIKE @MitFolge
                       OR LOWER(b.Text)  COLLATE Latin1_General_100_BIN2 LIKE @AmEnde
                       OR LOWER(b.Text)  COLLATE Latin1_General_100_BIN2 LIKE @MitFolge
               ),
               (
                   SELECT COUNT(*)
                     FROM dbo.BoardInfo
                    WHERE LOWER(Text) COLLATE Latin1_General_100_BIN2 LIKE @AmEnde
                       OR LOWER(Text) COLLATE Latin1_General_100_BIN2 LIKE @MitFolge
               );
        """;

    private const string WechsleKuerzel = """
        DECLARE @Abgeloest TABLE (Id INT NOT NULL);

        UPDATE dbo.Person
           SET Kuerzel = @Neu
         WHERE Id = @PersonId;

        UPDATE dbo.Kuerzelregister
           SET AbgeloestAm            = @Zeitpunkt,
               AbgeloestVonBenutzerId = @HandelnderBenutzerId
        OUTPUT inserted.Id INTO @Abgeloest
         WHERE PersonId = @PersonId
           AND Kuerzel  = @Alt;

        SELECT a.Id, n.Id
          FROM @Abgeloest          a
         CROSS JOIN dbo.Kuerzelregister n
         WHERE n.Kuerzel = @Neu;
        """;

    private readonly BenutzerEreignisRepository _verlauf = new();

    public async Task<Kuerzelziel?> SperreZielAsync(SqlTransaktion transaktion, string kuerzel, CancellationToken ct)
    {
        var ziele = await transaktion.LiesAsync(SperrePersonNachKuerzel, [new Abfrageparameter("@Kuerzel", kuerzel)], leser =>
            new Kuerzelziel(leser.GetInt32(0), leser.GetString(1), leser.GetString(2), (Personenart)leser.GetByte(3), OptionaleId(leser, 4)), ct);
        return ziele.SingleOrDefault();
    }

    public async Task<Kuerzelfolgen> ZaehleFolgenAsync(SqlTransaktion transaktion, Kuerzelziel ziel, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@PersonId", ziel.PersonId), new("@AmEnde", $"%@{ziel.Kuerzel}"), new("@MitFolge", $"%@{ziel.Kuerzel}[^a-z0-9]%")
        ];
        var zahlen = await transaktion.LiesAsync(ZaehleFolgen, parameter, leser => (leser.GetInt32(0), leser.GetInt32(1), leser.GetInt32(2)), ct);
        var (zustaendigkeiten, aufgaben, infobereiche) = zahlen.Single();
        var mitBenutzer = ziel.BenutzerId is not null;
        return new Kuerzelfolgen(zustaendigkeiten, aufgaben, infobereiche, ziel.Art, mitBenutzer);
    }

    // Genau eine Zeile Person, eine abgelöste und eine neue Registerzeile, bei einem Benutzer ein Ereignis per Id (ADR-0049).
    public async Task<Kuerzelregisterwechsel> WechsleAsync(SqlTransaktion transaktion, Kuerzelziel ziel, string neuesKuerzel, int handelnderBenutzerId,
        DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@PersonId", ziel.PersonId), new("@Alt", ziel.Kuerzel), new("@Neu", neuesKuerzel), new("@Zeitpunkt", zeitpunkt),
            new("@HandelnderBenutzerId", handelnderBenutzerId)
        ];
        var registerzeilen = await transaktion.LiesAsync(WechsleKuerzel, parameter,
            leser => new Kuerzelregisterwechsel(leser.GetInt32(0), leser.GetInt32(1)), ct);
        var wechsel = registerzeilen.Single();
        if (ziel.BenutzerId is int betroffenerBenutzer)
        {
            var neuerWert = JsonSerializer.Serialize(new { altkuerzelId = wechsel.AbgeloestesKuerzelId, neukuerzelId = wechsel.NeuesKuerzelId });
            await _verlauf.AnhaengenAsync(transaktion, EreignisartKuerzelGeaendert, betroffenerBenutzer, handelnderBenutzerId, neuerWert, zeitpunkt, ct);
        }

        return wechsel;
    }

    private static int? OptionaleId(Microsoft.Data.SqlClient.SqlDataReader leser, int spalte)
    {
        if (leser.IsDBNull(spalte))
        {
            return null;
        }

        return leser.GetInt32(spalte);
    }
}
