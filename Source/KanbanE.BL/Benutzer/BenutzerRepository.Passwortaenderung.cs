using KanbanE.BL.Benutzer.Aendern;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Benutzer;

public sealed partial class BenutzerRepository
{
    private const string LiesPasswortHashNachBenutzerId = """
        SELECT PasswortHash
          FROM dbo.Benutzer
         WHERE Id          = @Id
           AND GeloeschtAm IS NULL
        """;

    private const string ErsetzeVergebenesWennUnveraendert = """
        UPDATE dbo.Benutzer
           SET PasswortHash        = @Neu,
               MussPasswortAendern = 0
         WHERE Id = @Id
           AND GeloeschtAm IS NULL
           AND CONVERT(VARBINARY(200), PasswortHash) = CONVERT(VARBINARY(200), CAST(@Alt AS VARCHAR(200)))
        """;

    private const string EreignisartPasswortErsetzt = "benutzer.passwort-ersetzt";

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

    public Task<int?> AendereHashUndBeendeAndereSitzungenAsync(int benutzerId, Passworthash alt, Passworthash neu, string aktuellerIdHash,
        Pflichtwechsel pflichtwechsel, CancellationToken ct)
    {
        return _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync(transaktion => ErsetzeUndBeendeAsync(transaktion, benutzerId, alt, neu, aktuellerIdHash, pflichtwechsel, ct), ct), ct);
    }

    // Nur der Wechsel unter der Pflicht setzt sie zurück und schreibt die Ereigniszeile (ohne Hash, ohne Wert);
    // das gewöhnliche Ändern lässt die Spalte unberührt (Angriffsmatrix I0017 E1, F3).
    private static async Task<int?> ErsetzeUndBeendeAsync(SqlTransaktion transaktion, int benutzerId, Passworthash alt, Passworthash neu,
        string aktuellerIdHash, Pflichtwechsel pflichtwechsel, CancellationToken ct)
    {
        var id = new Abfrageparameter("@Id", benutzerId);
        Abfrageparameter[] ersetzung = [id, new("@Alt", alt.Wert), new("@Neu", neu.Wert)];
        var anweisung = ErsetzeHashWennUnveraendert;
        if (pflichtwechsel.ErsetztVergebenes)
        {
            anweisung = ErsetzeVergebenesWennUnveraendert;
        }

        var anzahlErsetzt = await transaktion.FuehreAusAsync(anweisung, ersetzung, ct);
        var hashHatSichGeaendert = anzahlErsetzt == 0;
        if (hashHatSichGeaendert)
        {
            return null;
        }

        if (pflichtwechsel.ErsetztVergebenes)
        {
            await new BenutzerEreignisRepository().AnhaengenAsync(transaktion, EreignisartPasswortErsetzt, benutzerId, benutzerId, "{}",
                pflichtwechsel.Zeitpunkt, ct);
        }

        Abfrageparameter[] andereSitzungen = [id, new("@Aktuell", aktuellerIdHash)];
        return await transaktion.FuehreAusAsync(LoescheAndereSitzungen, andereSitzungen, ct);
    }
}
