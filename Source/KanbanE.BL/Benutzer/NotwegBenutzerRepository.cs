using System.Text.Json;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Start;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Benutzer;

public sealed partial class BenutzerRepository
{
    private const int UnbekanntesSqlObjekt = 208;
    private const string NotwegEreignisart = "benutzer.passwort-notweg";

    private const string ErsetzeSuperadminHash = """
        DECLARE @Betroffen TABLE (Id INT NOT NULL);

        UPDATE dbo.Benutzer
           SET PasswortHash = @Neu
        OUTPUT INSERTED.Id INTO @Betroffen
         WHERE IstSuperadmin = 1;

        SELECT Id
          FROM @Betroffen;
        """;

    private const string BeendeSitzungenDesSuperadmins = """
        DELETE FROM dbo.Sitzung
              WHERE BenutzerId = @Id;
        """;

    public async Task<int?> ErsetzeSuperadminPasswortAsync(Passworthash hash, string osBenutzer, DateTimeOffset jetzt, CancellationToken ct)
    {
        await using var verbindung = await _zugriff.OeffneZumStartAsync(_verbindungszeichenfolge, ct);
        try
        {
            return await verbindung.InTransaktionAsync(transaktion => SchreibeNotwegAsync(transaktion, hash, osBenutzer, jetzt, ct), ct);
        }
        catch (SqlException fehler) when (fehler.Number == UnbekanntesSqlObjekt)
        {
            throw new StartVerweigertException(Startcode.Konfiguration, "Die Datenbank ist noch nicht auf diesem Stand. Instanz zuerst einmal starten.");
        }
    }

    private static async Task<int?> SchreibeNotwegAsync(SqlTransaktion transaktion, Passworthash hash, string osBenutzer,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        var ids = await transaktion.LiesAsync(ErsetzeSuperadminHash, [new("@Neu", hash.Wert)], leser => leser.GetInt32(0), ct);
        var superadminFehlt = ids.Count == 0;
        if (superadminFehlt)
        {
            return null;
        }

        var id = ids.Single();
        var beendet = await transaktion.FuehreAusAsync(BeendeSitzungenDesSuperadmins, [new("@Id", id)], ct);
        var neuerWert = JsonSerializer.Serialize(new { beendeteSitzungen = beendet, osBenutzer });
        await new BenutzerEreignisRepository().AnhaengenAsync(transaktion, NotwegEreignisart, id, null, neuerWert, jetzt, ct);
        return beendet;
    }
}
