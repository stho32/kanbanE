using System.Text.Json;
using KanbanE.BL.Benutzer.Neusetzen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Benutzer;

public sealed partial class BenutzerRepository : IPasswortsetzRepository
{
    private const string LiesZielNachKuerzel = """
        SELECT b.Id, b.IstSuperadmin,
               CAST(CASE
                        WHEN b.GeloeschtAm IS NULL
                        THEN 0
                        ELSE 1
                    END AS BIT) AS IstGeloescht
          FROM dbo.Benutzer b
          JOIN dbo.Person   p ON p.Id = b.PersonId
         WHERE p.Kuerzel COLLATE Latin1_General_100_BIN2 = @Kuerzel COLLATE Latin1_General_100_BIN2
           AND DATALENGTH(p.Kuerzel)                     = DATALENGTH(@Kuerzel)
        """;

    private const string SetzePasswortUndPflicht = """
        UPDATE dbo.Benutzer
           SET PasswortHash        = @Hash,
               MussPasswortAendern = 1
         WHERE Id            = @Id
           AND IstSuperadmin = 0
           AND GeloeschtAm IS NULL
        """;

    private const string EreignisartPasswortGesetzt = "benutzer.passwort-gesetzt";

    public async Task<Passwortziel?> LiesZielAsync(string kuerzel, CancellationToken ct)
    {
        var parameter = new Abfrageparameter("@Kuerzel", kuerzel);
        var ziele = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesZielNachKuerzel, [parameter], leser => new Passwortziel(leser.GetInt32(0), leser.GetBoolean(1), leser.GetBoolean(2)), ct), ct);
        return ziele.SingleOrDefault();
    }

    public Task<int?> SetzePasswortUndBeendeSitzungenAsync(Passwortsetzung setzung, CancellationToken ct)
    {
        return _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync(transaktion => SetzeUndBeendeAsync(transaktion, setzung, ct), ct), ct);
    }

    // Hash, Pflicht, Sitzungen und Verlaufszeile in einer Transaktion: nach dem Commit kennt nur das neue Passwort einen Zugang (ADR-0045).
    private async Task<int?> SetzeUndBeendeAsync(SqlTransaktion transaktion, Passwortsetzung setzung, CancellationToken ct)
    {
        var id = new Abfrageparameter("@Id", setzung.BenutzerId);
        var anzahlGesetzt = await transaktion.FuehreAusAsync(SetzePasswortUndPflicht, [id, new("@Hash", setzung.Hash.Wert)], ct);
        var istKeinGewoehnlicherBenutzerMehr = anzahlGesetzt == 0;
        if (istKeinGewoehnlicherBenutzerMehr)
        {
            return null;
        }

        var beendet = await BeendeAlleSitzungenAsync(transaktion, setzung.BenutzerId, ct);
        var neuerWert = JsonSerializer.Serialize(new { beendeteSitzungen = beendet });
        await new BenutzerEreignisRepository().AnhaengenAsync(transaktion, EreignisartPasswortGesetzt, setzung.BenutzerId,
            setzung.HandelnderBenutzerId, neuerWert, setzung.Zeitpunkt, ct);
        return beendet;
    }
}
