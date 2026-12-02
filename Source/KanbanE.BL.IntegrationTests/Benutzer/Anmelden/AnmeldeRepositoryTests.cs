using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzer.Anmelden;

[TestFixture]
public class AnmeldeRepositoryTests
{
    private static readonly DateTimeOffset Beginn = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);
    internal const string HashVonMi = "pbkdf2-sha512$210000$AAECAwQFBgcICQoLDA0ODw==$fGDizGe6ksBQj53v3gtdatSURn6m6vw5vHlxRe6Uq40=";

    [Test]
    public async Task Wenn_ein_anmeldename_gelesen_wird_dann_kommt_mi_mit_hash_auch_in_grossschreibung_und_xy_liefert_keinen()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var id = await LegeMiAnAsync(datenbank);
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);

        var mi = await repository.LiesAnmeldekandidatAsync("mi", CancellationToken.None);
        var grossgeschrieben = await repository.LiesAnmeldekandidatAsync("MI", CancellationToken.None);
        var unbekannt = await repository.LiesAnmeldekandidatAsync("xy", CancellationToken.None);
        var leer = await repository.LiesAnmeldekandidatAsync("", CancellationToken.None);

        Assert.That(mi, Is.EqualTo(new Anmeldekandidat(id, "mi", new Passworthash(HashVonMi))));
        Assert.That(grossgeschrieben, Is.EqualTo(mi));
        Assert.That(unbekannt, Is.Null);
        Assert.That(leer, Is.Null);
    }

    [Test]
    public async Task Wenn_die_sitzung_getauscht_wird_dann_ist_die_alte_weg_die_neue_da_die_des_zweiten_geraets_bleibt_und_abgelaufene_sind_aufgeraeumt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var id = await LegeMiAnAsync(datenbank);
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var alt = Sitzungswert.StelleAus(BenutzerRepositoryTests.Zufall(1), Beginn);
        var zweitesGeraet = Sitzungswert.StelleAus(BenutzerRepositoryTests.Zufall(2), Beginn);
        var ruhtZuLange = Sitzungswert.StelleAus(BenutzerRepositoryTests.Zufall(3), Beginn.AddHours(-13));
        var absolutAbgelaufen = Sitzungswert.StelleAus(BenutzerRepositoryTests.Zufall(4), Beginn.AddDays(-7));
        foreach (var sitzung in new[] { alt, zweitesGeraet, ruhtZuLange })
        {
            await repository.TauscheSitzungAsync(id, new Passworthash(HashVonMi), sitzung, null, CancellationToken.None);
        }

        await LegeSitzungMitZuletztGesehenAnAsync(datenbank, id, absolutAbgelaufen, Beginn.AddMinutes(-1));
        var neu = Sitzungswert.StelleAus(BenutzerRepositoryTests.Zufall(5), Beginn);

        await repository.TauscheSitzungAsync(id, new Passworthash(HashVonMi), neu, alt.IdHash, CancellationToken.None);

        var bestand = await IdHashesAsync(datenbank);
        Assert.That(bestand, Is.EquivalentTo(new[] { zweitesGeraet.IdHash, neu.IdHash }));
        var gelesen = await repository.LiesSitzungAsync(neu.IdHash, CancellationToken.None);
        var person = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'mi'");
        Assert.That(gelesen, Is.EqualTo(new GespeicherteSitzung(id, "mi", "mi", false, Beginn, neu.Ablauf, false, person)));
    }

    [Test]
    public async Task Wenn_das_anlegen_der_neuen_sitzung_scheitert_dann_bleibt_die_alte_sitzung_bestehen()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var id = await LegeMiAnAsync(datenbank);
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var alt = Sitzungswert.StelleAus(BenutzerRepositoryTests.Zufall(1), Beginn);
        await repository.TauscheSitzungAsync(id, new Passworthash(HashVonMi), alt, null, CancellationToken.None);
        var schonVorhanden = Sitzungswert.StelleAus(BenutzerRepositoryTests.Zufall(2), Beginn);
        await repository.TauscheSitzungAsync(id, new Passworthash(HashVonMi), schonVorhanden, null, CancellationToken.None);

        Assert.That(async () => await repository.TauscheSitzungAsync(id, new Passworthash(HashVonMi), schonVorhanden, alt.IdHash, CancellationToken.None), Throws.Exception);

        Assert.That(await IdHashesAsync(datenbank), Is.EquivalentTo(new[] { alt.IdHash, schonVorhanden.IdHash }));
    }

    [Test]
    public async Task Wenn_der_erwartete_hash_nicht_mehr_gilt_dann_wird_keine_sitzung_getauscht_und_die_alte_bleibt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var id = await LegeMiAnAsync(datenbank);
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var alt = Sitzungswert.StelleAus(BenutzerRepositoryTests.Zufall(1), Beginn);
        await repository.TauscheSitzungAsync(id, new Passworthash(HashVonMi), alt, null, CancellationToken.None);
        var neu = Sitzungswert.StelleAus(BenutzerRepositoryTests.Zufall(2), Beginn);

        var istGetauscht = await repository.TauscheSitzungAsync(id, new Passworthash("ein-anderer-hash"), neu, alt.IdHash, CancellationToken.None);

        Assert.That(istGetauscht, Is.False);
        Assert.That(await IdHashesAsync(datenbank), Is.EqualTo(new[] { alt.IdHash }));
    }

    [Test]
    public async Task Wenn_eine_sitzung_geloescht_wird_dann_ist_nur_sie_weg_und_ein_unbekannter_idhash_aendert_nichts()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var id = await LegeMiAnAsync(datenbank);
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var erste = Sitzungswert.StelleAus(BenutzerRepositoryTests.Zufall(1), Beginn);
        var zweite = Sitzungswert.StelleAus(BenutzerRepositoryTests.Zufall(2), Beginn);
        await repository.TauscheSitzungAsync(id, new Passworthash(HashVonMi), erste, null, CancellationToken.None);
        await repository.TauscheSitzungAsync(id, new Passworthash(HashVonMi), zweite, null, CancellationToken.None);

        var ersteWarDa = await repository.LoescheSitzungAsync(erste.IdHash, CancellationToken.None);
        var unbekannteWarDa = await repository.LoescheSitzungAsync(Sitzungswert.IdHashVon("erfunden"), CancellationToken.None);
        var ersteNochEinmal = await repository.LoescheSitzungAsync(erste.IdHash, CancellationToken.None);

        Assert.That(await IdHashesAsync(datenbank), Is.EqualTo(new[] { zweite.IdHash }));
        Assert.That(ersteWarDa, Is.True);
        Assert.That(unbekannteWarDa, Is.False);
        Assert.That(ersteNochEinmal, Is.False);
    }

    [Test]
    public async Task Wenn_der_hash_ersetzt_wird_dann_nur_solange_der_alte_wert_noch_gilt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var id = await LegeMiAnAsync(datenbank);
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var alt = new Passworthash(HashVonMi);

        var ersteErsetzung = await repository.ErsetzePasswortHashAsync(id, alt, new Passworthash("erster-neuer"), CancellationToken.None);
        var nachErstem = await HashVonMiAsync(datenbank);
        var zweiteErsetzung = await repository.ErsetzePasswortHashAsync(id, alt, new Passworthash("zweiter-neuer"), CancellationToken.None);

        Assert.That(ersteErsetzung, Is.True);
        Assert.That(zweiteErsetzung, Is.False);
        Assert.That(nachErstem, Is.EqualTo("erster-neuer"));
        Assert.That(await HashVonMiAsync(datenbank), Is.EqualTo("erster-neuer"));
    }

    internal static async Task<int> LegeMiAnAsync(Testdatenbank datenbank, string hash = HashVonMi)
    {
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"""
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'mi', N'Mitarbeiterin', 1, SYSDATETIMEOFFSET());

            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 VALUES (SCOPE_IDENTITY(), N'mi', '{hash}', 0, 0, SYSDATETIMEOFFSET());
            """);
        return (int)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'mi'"))!;
    }

    internal static async Task<string> HashVonMiAsync(Testdatenbank datenbank)
    {
        return (string)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT PasswortHash FROM dbo.Benutzer WHERE Anmeldename = N'mi'"))!;
    }

    internal static async Task<List<string>> IdHashesAsync(Testdatenbank datenbank)
    {
        var verbunden = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT STRING_AGG(IdHash, ',') FROM dbo.Sitzung");
        if (verbunden is not string idHashes)
        {
            return [];
        }

        return idHashes.Split(',').ToList();
    }

    private static async Task LegeSitzungMitZuletztGesehenAnAsync(Testdatenbank datenbank, int id, NeueSitzung sitzung, DateTimeOffset zuletztGesehen)
    {
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"""
            INSERT INTO dbo.Sitzung (IdHash, BenutzerId, Beginn, ZuletztGesehen, Ablauf)
                 VALUES ('{sitzung.IdHash}', {id}, '{sitzung.Beginn:O}', '{zuletztGesehen:O}', '{sitzung.Ablauf:O}')
            """);
    }
}
