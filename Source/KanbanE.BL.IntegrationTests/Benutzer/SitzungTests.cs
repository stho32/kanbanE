using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzer;

[TestFixture]
public class SitzungTests
{
    private static readonly DateTimeOffset Beginn = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_der_wert_aus_der_einrichtung_aufgeloest_wird_dann_ist_es_der_superadmin_mit_dem_recht_superadmin()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var uhr = new GestellteUhr(Beginn);
        var festgelegt = await new Einrichtung(repository, new Zufall(), uhr).SuperadminFestlegenAsync("korrekt-pferd-42");
        var sitzung = new Sitzung(repository, uhr);

        var benutzer = await sitzung.AufloesenAsync(festgelegt.Sitzung!.Wert);
        var unbekannt = await sitzung.AufloesenAsync("erfundener-wert");
        var leer = await sitzung.AufloesenAsync("");

        var superadminId = (int)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Benutzer WHERE IstSuperadmin = 1"))!;
        var person = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'sa'");
        Assert.That(benutzer, Is.EqualTo(new AngemeldeterBenutzer(superadminId, "superadmin", "sa", true, Sitzungswert.IdHashVon(festgelegt.Sitzung.Wert), false, person, Zugangsart.Sitzung)));
        Assert.That(unbekannt, Is.Null);
        Assert.That(leer, Is.Null);
    }

    [Test]
    public async Task Wenn_die_uhr_nach_dem_leerlaufende_oder_dem_ablauf_steht_dann_wird_keiner_aufgeloest()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var uhr = new GestellteUhr(Beginn);
        var festgelegt = await new Einrichtung(repository, new Zufall(), uhr).SuperadminFestlegenAsync("korrekt-pferd-42");
        var sitzung = new Sitzung(repository, uhr);
        var wert = festgelegt.Sitzung!.Wert;

        uhr.Jetzt = Beginn.AddHours(12);
        var nachLeerlauf = await sitzung.AufloesenAsync(wert);

        Assert.That(nachLeerlauf, Is.Null);
    }

    [Test]
    public async Task Wenn_die_sitzung_gesehen_wird_dann_gleitet_das_leerlaufende_mit_und_endet_doch_nach_7_tagen()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var uhr = new GestellteUhr(Beginn);
        var festgelegt = await new Einrichtung(repository, new Zufall(), uhr).SuperadminFestlegenAsync("korrekt-pferd-42");
        var sitzung = new Sitzung(repository, uhr);
        var wert = festgelegt.Sitzung!.Wert;

        uhr.Jetzt = Beginn.AddHours(11);
        var nachElfStunden = await sitzung.AufloesenAsync(wert);
        var vermerkt = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT ZuletztGesehen FROM dbo.Sitzung");
        uhr.Jetzt = Beginn.AddHours(22);
        var nachZweiundzwanzigStunden = await sitzung.AufloesenAsync(wert);

        Assert.That(nachElfStunden, Is.Not.Null);
        Assert.That(vermerkt, Is.EqualTo(Beginn.AddHours(11)));
        Assert.That(nachZweiundzwanzigStunden, Is.Not.Null);

        for (var stunde = 33; stunde < 7 * 24; stunde += 11)
        {
            uhr.Jetzt = Beginn.AddHours(stunde);
            Assert.That(await sitzung.AufloesenAsync(wert), Is.Not.Null, $"Stunde {stunde}");
        }

        uhr.Jetzt = Beginn.AddDays(7);
        Assert.That(await sitzung.AufloesenAsync(wert), Is.Null);
    }

    [Test]
    public async Task Wenn_die_sitzung_binnen_5_minuten_erneut_gesehen_wird_dann_bleibt_der_vermerk_unveraendert()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var uhr = new GestellteUhr(Beginn);
        var festgelegt = await new Einrichtung(repository, new Zufall(), uhr).SuperadminFestlegenAsync("korrekt-pferd-42");
        var sitzung = new Sitzung(repository, uhr);

        uhr.Jetzt = Beginn.AddMinutes(4);
        await sitzung.AufloesenAsync(festgelegt.Sitzung!.Wert);

        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT ZuletztGesehen FROM dbo.Sitzung"), Is.EqualTo(Beginn));
    }
}
