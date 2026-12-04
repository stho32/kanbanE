using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Zustand;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Personen.Zustand;

// B0641 (R00054, Angriffsmatrix I0134 H1, H2, P2, P7, W2–W4): Sperrlesen, Wechsel und anhängendes Ereignis gegen echten SQL Server.
[TestFixture]
public sealed class PersonenzustandRepositoryTests
{
    private static readonly DateTimeOffset Zeit = new(2026, 12, 4, 9, 30, 0, TimeSpan.Zero);

    [TestCase("entw", "Entwickler", Personenart.Agent, Benutzerstand.Keiner, Personenzustand.Aktiv)]
    [TestCase("hk", "Hanna Kurz", Personenart.Mensch, Benutzerstand.Keiner, Personenzustand.Aktiv)]
    [TestCase("jb", "Jonas Bauer", Personenart.Mensch, Benutzerstand.Aktiv, Personenzustand.Aktiv)]
    [TestCase("sa", "Superadmin", Personenart.Mensch, Benutzerstand.Aktiv, Personenzustand.Aktiv)]
    [TestCase("tk", "Tom Klein", Personenart.Mensch, Benutzerstand.Geloescht, Personenzustand.Stillgelegt)]
    [TestCase("7", "Agent Sieben", Personenart.Agent, Benutzerstand.Keiner, Personenzustand.Aktiv)]
    public async Task Wenn_ein_Kuerzel_gesperrt_gelesen_wird_dann_liefert_es_Id_Art_Benutzerstand_und_Zustand(
        string kuerzel, string name, Personenart art, Benutzerstand benutzer, Personenzustand zustand)
    {
        await using var welt = await Zustandswelt.AnlegenAsync();

        var merkmale = await welt.InTransaktionAsync(tx => new PersonenRepository().SperreNachKuerzelAsync(tx, kuerzel, default));

        Assert.That(merkmale, Is.EqualTo(new Personenmerkmale(await welt.PersonIdAsync(kuerzel), name, art, benutzer, zustand)));
    }

    [Test]
    public async Task Wenn_ein_Kuerzel_gesperrt_gelesen_ist_dann_wartet_ein_Schreiber_auf_dieselbe_Person_aber_nicht_auf_eine_andere()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var entw = await welt.PersonIdAsync("entw");
        var arch = await welt.PersonIdAsync("arch");

        await welt.InTransaktionAsync(async tx =>
        {
            await new PersonenRepository().SperreNachKuerzelAsync(tx, "entw", default);

            await SchreibeMitFristAsync(welt.Verbindung, arch);
            var fehler = Assert.ThrowsAsync<SqlException>(() => SchreibeMitFristAsync(welt.Verbindung, entw));
            Assert.That(fehler!.Number, Is.EqualTo(1222), "Zeilensperre der gelesenen Person (UPDLOCK)");
            return 0;
        });

        await SchreibeMitFristAsync(welt.Verbindung, entw);
    }

    [Test]
    public async Task Wenn_ein_Kuerzel_gesperrt_gelesen_ist_dann_wartet_auch_das_Loeschen_des_Benutzers_dieser_Person()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var jb = await welt.PersonIdAsync("jb");

        await welt.InTransaktionAsync(async tx =>
        {
            await new PersonenRepository().SperreNachKuerzelAsync(tx, "jb", default);

            var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Verbindung, $"""
                SET LOCK_TIMEOUT 300;
                UPDATE dbo.Benutzer
                   SET GeloeschtAm = SYSDATETIMEOFFSET()
                 WHERE PersonId = {jb};
                """));
            Assert.That(fehler!.Number, Is.EqualTo(1222), "Sperre auch auf der Zeile des Benutzers: Person zuerst, dann Benutzer");
            return 0;
        });
    }

    [TestCase("ENTW")]
    [TestCase("entw ")]
    [TestCase(" entw")]
    [TestCase("entw\t")]
    [TestCase("entw\n")]
    [TestCase("entw ")]
    [TestCase("entw​")]
    [TestCase("ｅｎｔｗ")]
    [TestCase("entŵ")]
    [TestCase("")]
    [TestCase("123456789")]
    public async Task Wenn_das_Kuerzel_nicht_die_Form_hat_dann_ist_die_Person_unbekannt_ohne_Abfrage(string kuerzel)
    {
        await using var welt = await Zustandswelt.AnlegenAsync();

        var (merkmale, abfragen) = await ZaehleAbfragenAsync(welt, kuerzel);

        Assert.That(merkmale, Is.Null);
        Assert.That(abfragen, Is.EqualTo(0));
    }

    [TestCase("zz")]
    [TestCase("4")]
    [TestCase("9")]
    [TestCase("8")]
    public async Task Wenn_ein_formgueltiges_Kuerzel_keine_Person_traegt_dann_ist_sie_unbekannt_auch_wenn_die_Zahl_eine_Id_ist(string kuerzel)
    {
        await using var welt = await Zustandswelt.AnlegenAsync();

        var (merkmale, abfragen) = await ZaehleAbfragenAsync(welt, kuerzel);

        Assert.That(merkmale, Is.Null);
        Assert.That(abfragen, Is.EqualTo(1), "Positivkontrolle: die Form passt, also fragt die Datenbank");
    }

    [Test]
    public async Task Wenn_entw_stillgelegt_und_zurueckgeholt_wird_dann_aendert_jeder_Wechsel_genau_eine_Zeile_und_Kuerzel_Name_Art_bleiben()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var entw = await welt.PersonIdAsync("entw");
        var zeilenVorher = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Person WHERE StillgelegtAm IS NOT NULL;");
        var personen = new PersonenRepository();

        var stillgelegt = await welt.InTransaktionAsync(tx => personen.StilllegenAsync(tx, entw, Zeit, default));
        var zeileStill = await welt.ZeileDerPersonAsync("entw");
        var zurueckgeholt = await welt.InTransaktionAsync(tx => personen.ZurueckholenAsync(tx, entw, default));

        Assert.That(stillgelegt, Is.True);
        Assert.That(zeileStill, Is.EqualTo($"entw|Entwickler|2|{Zeit:O}"));
        Assert.That(zurueckgeholt, Is.True);
        Assert.That(await welt.ZeileDerPersonAsync("entw"), Is.EqualTo("entw|Entwickler|2|aktiv"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Person WHERE StillgelegtAm IS NOT NULL;"), Is.EqualTo(zeilenVorher),
            "nur entw hat gewechselt und ist wieder aktiv; tk bleibt die eine stillgelegte Person");
    }

    [Test]
    public async Task Wenn_eine_aktive_Person_zurueckgeholt_wird_dann_aendert_sich_nichts()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var entw = await welt.PersonIdAsync("entw");

        var zurueckgeholt = await welt.InTransaktionAsync(tx => new PersonenRepository().ZurueckholenAsync(tx, entw, default));

        Assert.That(zurueckgeholt, Is.False);
        Assert.That(await welt.ZeileDerPersonAsync("entw"), Is.EqualTo("entw|Entwickler|2|aktiv"));
    }

    [Test]
    public async Task Wenn_ein_Wechsel_ein_Ereignis_anhaengt_dann_steht_je_Wechsel_eine_Zeile_mit_Ids_und_ohne_Kuerzel_und_Name()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var entw = await welt.PersonIdAsync("entw");
        var personen = new PersonenRepository();

        await welt.InTransaktionAsync(async tx =>
        {
            await personen.HaengeEreignisAnAsync(tx, entw, Personenzustand.Stillgelegt, welt.Mi.Id, Zeit, default);
            await personen.HaengeEreignisAnAsync(tx, entw, Personenzustand.Aktiv, welt.Mi.Id, Zeit.AddMinutes(5), default);
            return 0;
        });

        var ereignisse = await welt.EreignisseAsync();
        Assert.That(ereignisse, Is.EqualTo($"{entw}|person.stillgelegt|{Zeit:O}|{welt.Mi.Id};{entw}|person.zurueckgeholt|{Zeit.AddMinutes(5):O}|{welt.Mi.Id}"));
        Assert.That(ereignisse, Does.Not.Contain("entw").And.Not.Contain("Entwickler"));
    }

    [Test]
    public async Task Wenn_die_Transaktion_nach_Wechsel_und_Ereignis_scheitert_dann_sind_Zeile_und_Ereignis_zurueckgenommen()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var entw = await welt.PersonIdAsync("entw");
        var personen = new PersonenRepository();

        Assert.ThrowsAsync<InvalidOperationException>(() => welt.InTransaktionAsync<bool>(async tx =>
        {
            await personen.StilllegenAsync(tx, entw, Zeit, default);
            await personen.HaengeEreignisAnAsync(tx, entw, Personenzustand.Stillgelegt, welt.Mi.Id, Zeit, default);
            throw new InvalidOperationException("Abbruch nach dem Wechsel");
        }));

        Assert.That(await welt.ZeileDerPersonAsync("entw"), Is.EqualTo("entw|Entwickler|2|aktiv"));
        Assert.That(await welt.AnzahlEreignisseAsync(), Is.EqualTo(0));
    }

    [TestCase("UPDATE dbo.PersonEreignis SET Art = 'person.zurueckgeholt';")]
    [TestCase("DELETE FROM dbo.PersonEreignis;")]
    [TestCase("MERGE dbo.PersonEreignis AS z USING (SELECT 1 AS x) AS q ON 1 = 1 WHEN MATCHED THEN DELETE;")]
    public async Task Wenn_eine_alte_Ereigniszeile_geaendert_oder_geloescht_werden_soll_dann_endet_es_mit_50001_und_die_Zeile_bleibt(string aenderung)
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var entw = await welt.PersonIdAsync("entw");
        await welt.InTransaktionAsync(async tx =>
        {
            await new PersonenRepository().HaengeEreignisAnAsync(tx, entw, Personenzustand.Stillgelegt, welt.Mi.Id, Zeit, default);
            return 0;
        });
        var vorher = await welt.EreignisseAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Verbindung, aenderung));

        Assert.That(fehler!.Number, Is.EqualTo(50001));
        Assert.That(await welt.EreignisseAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_die_Art_des_Ereignisses_kein_Wechsel_ist_dann_weist_die_Datenbank_sie_ab()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var entw = await welt.PersonIdAsync("entw");

        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.PersonEreignis (PersonId, Art, Zeitpunkt, BenutzerId)
                 VALUES ({entw}, 'person.geloescht', SYSDATETIMEOFFSET(), {welt.Mi.Id});
            """));

        Assert.That(fehler!.Number, Is.EqualTo(547));
    }

    private static async Task<(Personenmerkmale? Merkmale, long Abfragen)> ZaehleAbfragenAsync(Zustandswelt welt, string kuerzel)
    {
        await using var sql = new SqlVerbindung(welt.Verbindung);
        await sql.OeffnenAsync(default);
        return await sql.InTransaktionAsync(async tx =>
        {
            sql.ZaehleGelieferteZeilen();
            var merkmale = await new PersonenRepository().SperreNachKuerzelAsync(tx, kuerzel, default);
            return (merkmale, sql.GelieferteAbfragen());
        }, default);
    }

    private static Task SchreibeMitFristAsync(string verbindung, int personId) => Datenbank.FuehreAusAsync(verbindung, $"""
        SET LOCK_TIMEOUT 300;
        UPDATE dbo.Person
           SET Name = Name
         WHERE Id = {personId};
        """);
}
