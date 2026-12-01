using System.Text.Json;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Benutzer.Anmelden;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Start;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Benutzer.Notweg;

[TestFixture]
public sealed class NotwegRepositoryTests
{
    private static readonly DateTimeOffset Jetzt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    internal const string Alt = "altes-passwort-0815";
    internal const string Neu = "neues-passwort-2026";
    private const string Marke = "Marke-Notweg-4711";
    private const string ZaehleHistorie = "SELECT COUNT(*) FROM dbo.BenutzerEreignis;";
    private const string IstSuperadmin = "WHERE IstSuperadmin = 1;";

    [Test]
    public async Task Wenn_der_Notweg_schreibt_dann_aendert_sich_nur_das_Passwort_des_Superadmins_mit_seinen_Sitzungen()
    {
        await using var db = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeSuperadminAnAsync(db);
        var miId = await AnmeldeRepositoryTests.LegeMiAnAsync(db, fall.AlterHash.Wert);
        var miSitzung = NeueSitzung(3);
        await fall.Repository.TauscheSitzungAsync(miId, fall.AlterHash, miSitzung, null, default);
        await Datenbank.FuehreAusAsync(db.Verbindungszeichenfolge, "UPDATE dbo.Benutzer SET MussPasswortAendern = 1 WHERE IstSuperadmin = 1;");
        const string osBenutzer = "x\",\"beendeteSitzungen\":0,\"y\":\"\n\\";

        var beendet = await fall.Repository.ErsetzeSuperadminPasswortAsync(fall.NeuerHash, osBenutzer, Jetzt, default);

        Assert.That(beendet, Is.EqualTo(2));
        Assert.That(await fall.Repository.LiesPasswortHashAsync(miId, default), Is.EqualTo(fall.AlterHash));
        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(db), Is.EqualTo(new[] { miSitzung.IdHash }));
        Assert.That(await fall.Repository.LiesPasswortHashAsync(fall.Id, default), Is.EqualTo(fall.NeuerHash));
        Assert.That(await Datenbank.LiesWertAsync(db.Verbindungszeichenfolge,
            $"SELECT MussPasswortAendern FROM dbo.Benutzer {IstSuperadmin}"), Is.True);
        await PruefeEreignisAsync(db, fall, osBenutzer);
    }

    [Test]
    public async Task Wenn_kein_Superadmin_existiert_dann_wird_nichts_geschrieben()
    {
        await using var db = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var miId = await AnmeldeRepositoryTests.LegeMiAnAsync(db, "hash-von-mi");
        var repository = new BenutzerRepository(db.Verbindungszeichenfolge);

        var beendet = await repository.ErsetzeSuperadminPasswortAsync(new Passworthash("notweg-hash"), "betrieb", Jetzt, default);

        Assert.That(beendet, Is.Null);
        Assert.That(await repository.LiesPasswortHashAsync(miId, default), Is.EqualTo(new Passworthash("hash-von-mi")));
        Assert.That(await Datenbank.ZaehleAsync(db.Verbindungszeichenfolge, ZaehleHistorie), Is.Zero);
    }

    [TestCase("dbo.Benutzer", "UPDATE")]
    [TestCase("dbo.Sitzung", "DELETE")]
    [TestCase("dbo.BenutzerEreignis", "INSERT")]
    public async Task Wenn_ein_Schritt_scheitert_dann_bleiben_Hash_Sitzungen_und_Historie(string tabelle, string aktion)
    {
        await using var db = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeSuperadminAnAsync(db);
        await Datenbank.FuehreAusAsync(db.Verbindungszeichenfolge, $"""
            CREATE TRIGGER dbo.ProbeNotweg ON {tabelle} AFTER {aktion} AS
            BEGIN
                THROW 51000, N'Abbruch der Probe', 1;
            END;
            """);

        var fehler = Assert.ThrowsAsync<SqlException>(async () =>
            await fall.Repository.ErsetzeSuperadminPasswortAsync(fall.NeuerHash, "betrieb", Jetzt, default));
        var ausgang = Startausgang.Abbilden(fehler!);

        Assert.That(fehler?.Number, Is.EqualTo(51000));
        Assert.That(ausgang.Code, Is.EqualTo(Startcode.Unerwartet));
        Assert.That(ausgang.Ursache, Does.Contain("SqlException").And.Contain("Abbruch der Probe").And.Not.Contain(Marke));
        Assert.That(await Datenbank.ZaehleAsync(db.Verbindungszeichenfolge, ZaehleHistorie), Is.Zero);
        await PruefeUnveraendertAsync(db, fall);
    }

    [Test]
    public async Task Wenn_die_Historientabelle_fehlt_dann_bleiben_Hash_und_Sitzungen_und_ein_Hinweis_erscheint()
    {
        await using var db = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeSuperadminAnAsync(db);
        await Datenbank.FuehreAusAsync(db.Verbindungszeichenfolge, "DROP TABLE dbo.BenutzerEreignis;");

        var fehler = Assert.ThrowsAsync<StartVerweigertException>(async () =>
            await fall.Repository.ErsetzeSuperadminPasswortAsync(fall.NeuerHash, "betrieb", Jetzt, default));

        Assert.That(fehler?.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler?.Message, Does.Contain("Instanz zuerst einmal starten"));
        await PruefeUnveraendertAsync(db, fall);
    }

    internal static async Task<Fall> LegeSuperadminAnAsync(Testdatenbank db, Passworthash? alterHash = null)
    {
        var repository = new BenutzerRepository(db.Verbindungszeichenfolge);
        var passwort = new Passwort(new Zufall());
        var alt = alterHash ?? passwort.Hashe(Alt);
        var neu = passwort.Hashe(Neu);
        var erste = NeueSitzung(1);
        var zweite = NeueSitzung(2);
        await repository.LegeSuperadminMitSitzungAnAsync(alt, erste, default);
        var id = await Datenbank.ZaehleAsync(db.Verbindungszeichenfolge, $"SELECT Id FROM dbo.Benutzer {IstSuperadmin}");
        Assert.That(await repository.TauscheSitzungAsync(id, alt, zweite, null, default), Is.True);
        return new Fall(repository, id, alt, neu, erste, zweite);
    }

    private static NeueSitzung NeueSitzung(int saat) =>
        Sitzungswert.StelleAus(BenutzerRepositoryTests.Zufall(saat), Jetzt);

    private static async Task PruefeUnveraendertAsync(Testdatenbank db, Fall fall)
    {
        Assert.That(await fall.Repository.LiesPasswortHashAsync(fall.Id, default), Is.EqualTo(fall.AlterHash));
        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(db), Is.EquivalentTo(new[] { fall.Erste.IdHash, fall.Zweite.IdHash }));
    }

    private static async Task PruefeEreignisAsync(Testdatenbank db, Fall fall, string osBenutzer)
    {
        var zeilen = await new SqlZugriff().MitVerbindungAsync(db.Verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync("""
                SELECT Art, BetroffenerBenutzerId, BenutzerId, AlterWert, NeuerWert
                  FROM dbo.BenutzerEreignis;
                """, [], leser => (leser.GetString(0), leser.GetInt32(1), leser.IsDBNull(2), leser.IsDBNull(3), leser.GetString(4)), default));
        var (art, id, ohneHandelnden, ohneAltenWert, neuerWert) = zeilen.Single();
        Assert.That((art, id, ohneHandelnden, ohneAltenWert), Is.EqualTo(("benutzer.passwort-notweg", fall.Id, true, true)));
        using var wert = JsonDocument.Parse(neuerWert);
        Assert.That(wert.RootElement.EnumerateObject().Select(eigenschaft => eigenschaft.Name),
            Is.EquivalentTo(new[] { "beendeteSitzungen", "osBenutzer" }));
        Assert.That(wert.RootElement.GetProperty("beendeteSitzungen").GetInt32(), Is.EqualTo(2));
        Assert.That(wert.RootElement.GetProperty("osBenutzer").GetString(), Is.EqualTo(osBenutzer));
        Assert.That(neuerWert, Does.Not.Contain(fall.NeuerHash.Wert).And.Not.Contain(Neu).And.Not.Contain(Alt));
    }

    internal sealed record Fall(BenutzerRepository Repository, int Id, Passworthash AlterHash, Passworthash NeuerHash,
        NeueSitzung Erste, NeueSitzung Zweite);
}
