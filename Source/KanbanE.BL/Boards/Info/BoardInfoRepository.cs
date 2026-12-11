using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards.Info;

internal sealed class BoardInfoRepository(string verbindung)
{
    private static readonly string LiesStand = $$"""
        SELECT i.Text, i.Version, i.GeaendertAm, p.Kuerzel, p.Name,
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
          FROM dbo.BoardInfo i
          JOIN dbo.Board board ON board.Id = i.BoardId
          JOIN dbo.Benutzer b ON b.Id = i.GeaendertVonBenutzerId
          JOIN dbo.Person p ON p.Id = COALESCE(i.GeaendertVonPersonId, b.PersonId)
          JOIN dbo.Person eigentuemer ON eigentuemer.Id = b.PersonId
         WHERE i.BoardId = @BoardId
           AND {{Boardzustand.NichtGeloescht("board")}};
        """;

    private const string SperreStand = """
        SELECT Text, Version
          FROM dbo.BoardInfo WITH (UPDLOCK, SERIALIZABLE)
         WHERE BoardId = @BoardId;
        """;

    private const string FuegeEin = """
        INSERT INTO dbo.BoardInfo (BoardId, Text, Version, GeaendertAm, GeaendertVonBenutzerId, GeaendertVonPersonId)
             VALUES (@BoardId, @Text, 1, @Jetzt, @BenutzerId, @PersonId);
        """;

    private const string ErsetzeText = """
        UPDATE dbo.BoardInfo
           SET Text = @Text,
               Version = Version + 1,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId,
               GeaendertVonPersonId = @PersonId
         WHERE BoardId = @BoardId
           AND (@Version IS NULL OR Version = @Version);
        """;

    private readonly SqlZugriff _sql = new();

    internal Task<int> KopierenAsync(SqlTransaktion tx, int vorlageId, int boardId, AngemeldeterBenutzer benutzer,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        const string KopiereVorlageninfo = """
            INSERT INTO dbo.BoardInfo (BoardId, Text, Version, GeaendertAm, GeaendertVonBenutzerId, GeaendertVonPersonId)
                 SELECT @BoardId, Text, 1, @Jetzt, @BenutzerId, @PersonId
                   FROM dbo.BoardInfo
                  WHERE BoardId = @VorlageId;
            """;
        object personId = DBNull.Value;
        if (benutzer.HandelndePersonId is int handelnder)
        {
            personId = handelnder;
        }

        Abfrageparameter[] parameter =
        [
            new("@VorlageId", vorlageId), new("@BoardId", boardId), new("@Jetzt", jetzt),
            new("@BenutzerId", benutzer.Id), new("@PersonId", personId)
        ];
        return tx.FuehreAusAsync(KopiereVorlageninfo, parameter, ct);
    }

    public async Task<Infostand> LiesAsync(int boardId, CancellationToken ct)
    {
        Abfrageparameter[] schluessel = [new("@BoardId", boardId)];
        var zeilen = await _sql.MitVerbindungAsync(verbindung,
            sql => sql.LiesAsync(LiesStand, schluessel, LiesZeile, ct), ct);
        return zeilen.SingleOrDefault() ?? Infostand.Leer;
    }

    public async Task<Infoschreibung> SchreibeAsync(int boardId, AngemeldeterBenutzer benutzer, string text, int? version,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        try
        {
            return await InTransaktionAsync(boardId, benutzer, text, version, jetzt, ct);
        }
        catch (SqlException fehler) when (SqlEindeutigkeit.WurdeVerletzt(fehler, "PK_BoardInfo"))
        {
            return await InTransaktionAsync(boardId, benutzer, text, version, jetzt, ct);
        }
    }

    private Task<Infoschreibung> InTransaktionAsync(int boardId, AngemeldeterBenutzer benutzer,
        string text, int? version, DateTimeOffset jetzt, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => SchreibeUnterSperreAsync(tx, boardId, benutzer, text, version, jetzt, ct), ct), ct);

    private static async Task<Infoschreibung> SchreibeUnterSperreAsync(SqlTransaktion tx, int boardId, AngemeldeterBenutzer benutzer,
        string text, int? version, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] schluessel = [new("@BoardId", boardId)];
        var zeilen = await tx.LiesAsync(SperreStand, schluessel, LiesGesperrtenStand, ct);
        var gespeichert = zeilen.SingleOrDefault();
        var istVeraltet = version.HasValue && version != (gespeichert?.Version ?? 0);
        if (istVeraltet)
        {
            return new(null, null);
        }

        var istUnveraendert = string.Equals(gespeichert?.Text, text, StringComparison.Ordinal);
        if (istUnveraendert)
        {
            var unveraendert = await LiesInTransaktionAsync(tx, schluessel, ct);
            return new(unveraendert, null);
        }

        var wurdeGeschrieben = await SchreibeTextAsync(tx, boardId, benutzer, text, version, jetzt, gespeichert is null, ct);
        if (!wurdeGeschrieben)
        {
            return new(null, null);
        }

        var stand = await LiesInTransaktionAsync(tx, schluessel, ct);
        var nummern = await tx.LiesAsync("SELECT NEXT VALUE FOR dbo.EreignisNr;", [], leser => leser.GetInt64(0), ct);
        return new(stand, new GeschriebenesEreignis(nummern.Single(), boardId, "info.geaendert", jetzt));
    }

    private static async Task<bool> SchreibeTextAsync(SqlTransaktion tx, int boardId, AngemeldeterBenutzer benutzer,
        string text, int? version, DateTimeOffset jetzt, bool istErstanlage, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Text", text), new("@Jetzt", jetzt), new("@BenutzerId", benutzer.Id),
            new("@PersonId", (object?)benutzer.HandelndePersonId ?? DBNull.Value), new("@Version", (object?)version ?? DBNull.Value)
        ];
        if (istErstanlage)
        {
            return await tx.FuehreAusAsync(FuegeEin, parameter, ct) == 1;
        }

        return await tx.FuehreAusAsync(ErsetzeText, parameter, ct) == 1;
    }

    private static async Task<Infostand> LiesInTransaktionAsync(SqlTransaktion tx, Abfrageparameter[] schluessel, CancellationToken ct)
    {
        var zeilen = await tx.LiesAsync(LiesStand, schluessel, LiesZeile, ct);
        return zeilen.Single();
    }

    private static Infostand LiesZeile(SqlDataReader leser)
    {
        Infobearbeiter? ueber = null;
        var hatFremdenEigentuemer = !leser.IsDBNull(5);
        if (hatFremdenEigentuemer)
        {
            ueber = new Infobearbeiter(leser.GetString(5), leser.GetString(6));
        }

        return new Infostand(leser.GetString(0), leser.GetInt32(1), leser.GetDateTimeOffset(2), new(leser.GetString(3), leser.GetString(4)), ueber);
    }

    private static GesperrterInfotext LiesGesperrtenStand(SqlDataReader leser) => new(leser.GetString(0), leser.GetInt32(1));

    private sealed record GesperrterInfotext(string Text, int Version);
}

internal sealed record Infoschreibung(Infostand? Stand, GeschriebenesEreignis? Meldung);
