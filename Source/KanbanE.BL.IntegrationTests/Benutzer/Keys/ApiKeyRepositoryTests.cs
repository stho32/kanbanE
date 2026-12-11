using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.Benutzer.Keys;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Benutzer.Keys;

[TestFixture]
public sealed class ApiKeyRepositoryTests
{
    private static readonly DateTimeOffset Jetzt = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly CancellationToken Ct = CancellationToken.None;

    [TestCase("")]
    [TestCase("Deutsch")]
    [TestCase("us_english")]
    public async Task Wenn_ein_Key_gespeichert_wird_dann_ist_er_nach_Hash_und_nur_in_der_eigenen_Liste_auffindbar(string sprache)
    {
        await using var datenbank = await MitSuperadminAsync();
        var (repository, benutzerId) = await RepositoryMitBenutzerAsync(datenbank, sprache);
        var key = Key("factory");

        var ausgang = await repository.LegeAnAsync(benutzerId, key.Eintrag, key.Hash, Ct);

        Assert.That(ausgang, Is.EqualTo(Keyanlegeausgang.Angelegt));
        var gefunden = await repository.FindeBenutzerZumKeyAsync(key.Hash, Ct);
        Assert.That(gefunden?.Id, Is.EqualTo(benutzerId));
        Assert.That(gefunden?.KeyId, Is.EqualTo(key.Eintrag.Id));
        Assert.That(await repository.FindeBenutzerZumKeyAsync(new string('f', 64), Ct), Is.Null);
        Assert.That((await repository.LiesEigeneAsync(benutzerId, Ct)).Anzahl, Is.EqualTo(1));
        Assert.That((await repository.LiesEigeneAsync(benutzerId + 1, Ct)).Anzahl, Is.Zero);
        var vergeben = await LegeAnAsync(repository, benutzerId, "factory");
        Assert.That(vergeben, Is.EqualTo(Keyanlegeausgang.NameVergeben));
        Assert.That((await repository.LiesEigeneAsync(benutzerId, Ct)).Anzahl, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_nach_dem_Zaehlen_ein_zweiter_Schreiber_kommt_dann_bleibt_der_Platz_bis_zum_Einfuegen_gesperrt()
    {
        await using var datenbank = await MitSuperadminAsync();
        var (repository, benutzerId) = await RepositoryMitBenutzerAsync(datenbank);
        for (var nummer = 0; nummer < 19; nummer++)
        {
            Assert.That(await LegeAnAsync(repository, benutzerId, $"Key {nummer}"), Is.EqualTo(Keyanlegeausgang.Angelegt));
        }

        var hakenAufgerufen = false;
        var mitHaken = new ApiKeyRepository(datenbank.Verbindungszeichenfolge, async ct =>
        {
            hakenAufgerufen = true;
            await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
            await verbindung.OpenAsync(ct);
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = """
                SET LOCK_TIMEOUT 0;
                SELECT Id
                  FROM dbo.Benutzer WITH (UPDLOCK, HOLDLOCK)
                 WHERE Id = @BenutzerId;
                """;
            befehl.Parameters.AddWithValue("@BenutzerId", benutzerId);
            var fehler = Assert.ThrowsAsync<SqlException>(async () => await befehl.ExecuteScalarAsync(ct));
            Assert.That(fehler!.Number, Is.EqualTo(1222), "Die Schreibsperre muss bis nach dem Einfügen gelten.");
        });

        Assert.That(await LegeAnAsync(mitHaken, benutzerId, "Letzter Platz"), Is.EqualTo(Keyanlegeausgang.Angelegt));
        Assert.That(hakenAufgerufen, Is.True);
        Assert.That(await LegeAnAsync(repository, benutzerId, "Ein weiterer"), Is.EqualTo(Keyanlegeausgang.ZuViele));
        Assert.That((await repository.LiesEigeneAsync(benutzerId, Ct)).Anzahl, Is.EqualTo(20));
    }

    [Test]
    public async Task Wenn_zwei_Anlagen_denselben_Namen_haben_dann_ist_er_nur_je_Benutzer_einmal_vergeben()
    {
        await using var datenbank = await MitSuperadminAsync();
        var (repository, adminId) = await RepositoryMitBenutzerAsync(datenbank);
        var angaben = new Benutzerangaben("mi", "mi", "Mia");
        var benutzer = new NeuerBenutzer(angaben, new Passworthash("Test-Hash-2"), adminId, Jetzt);
        var benutzerRepository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        await benutzerRepository.LegeBenutzerMitPersonAnAsync(benutzer, Ct);
        var miId = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'mi'");

        var gleichzeitig = await Task.WhenAll(LegeAnAsync(repository, miId, "factory"), LegeAnAsync(repository, miId, "factory"));
        var andererBesitzer = await LegeAnAsync(repository, adminId, "factory");

        Assert.That(gleichzeitig, Is.EquivalentTo(new[] { Keyanlegeausgang.Angelegt, Keyanlegeausgang.NameVergeben }));
        Assert.That(andererBesitzer, Is.EqualTo(Keyanlegeausgang.Angelegt));
        Assert.That((await repository.LiesEigeneAsync(miId, Ct)).Anzahl, Is.EqualTo(1));
        Assert.That((await repository.LiesEigeneAsync(adminId, Ct)).Anzahl, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_Key_widerrufen_ist_dann_meldet_die_Suche_ihn_als_widerrufen()
    {
        await using var datenbank = await MitSuperadminAsync();
        var (repository, benutzerId) = await RepositoryMitBenutzerAsync(datenbank);
        var key = Key("factory");
        await repository.LegeAnAsync(benutzerId, key.Eintrag, key.Hash, Ct);
        var vorDemWiderruf = await repository.FindeBenutzerZumKeyAsync(key.Hash, Ct);
        Assert.That((vorDemWiderruf?.Id, vorDemWiderruf?.IstWiderrufen), Is.EqualTo((benutzerId, false)), "Kontrolle: vor dem Widerruf ist der Key aktiv.");

        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge,
            $"UPDATE dbo.ApiKey SET WiderrufenAm = SYSDATETIMEOFFSET() WHERE KeyId = '{key.Eintrag.Id}'");

        var gefunden = await repository.FindeBenutzerZumKeyAsync(key.Hash, Ct);
        Assert.That(gefunden?.IstWiderrufen, Is.True);
    }

    [Test]
    public async Task Wenn_ein_Key_geprueft_wird_dann_gilt_nur_der_aktive_Key_eines_lebenden_Benutzers_und_nichts_wird_vermerkt()
    {
        await using var datenbank = await MitSuperadminAsync();
        var (repository, adminId) = await RepositoryMitBenutzerAsync(datenbank);
        var benutzerRepository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        await benutzerRepository.LegeBenutzerMitPersonAnAsync(
            new NeuerBenutzer(new Benutzerangaben("mi", "mi", "Mia"), new Passworthash("Test-Hash-2"), adminId, Jetzt), Ct);
        var benutzerId = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'mi'");
        var aufloesung = new Schluesselaufloesung(repository, TimeProvider.System, Serilog.Core.Logger.None);
        var factory = Key("factory");
        var zweit = Key("zweit");
        await repository.LegeAnAsync(benutzerId, factory.Eintrag, factory.Hash, Ct);
        await repository.LegeAnAsync(benutzerId, zweit.Eintrag, zweit.Hash, Ct);

        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"UPDATE dbo.Benutzer SET MussPasswortAendern = 0 WHERE Id = {benutzerId};");

        var aktiv = await aufloesung.PruefeAsync(factory.Eintrag.Id, Ct);
        Assert.That((aktiv?.Id, aktiv?.KeyId, aktiv?.Zugang), Is.EqualTo((benutzerId, (Guid?)factory.Eintrag.Id, (Zugangsart?)Zugangsart.Key)));
        Assert.That(aktiv?.MussPasswortAendern, Is.False);

        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"UPDATE dbo.Benutzer SET MussPasswortAendern = 1 WHERE Id = {benutzerId};");
        var mitPflicht = await aufloesung.PruefeAsync(factory.Eintrag.Id, Ct);
        Assert.That(mitPflicht?.MussPasswortAendern, Is.True, "die Prüfung liest die Pflicht frisch");
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"UPDATE dbo.Benutzer SET MussPasswortAendern = 0 WHERE Id = {benutzerId};");

        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge,
            $"UPDATE dbo.ApiKey SET WiderrufenAm = SYSDATETIMEOFFSET() WHERE KeyId = '{factory.Eintrag.Id}'");
        Assert.That(await aufloesung.PruefeAsync(factory.Eintrag.Id, Ct), Is.Null, "widerrufen");
        Assert.That((await aufloesung.PruefeAsync(zweit.Eintrag.Id, Ct))?.KeyId, Is.EqualTo(zweit.Eintrag.Id), "der zweite Key desselben Benutzers gilt weiter");
        Assert.That(await aufloesung.PruefeAsync(Guid.NewGuid(), Ct), Is.Null, "unbekannte Kennung");
        Assert.That(await aufloesung.PruefeAsync(Guid.Empty, Ct), Is.Null, "leere Kennung");

        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"UPDATE dbo.Benutzer SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = {benutzerId};");
        Assert.That(await aufloesung.PruefeAsync(zweit.Eintrag.Id, Ct), Is.Null, "gelöschter Eigentümer");
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge,
            "SELECT COUNT(*) FROM dbo.ApiKey WHERE ZuletztBenutztAm IS NOT NULL;"), Is.Zero, "die Prüfung vermerkt nie");
    }

    [Test]
    public async Task Wenn_die_Nutzung_erneut_vermerkt_wird_dann_zaehlt_nur_eine_neue_Minute_und_die_Person_wechselt_nur_dann()
    {
        await using var datenbank = await MitSuperadminAsync();
        var (repository, id) = await RepositoryMitBenutzerAsync(datenbank);
        var factory = Key("factory");
        var sensor = Key("sensor");
        await repository.LegeAnAsync(id, factory.Eintrag, factory.Hash, Ct);
        await repository.LegeAnAsync(id, sensor.Eintrag, sensor.Hash, Ct);
        var person = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT PersonId FROM dbo.Benutzer;");
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'agent', N'Agent', 2, SYSDATETIMEOFFSET());
            """);
        var agent = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'agent';");
        var minute = Jetzt.AddMinutes(34);
        var spaeter = minute.AddMinutes(1);
        var keyId = factory.Eintrag.Id;
        var schreibungen = new[]
        {
            await repository.VermerkeNutzungAsync(keyId, minute, person, Ct),
            await repository.VermerkeNutzungAsync(keyId, minute, person, Ct),
            await repository.VermerkeNutzungAsync(keyId, spaeter, person, Ct),
            await repository.VermerkeNutzungAsync(keyId, minute, agent, Ct),
            await repository.VermerkeNutzungAsync(keyId, spaeter, agent, Ct)
        };
        Assert.That(schreibungen, Is.EqualTo(new[] { 1, 0, 1, 0, 0 }), "höchstens eine Schreibung je Minute, auch bei anderer Person (PO 7, K15)");
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, """
            SELECT ZuletztBenutztAm FROM dbo.ApiKey WHERE Name = N'factory';
            """), Is.EqualTo(spaeter));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, """
            SELECT ZuletztAlsPersonId FROM dbo.ApiKey WHERE Name = N'factory';
            """), Is.EqualTo(person), "die Person des ersten Aufrufs der Minute bleibt stehen");
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, """
            SELECT COUNT(*) FROM dbo.ApiKey WHERE ZuletztBenutztAm IS NOT NULL;
            """), Is.EqualTo(1), "Der Nachbar-Key bleibt unbenutzt.");
    }

    [Test]
    public async Task Wenn_zwanzig_Vermerke_in_derselben_Minute_schreiben_dann_aendert_sich_genau_eine_Zeile()
    {
        await using var datenbank = await MitSuperadminAsync();
        var (repository, id) = await RepositoryMitBenutzerAsync(datenbank);
        var factory = Key("factory");
        await repository.LegeAnAsync(id, factory.Eintrag, factory.Hash, Ct);
        var person = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT PersonId FROM dbo.Benutzer;");
        var beginn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var minute = Jetzt.AddMinutes(36);
        var laeufe = Enumerable.Range(0, 20).Select(async _ =>
        {
            await beginn.Task;
            return await repository.VermerkeNutzungAsync(factory.Eintrag.Id, minute, person, Ct);
        }).ToArray();

        beginn.SetResult();
        var schreibungen = await Task.WhenAll(laeufe);

        Assert.That(schreibungen.Sum(), Is.EqualTo(1));
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, """
            SELECT ZuletztBenutztAm FROM dbo.ApiKey WHERE Name = N'factory';
            """), Is.EqualTo(minute));
        await repository.WiderrufeEinenAsync(id, factory.Eintrag.Id, minute.AddMinutes(1), Ct);
        Assert.That(await repository.VermerkeNutzungAsync(factory.Eintrag.Id, minute.AddMinutes(2), person, Ct), Is.Zero);
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, """
            SELECT ZuletztBenutztAm FROM dbo.ApiKey WHERE Name = N'factory';
            """), Is.EqualTo(minute));
    }

    private static async Task<Testdatenbank> MitSuperadminAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        try
        {
            await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, Jetzt, Ct);
            var benutzer = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
            var sitzung = Sitzungswert.StelleAus(new byte[32], Jetzt);
            await benutzer.LegeSuperadminMitSitzungAnAsync(new Passworthash("Test-Hash"), sitzung, Ct);
            return datenbank;
        }
        catch
        {
            await datenbank.DisposeAsync();
            throw;
        }
    }

    private static async Task<(ApiKeyRepository Repository, int BenutzerId)> RepositoryMitBenutzerAsync(
        Testdatenbank datenbank, string sprache = "")
    {
        var id = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Benutzer");
        var verbindung = new SqlConnectionStringBuilder(datenbank.Verbindungszeichenfolge);
        if (sprache.Length > 0)
        {
            verbindung.CurrentLanguage = sprache;
        }
        return (new ApiKeyRepository(verbindung.ConnectionString), id);
    }

    private static Task<Keyanlegeausgang> LegeAnAsync(ApiKeyRepository repository, int id, string name)
    {
        var key = Key(name);
        return repository.LegeAnAsync(id, key.Eintrag, key.Hash, Ct);
    }

    private static (Keyeintrag Eintrag, string Hash) Key(string name)
    {
        var eintrag = new Keyeintrag(Guid.NewGuid(), name, Jetzt, null);
        var wert = Schluesselwert.StelleAus(new Zufall().Bytes(Schluesselwert.ZufallInByte));
        return (eintrag, Schluesselwert.HashVon(wert));
    }
}
