using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Benutzer;

public sealed partial class BenutzerRepository
{
    private const string LiesPasswortHashNachBenutzerId = """
        SELECT PasswortHash
          FROM dbo.Benutzer
         WHERE Id = @Id
        """;

    private const string LoescheAndereSitzungen = """
        DELETE FROM dbo.Sitzung
              WHERE BenutzerId = @Id
                AND IdHash    <> CAST(@Aktuell AS CHAR(64))
        """;

    public async Task<Passworthash?> LiesPasswortHashAsync(int benutzerId, CancellationToken ct)
    {
        var parameter = new Abfrageparameter("@Id", benutzerId);
        var hashes = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesPasswortHashNachBenutzerId, [parameter], leser => new Passworthash(leser.GetString(0)), ct), ct);
        return hashes.SingleOrDefault();
    }

    public Task<int?> AendereHashUndBeendeAndereSitzungenAsync(int benutzerId, Passworthash alt, Passworthash neu, string aktuellerIdHash, CancellationToken ct)
    {
        return _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync(transaktion => ErsetzeUndBeendeAsync(transaktion, benutzerId, alt, neu, aktuellerIdHash, ct), ct), ct);
    }

    private static async Task<int?> ErsetzeUndBeendeAsync(SqlTransaktion transaktion, int benutzerId, Passworthash alt, Passworthash neu,
        string aktuellerIdHash, CancellationToken ct)
    {
        var id = new Abfrageparameter("@Id", benutzerId);
        Abfrageparameter[] ersetzung = [id, new("@Alt", alt.Wert), new("@Neu", neu.Wert)];
        var anzahlErsetzt = await transaktion.FuehreAusAsync(ErsetzeHashWennUnveraendert, ersetzung, ct);
        var hashHatSichGeaendert = anzahlErsetzt == 0;
        if (hashHatSichGeaendert)
        {
            return null;
        }

        Abfrageparameter[] andereSitzungen = [id, new("@Aktuell", aktuellerIdHash)];
        return await transaktion.FuehreAusAsync(LoescheAndereSitzungen, andereSitzungen, ct);
    }
}
