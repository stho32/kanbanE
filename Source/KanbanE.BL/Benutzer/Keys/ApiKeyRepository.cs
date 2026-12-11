using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Personen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Benutzer.Keys;

public sealed class ApiKeyRepository
{
    internal const int VermerkfristInSekunden = 2;
    private const int SqlBefehlsfristAbgelaufen = -2;
    private const int Obergrenze = 20;

    private const string SperreBenutzer = """
        SELECT Id
          FROM dbo.Benutzer WITH (UPDLOCK, HOLDLOCK)
         WHERE Id = @BenutzerId
           AND GeloeschtAm IS NULL;
        """;

    private const string ZaehleAktive = """
        SELECT COUNT(*)
          FROM dbo.ApiKey
         WHERE BenutzerId = @BenutzerId
           AND WiderrufenAm IS NULL;
        """;

    private const string FuegeEin = """
        INSERT INTO dbo.ApiKey (KeyId, BenutzerId, Name, SchluesselHash, AngelegtAm)
             VALUES (@KeyId, @BenutzerId, @Name, @Hash, @AngelegtAm);
        """;

    private const string LiesListe = """
        SELECT k.KeyId, k.Name, k.AngelegtAm, k.WiderrufenAm, k.ZuletztBenutztAm, p.Kuerzel, p.Art
          FROM dbo.ApiKey k
          LEFT JOIN dbo.Person p ON p.Id = k.ZuletztAlsPersonId
         WHERE k.BenutzerId = @BenutzerId
         ORDER BY k.WiderrufenAm, k.AngelegtAm DESC, k.Id DESC;
        """;

    private const string LiesIdentitaetKopf = """
        SELECT b.Id, b.Anmeldename, p.Kuerzel, b.IstSuperadmin, p.Id, k.KeyId, b.MussPasswortAendern,
               CASE
                   WHEN k.WiderrufenAm IS NULL
                   THEN 0
                   ELSE 1
               END AS IstWiderrufen,
               k.ZuletztBenutztAm, k.ZuletztAlsPersonId
          FROM dbo.ApiKey k
          JOIN dbo.Benutzer b ON b.Id = k.BenutzerId
          JOIN dbo.Person p ON p.Id = b.PersonId
         WHERE b.GeloeschtAm IS NULL

        """;

    private const string LiesIdentitaet = LiesIdentitaetKopf + """
           AND k.SchluesselHash = CAST(@Hash AS CHAR(64));
        """;

    private const string LiesIdentitaetZurKeyId = LiesIdentitaetKopf + """
           AND k.KeyId = @KeyId;
        """;

    private const string WiderrufeAktiveDesBenutzers = """
        UPDATE dbo.ApiKey
           SET WiderrufenAm = @WiderrufenAm
         WHERE BenutzerId   = @BenutzerId
           AND WiderrufenAm IS NULL;
        """;

    private const string MerkeNutzung = """
        UPDATE dbo.ApiKey
           SET ZuletztBenutztAm = @Minute,
               ZuletztAlsPersonId = COALESCE(@PersonId, ZuletztAlsPersonId)
        OUTPUT inserted.Id
         WHERE KeyId = @KeyId
           AND WiderrufenAm IS NULL
           AND (ZuletztBenutztAm IS NULL
            OR ZuletztBenutztAm < @Minute);
        """;

    private const string WiderrufeEigenenAktiven = """
        UPDATE dbo.ApiKey
           SET WiderrufenAm = @WiderrufenAm
         WHERE KeyId        = @KeyId
           AND BenutzerId   = @BenutzerId
           AND WiderrufenAm IS NULL;
        """;

    private const string ZaehleEigenen = """
        SELECT COUNT(*)
          FROM dbo.ApiKey
         WHERE KeyId      = @KeyId
           AND BenutzerId = @BenutzerId;
        """;

    private readonly string _verbindungszeichenfolge;
    private readonly SqlZugriff _zugriff = new();
    private readonly Func<CancellationToken, Task>? _nachDemZaehlen;

    public ApiKeyRepository(string verbindungszeichenfolge)
    {
        _verbindungszeichenfolge = verbindungszeichenfolge;
    }

    internal ApiKeyRepository(string verbindungszeichenfolge, Func<CancellationToken, Task> nachDemZaehlen)
        : this(verbindungszeichenfolge)
    {
        _nachDemZaehlen = nachDemZaehlen;
    }

    internal async Task<Keyanlegeausgang> LegeAnAsync(int benutzerId, Keyeintrag eintrag, string hash, CancellationToken ct)
    {
        try
        {
            return await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
                verbindung.InTransaktionAsync(transaktion => LegeUnterObergrenzeAnAsync(transaktion, benutzerId, eintrag, hash, ct), ct), ct);
        }
        catch (SqlException fehler) when (fehler.Errors.Cast<SqlError>().Any(einzel => Keynamenverletzung.LiegtVor(einzel.Number, einzel.Message)))
        {
            return Keyanlegeausgang.NameVergeben;
        }
    }

    internal async Task<Keyliste> LiesEigeneAsync(int benutzerId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BenutzerId", benutzerId)];
        var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesListe, parameter, AlsKeyeintrag, ct), ct);
        return new Keyliste(zeilen);
    }

    internal async Task<Keybenutzer?> FindeBenutzerZumKeyAsync(string hash, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Hash", hash)];
        var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesIdentitaet, parameter, AlsKeybenutzer, ct), ct);
        return zeilen.SingleOrDefault();
    }

    internal async Task<Keybenutzer?> FindeBenutzerZurKeyIdAsync(Guid keyId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@KeyId", keyId)];
        var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesIdentitaetZurKeyId, parameter, AlsKeybenutzer, ct), ct);
        return zeilen.SingleOrDefault();
    }

    internal async Task<int> VermerkeNutzungAsync(Guid keyId, DateTimeOffset minute, int? personId, CancellationToken ct)
    {
        object person = DBNull.Value;
        if (personId is int zugelassen)
        {
            person = zugelassen;
        }

        Abfrageparameter[] parameter = [new("@KeyId", keyId), new("@Minute", minute), new("@PersonId", person)];
        try
        {
            var geaendert = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
                verbindung.LiesAsync(MerkeNutzung, parameter, leser => leser.GetInt32(0), ct, VermerkfristInSekunden), ct);
            return geaendert.Count;
        }
        catch (SqlException fehler) when (fehler.Number == SqlBefehlsfristAbgelaufen)
        {
            throw new TimeoutException("Die Frist für den Nutzungsvermerk ist abgelaufen.", fehler);
        }
        catch (SqlException fehler)
        {
            throw new Nutzungsvermerkfehler(fehler);
        }
    }

    // Eigentum steht im WHERE des Statements: kein Lesen vor dem Schreiben, kein Fenster für einen fremden Key (ADR-0062).
    internal async Task<Widerrufsversuch> WiderrufeEinenAsync(int benutzerId, Guid keyId, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        Abfrageparameter[] widerruf = [new("@KeyId", keyId), new("@BenutzerId", benutzerId), new("@WiderrufenAm", zeitpunkt)];
        Abfrageparameter[] eigener = [new("@KeyId", keyId), new("@BenutzerId", benutzerId)];
        return await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, async verbindung =>
        {
            var geaendert = await verbindung.FuehreAusAsync(WiderrufeEigenenAktiven, widerruf, ct);
            var hatWiderrufen = geaendert == 1;
            if (hatWiderrufen)
            {
                return Widerrufsversuch.Widerrufen;
            }

            var gefunden = await verbindung.LiesAsync(ZaehleEigenen, eigener, leser => leser.GetInt32(0), ct);
            var istEigenerKey = gefunden.Single() == 1;
            if (istEigenerKey)
            {
                return Widerrufsversuch.SchonWiderrufen;
            }

            return Widerrufsversuch.Unbekannt;
        }, ct);
    }

    // Die Zeilen bleiben: die Liste zeigt widerrufene Keys weiter, nur die Auflösung kennt sie nicht mehr (ADR-0043).
    internal Task<int> WiderrufeAlleAsync(SqlTransaktion transaktion, int benutzerId, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BenutzerId", benutzerId), new("@WiderrufenAm", zeitpunkt)];
        return transaktion.FuehreAusAsync(WiderrufeAktiveDesBenutzers, parameter, ct);
    }

    private async Task<Keyanlegeausgang> LegeUnterObergrenzeAnAsync(
        SqlTransaktion transaktion, int benutzerId, Keyeintrag eintrag, string hash, CancellationToken ct)
    {
        Abfrageparameter[] benutzer = [new("@BenutzerId", benutzerId)];
        // Die Benutzerzeile serialisiert Anlagen auch dann, wenn noch kein Key existiert, und gegen das Löschen (ADR-0043):
        // wer gelöscht wurde, während seine Anfrage lief, legt keinen Key mehr an.
        var gesperrt = await transaktion.LiesAsync(SperreBenutzer, benutzer, leser => leser.GetInt32(0), ct);
        var istGeloescht = gesperrt.Count == 0;
        if (istGeloescht)
        {
            return Keyanlegeausgang.OhneZugang;
        }

        var aktive = await transaktion.LiesAsync(ZaehleAktive, benutzer, leser => leser.GetInt32(0), ct);
        var hatObergrenzeErreicht = aktive.Single() >= Obergrenze;
        if (hatObergrenzeErreicht)
        {
            return Keyanlegeausgang.ZuViele;
        }

        if (_nachDemZaehlen is not null)
        {
            await _nachDemZaehlen(ct);
        }

        Abfrageparameter[] parameter =
        [
            new("@KeyId", eintrag.Id), new("@BenutzerId", benutzerId), new("@Name", eintrag.Name),
            new("@Hash", hash), new("@AngelegtAm", eintrag.AngelegtAm)
        ];
        await transaktion.FuehreAusAsync(FuegeEin, parameter, ct);
        return Keyanlegeausgang.Angelegt;
    }

    private static Keyeintrag AlsKeyeintrag(SqlDataReader leser)
    {
        DateTimeOffset? widerrufenAm = null;
        var istWiderrufen = !leser.IsDBNull(3);
        if (istWiderrufen)
        {
            widerrufenAm = leser.GetFieldValue<DateTimeOffset>(3);
        }

        DateTimeOffset? zuletztBenutztAm = null;
        Keyperson? zuletztAls = null;
        var hatNutzung = !leser.IsDBNull(4);
        if (hatNutzung)
        {
            zuletztBenutztAm = leser.GetFieldValue<DateTimeOffset>(4);
        }

        var hatPerson = !leser.IsDBNull(5);
        if (hatPerson)
        {
            zuletztAls = new Keyperson(leser.GetString(5), (Personenart)leser.GetByte(6));
        }

        return new Keyeintrag(leser.GetGuid(0), leser.GetString(1), leser.GetFieldValue<DateTimeOffset>(2), widerrufenAm,
            zuletztBenutztAm, zuletztAls);
    }

    private static Keybenutzer AlsKeybenutzer(SqlDataReader leser)
    {
        DateTimeOffset? zuletztBenutztAm = null;
        int? zuletztAlsPersonId = null;
        var hatNutzung = !leser.IsDBNull(8);
        if (hatNutzung)
        {
            zuletztBenutztAm = leser.GetFieldValue<DateTimeOffset>(8);
        }

        var hatPerson = !leser.IsDBNull(9);
        if (hatPerson)
        {
            zuletztAlsPersonId = leser.GetInt32(9);
        }

        return new Keybenutzer(leser.GetInt32(0), leser.GetString(1), leser.GetString(2), leser.GetBoolean(3), leser.GetInt32(4),
            leser.GetGuid(5), leser.GetBoolean(6), leser.GetInt32(7) == 1, zuletztBenutztAm, zuletztAlsPersonId);
    }
}
