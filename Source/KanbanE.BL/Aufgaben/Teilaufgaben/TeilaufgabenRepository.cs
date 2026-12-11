using System.Text.Json;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Jede Stelle trägt die Aufgabe aus dem Pfad (Angriffsmatrix I0104, Schutzziel 1): kein Zugriff über die Kennung allein außer der
// Wiederholungsprüfung, die ausdrücklich fragt, wem eine Kennung gehört. Alles läuft unter der Sperre der Aufgabe.
internal sealed class TeilaufgabenRepository
{
    private const string LiesNachKennung = """
        SELECT t.AufgabeId, t.Position, t.Id, t.Text, t.Erledigt, t.Version
          FROM dbo.AufgabeTeilaufgabe t
         WHERE t.Id = @Id;
        """;

    private const string LiesDerAufgabe = """
        SELECT t.AufgabeId, t.Position, t.Id, t.Text, t.Erledigt, t.Version
          FROM dbo.AufgabeTeilaufgabe t
         WHERE t.Id        = @Id
           AND t.AufgabeId = @AufgabeId;
        """;

    private const string ZaehleBestand = """
        SELECT COUNT(*), ISNULL(MAX(Position), 0)
          FROM dbo.AufgabeTeilaufgabe
         WHERE AufgabeId = @AufgabeId;
        """;

    private const string FuegeEin = """
        INSERT INTO dbo.AufgabeTeilaufgabe (Id, AufgabeId, Position, Text, Erledigt, Version, AngelegtAm, AngelegtVonBenutzerId, AngelegtVonPersonId,
                                            GeaendertAm, GeaendertVonBenutzerId, GeaendertVonPersonId)
        SELECT @Id, @AufgabeId, @Position, @Text, 0, 1, @Jetzt, b.Id, @PersonId, @Jetzt, b.Id, @PersonId
          FROM dbo.Benutzer b
         WHERE b.Id          = @BenutzerId
           AND b.GeloeschtAm IS NULL;
        """;

    private const string Aendere = """
        UPDATE t
           SET Text                   = @Text,
               Erledigt               = @Erledigt,
               Version                = t.Version + 1,
               GeaendertAm            = @Jetzt,
               GeaendertVonBenutzerId = b.Id,
               GeaendertVonPersonId   = @PersonId
          FROM dbo.AufgabeTeilaufgabe t
          JOIN dbo.Benutzer           b ON b.Id = @BenutzerId
         WHERE b.GeloeschtAm IS NULL
           AND t.Id        = @Id
           AND t.AufgabeId = @AufgabeId
           AND t.Version   = @Version;
        """;

    private const string LiesAlleDerAufgabe = """
        SELECT t.AufgabeId, t.Position, t.Id, t.Text, t.Erledigt, t.Version
          FROM dbo.AufgabeTeilaufgabe t
         WHERE t.AufgabeId = @AufgabeId
         ORDER BY t.Position;
        """;

    private const string Loesche = """
        DELETE t
          FROM dbo.AufgabeTeilaufgabe t
         WHERE t.AufgabeId = @AufgabeId
           AND t.Id IN (SELECT CAST(j.value AS UNIQUEIDENTIFIER) FROM OPENJSON(@Ids) j);
        """;

    private const string Verdichte = """
        WITH Reihe AS
        (
            SELECT t.Id,
                   ROW_NUMBER() OVER (ORDER BY t.Position) AS Neu
              FROM dbo.AufgabeTeilaufgabe t
             WHERE t.AufgabeId = @AufgabeId
        )
        UPDATE t
           SET Position = r.Neu
          FROM dbo.AufgabeTeilaufgabe t
          JOIN Reihe                  r ON r.Id = t.Id
         WHERE t.Position <> r.Neu;
        """;

    private const string SetzeReihenfolge = """
        WITH Reihe AS
        (
            SELECT CAST(j.value AS UNIQUEIDENTIFIER) AS Id,
                   CAST(j.[key] AS INT) + 1          AS Neu
              FROM OPENJSON(@Reihenfolge) j
        )
        UPDATE t
           SET Position = r.Neu
          FROM dbo.AufgabeTeilaufgabe t
          JOIN Reihe                  r ON r.Id = t.Id
         WHERE t.AufgabeId = @AufgabeId
           AND t.Position <> r.Neu;
        """;

    // Nur Zeilen dieser Aufgabe und Art. Zuerst wird je Zeile nur die Kennung gelesen und die jüngste je Kennung gewählt; erst für diese höchstens 100 Zeilen
    // liest OPENJSON die Felder, der Text ungekürzt (NVARCHAR(MAX), nie JSON_VALUE: dessen Grenze liegt bei 4000 Zeichen). Ein Wert, der kein JSON ist, zählt nicht
    // (Angriffsmatrix I0198 W12). Die gesuchten Kennungen stehen vorher in einer Tabellenvariablen: ein OPENJSON je Verlaufszeile kostete bei 25 000 Entfernungen Sekunden.
    private const string LiesJuengsteEntfernungen = """
        DECLARE @Gesucht TABLE (Kennung NVARCHAR(36) NOT NULL PRIMARY KEY);

        INSERT INTO @Gesucht (Kennung)
             SELECT DISTINCT k.value
               FROM OPENJSON(@Ids) k;

        SELECT s.Nr, j.Kennung, j.Text, j.Erledigt, j.Version, j.Nach, j.NeueAufgabe
          FROM
               (
                   SELECT q.Nr, q.AlterWert,
                          ROW_NUMBER() OVER (PARTITION BY q.Kennung ORDER BY q.Nr DESC) AS Rang
                     FROM
                          (
                              SELECT e.Nr, e.AlterWert, JSON_VALUE(e.AlterWert, '$.teilaufgabeId') AS Kennung
                                FROM dbo.AufgabeEreignis e
                               WHERE e.AufgabeId = @AufgabeId
                                 AND e.Art       = N'teilaufgabe.entfernt'
                                 AND ISJSON(e.AlterWert) = 1
                          ) q
                    WHERE q.Kennung IN (SELECT g.Kennung FROM @Gesucht g)
               ) s
         CROSS APPLY OPENJSON(s.AlterWert) WITH (Kennung  NVARCHAR(36)  '$.teilaufgabeId',
                                                 Text     NVARCHAR(MAX) '$.text',
                                                 Erledigt BIT           '$.erledigt',
                                                 Version  INT           '$.version',
                                                 Nach     NVARCHAR(36)  '$.nach',
                                                 NeueAufgabe NVARCHAR(MAX) '$.neueAufgabeId') j
         WHERE s.Rang = 1;
        """;

    private const string WurdeEntfernt = """
        SELECT TOP (1) 1
          FROM dbo.AufgabeEreignis e
         WHERE e.AufgabeId = @AufgabeId
           AND e.Art       = N'teilaufgabe.entfernt'
           AND ISJSON(e.AlterWert) = 1
           AND JSON_VALUE(e.AlterWert, '$.teilaufgabeId') = @Id;
        """;

    private const string LiesAufgabenDerKennungen = """
        SELECT t.Id, t.AufgabeId
          FROM dbo.AufgabeTeilaufgabe t
         WHERE t.Id IN (SELECT CAST(j.value AS UNIQUEIDENTIFIER) FROM OPENJSON(@Ids) j);
        """;

    private const string FuegeWiederEin = """
        INSERT INTO dbo.AufgabeTeilaufgabe (Id, AufgabeId, Position, Text, Erledigt, Version, AngelegtAm, AngelegtVonBenutzerId, AngelegtVonPersonId,
                                            GeaendertAm, GeaendertVonBenutzerId, GeaendertVonPersonId)
        SELECT @Id, @AufgabeId, @Position, @Text, @Erledigt, @Version, @Jetzt, b.Id, @PersonId, @Jetzt, b.Id, @PersonId
          FROM dbo.Benutzer b
         WHERE b.Id          = @BenutzerId
           AND b.GeloeschtAm IS NULL;
        """;

    // Eine Anweisung für alle Positionen: die bewegte Teilaufgabe sortiert hinter das Ziel (halbe Stelle), danach wird 1…n neu vergeben.
    private const string Nummeriere = """
        WITH Reihe AS
        (
            SELECT t.Id,
                   ROW_NUMBER() OVER (ORDER BY CASE
                                                   WHEN t.Id = @Id
                                                   THEN @ZielPosition + 0.5
                                                   ELSE CAST(t.Position AS DECIMAL(12, 1))
                                               END) AS Neu
              FROM dbo.AufgabeTeilaufgabe t
             WHERE t.AufgabeId = @AufgabeId
        )
        UPDATE t
           SET Position = r.Neu
          FROM dbo.AufgabeTeilaufgabe t
          JOIN Reihe                  r ON r.Id = t.Id
         WHERE t.Position <> r.Neu;
        """;

    public async Task<Teilaufgabenzeile?> LiesNachKennungAsync(SqlTransaktion tx, Guid id, CancellationToken ct)
    {
        var zeilen = await tx.LiesAsync(LiesNachKennung, [new("@Id", id)], LiesZeile, ct);
        return zeilen.SingleOrDefault();
    }

    public async Task<Teilaufgabenzeile?> LiesDerAufgabeAsync(SqlTransaktion tx, Guid aufgabe, Guid id, CancellationToken ct)
    {
        var zeilen = await tx.LiesAsync(LiesDerAufgabe, [new("@Id", id), new("@AufgabeId", aufgabe)], LiesZeile, ct);
        return zeilen.SingleOrDefault();
    }

    public async Task<Teilaufgabenbestand> ZaehleAsync(SqlTransaktion tx, Guid aufgabe, CancellationToken ct)
    {
        var bestaende = await tx.LiesAsync(ZaehleBestand, [new("@AufgabeId", aufgabe)], leser => new Teilaufgabenbestand(leser.GetInt32(0), leser.GetInt32(1)), ct);
        return bestaende.Single();
    }

    public async Task<bool> FuegeEinAsync(SqlTransaktion tx, Guid aufgabe, Guid id, int position, string text, int benutzerId, int personId, DateTimeOffset jetzt,
        CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@Id", id), new("@AufgabeId", aufgabe), new("@Position", position), new("@Text", text), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId), new("@PersonId", personId)
        ];
        try
        {
            var zeilen = await tx.FuehreAusAsync(FuegeEin, parameter, ct);
            var istAngelegt = zeilen == 1;
            if (!istAngelegt)
            {
                throw new InvalidOperationException("Der angemeldete Benutzer besteht nicht mehr.");
            }

            return true;
        }
        catch (SqlException fehler) when (SqlEindeutigkeit.WurdeVerletzt(fehler, "PK_AufgabeTeilaufgabe"))
        {
            // Dieselbe neue Kennung gleichzeitig an einer anderen Aufgabe: der Primärschlüssel ist global (E3).
            return false;
        }
    }

    public async Task<bool> AendereAsync(SqlTransaktion tx, Guid aufgabe, Guid id, string text, bool erledigt, int gelesenerStand, int benutzerId, int personId,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@Id", id), new("@AufgabeId", aufgabe), new("@Text", text), new("@Erledigt", erledigt), new("@Version", gelesenerStand),
            new("@BenutzerId", benutzerId), new("@PersonId", personId), new("@Jetzt", jetzt)
        ];
        var zeilen = await tx.FuehreAusAsync(Aendere, parameter, ct);
        return zeilen == 1;
    }

    public async Task NummeriereAsync(SqlTransaktion tx, Guid aufgabe, Guid id, int zielPosition, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Id", id), new("@AufgabeId", aufgabe), new("@ZielPosition", zielPosition)];
        await tx.FuehreAusAsync(Nummeriere, parameter, ct);
    }

    public async Task<IReadOnlyList<Teilaufgabenzeile>> LiesAlleDerAufgabeAsync(SqlTransaktion tx, Guid aufgabe, CancellationToken ct) =>
        await tx.LiesAsync(LiesAlleDerAufgabe, [new("@AufgabeId", aufgabe)], LiesZeile, ct);

    // Löscht nur Zeilen dieser Aufgabe (Angriffsmatrix I0198 M4): eine Kennung einer anderen Aufgabe in der Liste bleibt unberührt.
    public Task<int> LoescheAsync(SqlTransaktion tx, Guid aufgabe, IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        tx.FuehreAusAsync(Loesche, [new("@AufgabeId", aufgabe), new("@Ids", KennungsListe(ids))], ct);

    public async Task VerdichteAsync(SqlTransaktion tx, Guid aufgabe, CancellationToken ct) =>
        await tx.FuehreAusAsync(Verdichte, [new("@AufgabeId", aufgabe)], ct);

    // Eine Abfrage für alle Kennungen, parametrisiert, nur die Entfernungen dieser Aufgabe, je Kennung die jüngste nach Nr (Angriffsmatrix I0198 W7, W8, L1, L6).
    public async Task<Dictionary<Guid, Entfernungsspur>> LiesJuengsteEntfernungenAsync(SqlTransaktion tx, Guid aufgabe, IReadOnlyCollection<Guid> ids,
        CancellationToken ct)
    {
        var spuren = await tx.LiesAsync(LiesJuengsteEntfernungen, [new("@AufgabeId", aufgabe), new("@Ids", KennungsListe(ids))], LiesSpur, ct);
        return spuren.OfType<Entfernungsspur>().ToDictionary(spur => spur.Id);
    }

    public async Task<bool> WurdeEntferntAsync(SqlTransaktion tx, Guid aufgabe, Guid id, CancellationToken ct)
    {
        var treffer = await tx.LiesAsync(WurdeEntfernt, [new("@AufgabeId", aufgabe), new("@Id", id.ToString("D"))], leser => leser.GetInt32(0), ct);
        return treffer.Count > 0;
    }

    // Zu jeder Kennung die Aufgabe, an der sie heute steht: der Primärschlüssel ist global.
    public async Task<Dictionary<Guid, Guid>> LiesAufgabenDerKennungenAsync(SqlTransaktion tx, IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        var zeilen = await tx.LiesAsync(LiesAufgabenDerKennungen, [new("@Ids", KennungsListe(ids))], leser => (Id: leser.GetGuid(0), Aufgabe: leser.GetGuid(1)), ct);
        return zeilen.ToDictionary(zeile => zeile.Id, zeile => zeile.Aufgabe);
    }

    // Legt eine wiederhergestellte Teilaufgabe mit ihrem alten Haken und dem neuen Stand an, vorläufig hinter allen; false heißt: die Kennung ist inzwischen anderswo vergeben.
    public async Task<bool> FuegeWiederEinAsync(SqlTransaktion tx, Guid aufgabe, Einfuegung einfuegung, int position, int benutzerId, int personId, DateTimeOffset jetzt,
        CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@Id", einfuegung.Spur.Id), new("@AufgabeId", aufgabe), new("@Position", position), new("@Text", einfuegung.Text),
            new("@Erledigt", einfuegung.Spur.Erledigt), new("@Version", einfuegung.Spur.Version + 1), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId), new("@PersonId", personId)
        ];
        try
        {
            var zeilen = await tx.FuehreAusAsync(FuegeWiederEin, parameter, ct);
            var istAngelegt = zeilen == 1;
            if (!istAngelegt)
            {
                throw new InvalidOperationException("Der angemeldete Benutzer besteht nicht mehr.");
            }

            return true;
        }
        catch (SqlException fehler) when (SqlEindeutigkeit.WurdeVerletzt(fehler, "PK_AufgabeTeilaufgabe"))
        {
            return false;
        }
    }

    // Stellt die Reihenfolge in einer Anweisung her: die Stelle einer Kennung in der Liste ist ihre neue Position 1…n.
    public async Task SetzeReihenfolgeAsync(SqlTransaktion tx, Guid aufgabe, IReadOnlyList<Guid> reihenfolge, CancellationToken ct) =>
        await tx.FuehreAusAsync(SetzeReihenfolge, [new("@AufgabeId", aufgabe), new("@Reihenfolge", KennungsListe(reihenfolge))], ct);

    // Die Kennungen reisen als JSON-Liste in einem Parameter, nie als SQL-Text.
    private static string KennungsListe(IEnumerable<Guid> ids) => JsonSerializer.Serialize(ids.Select(id => id.ToString("D")));

    private static Entfernungsspur? LiesSpur(SqlDataReader leser)
    {
        var istLesbar = Guid.TryParse(leser.GetString(1), out var id) && !leser.IsDBNull(2) && !leser.IsDBNull(3) && !leser.IsDBNull(4);
        if (!istLesbar)
        {
            return null;
        }

        Guid? nach = null;
        if (!leser.IsDBNull(5) && Guid.TryParse(leser.GetString(5), out var vorgaenger))
        {
            nach = vorgaenger;
        }

        // Nur eine Kennung in der Form 8-4-4-4-12 gilt als Kennung der neuen Aufgabe; der Verlauf ist Quelle, nie Befehl (Angriffsmatrix I0229 W7).
        Guid? neueAufgabe = null;
        if (!leser.IsDBNull(6))
        {
            neueAufgabe = Aufgabenkennung.Aus(leser.GetString(6))?.Wert;
        }

        return new Entfernungsspur(leser.GetInt64(0), id, leser.GetString(2), leser.GetBoolean(3), leser.GetInt32(4), nach, neueAufgabe);
    }

    private static Teilaufgabenzeile LiesZeile(SqlDataReader leser) =>
        new(leser.GetGuid(0), leser.GetInt32(1), new Teilaufgabeneintrag(leser.GetGuid(2), leser.GetString(3), leser.GetBoolean(4), leser.GetInt32(5)));
}
