using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Benutzer.Keys;

public sealed class ApiKeyRepository
{
    private const int Obergrenze = 20;
    private const string IndexAktiverName = "UX_ApiKey_AktiverName";

    private const string SperreBenutzer = """
        SELECT Id
          FROM dbo.Benutzer WITH (UPDLOCK, HOLDLOCK)
         WHERE Id = @BenutzerId;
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
        SELECT KeyId, Name, AngelegtAm, WiderrufenAm
          FROM dbo.ApiKey
         WHERE BenutzerId = @BenutzerId
         ORDER BY WiderrufenAm, AngelegtAm DESC, Id DESC;
        """;

    private const string LiesIdentitaet = """
        SELECT b.Id, b.Anmeldename, p.Kuerzel, b.IstSuperadmin, p.Id, k.KeyId, b.MussPasswortAendern
          FROM dbo.ApiKey k
          JOIN dbo.Benutzer b ON b.Id = k.BenutzerId
          JOIN dbo.Person p ON p.Id = b.PersonId
         WHERE k.SchluesselHash = CAST(@Hash AS CHAR(64))
           AND k.WiderrufenAm IS NULL;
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
        catch (SqlException fehler) when (fehler.Errors.Cast<SqlError>().Any(IstNameVergeben))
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

    internal async Task<Keybenutzer?> FindeAktivenBenutzerAsync(string hash, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Hash", hash)];
        var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesIdentitaet, parameter, AlsKeybenutzer, ct), ct);
        return zeilen.SingleOrDefault();
    }

    private async Task<Keyanlegeausgang> LegeUnterObergrenzeAnAsync(
        SqlTransaktion transaktion, int benutzerId, Keyeintrag eintrag, string hash, CancellationToken ct)
    {
        Abfrageparameter[] benutzer = [new("@BenutzerId", benutzerId)];
        // Die Benutzerzeile serialisiert Anlagen auch dann, wenn noch kein Key existiert.
        var gesperrt = await transaktion.LiesAsync(SperreBenutzer, benutzer, leser => leser.GetInt32(0), ct);
        var benutzerFehlt = gesperrt.Count == 0;
        if (benutzerFehlt)
        {
            throw new InvalidOperationException("Für einen fehlenden Benutzer kann kein API-Key angelegt werden.");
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

    private static bool IstNameVergeben(SqlError fehler)
    {
        var istEindeutigkeitVerletzt = fehler.Number is 2601 or 2627;
        return istEindeutigkeitVerletzt && fehler.Message.Contains($"'{IndexAktiverName}'", StringComparison.Ordinal);
    }

    private static Keyeintrag AlsKeyeintrag(SqlDataReader leser)
    {
        DateTimeOffset? widerrufenAm = null;
        var istWiderrufen = !leser.IsDBNull(3);
        if (istWiderrufen)
        {
            widerrufenAm = leser.GetFieldValue<DateTimeOffset>(3);
        }

        return new Keyeintrag(leser.GetGuid(0), leser.GetString(1), leser.GetFieldValue<DateTimeOffset>(2), widerrufenAm);
    }

    private static Keybenutzer AlsKeybenutzer(SqlDataReader leser) =>
        new(leser.GetInt32(0), leser.GetString(1), leser.GetString(2), leser.GetBoolean(3), leser.GetInt32(4),
            leser.GetGuid(5), leser.GetBoolean(6));
}
