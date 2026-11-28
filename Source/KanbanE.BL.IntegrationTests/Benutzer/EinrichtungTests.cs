using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzer;

[TestFixture]
public class EinrichtungTests
{
    private static readonly DateTimeOffset Jetzt = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_korrekt_pferd_42_festgelegt_wird_dann_besteht_der_superadmin_mit_diesem_passwort_und_einer_sitzung()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var einrichtung = new Einrichtung(new BenutzerRepository(datenbank.Verbindungszeichenfolge), new Zufall(), new GestellteUhr(Jetzt));

        var ergebnis = await einrichtung.SuperadminFestlegenAsync("korrekt-pferd-42");

        Assert.That(ergebnis.Ausgang, Is.EqualTo(Einrichtungsausgang.Festgelegt));
        var abgelegt = (string)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT PasswortHash FROM dbo.Benutzer WHERE IstSuperadmin = 1"))!;
        Assert.That(new Passwort(new Zufall()).Stimmt(new Passworthash(abgelegt), "korrekt-pferd-42"), Is.True);
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT IdHash FROM dbo.Sitzung"), Is.EqualTo(ergebnis.Sitzung!.IdHash));
        Assert.That(await einrichtung.ZustandAsync(), Is.EqualTo(Einrichtungszustand.Abgeschlossen));
    }

    [Test]
    public async Task Wenn_ein_passwort_mit_11_zeichen_kommt_dann_regelverstoss_ohne_zeile()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var einrichtung = new Einrichtung(new BenutzerRepository(datenbank.Verbindungszeichenfolge), new Zufall(), new GestellteUhr(Jetzt));

        var ergebnis = await einrichtung.SuperadminFestlegenAsync("kurz-pferd1");

        Assert.That(ergebnis.Ausgang, Is.EqualTo(Einrichtungsausgang.PasswortZuKurz));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Benutzer"), Is.EqualTo(0));
        Assert.That(await einrichtung.ZustandAsync(), Is.EqualTo(Einrichtungszustand.Offen));
    }

    [Test]
    public async Task Wenn_zwei_einrichtungen_parallel_laufen_dann_eine_festgelegt_eine_abgeschlossen_und_eine_zeile()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var erste = new Einrichtung(new BenutzerRepository(datenbank.Verbindungszeichenfolge), new Zufall(), new GestellteUhr(Jetzt));
        var zweite = new Einrichtung(new BenutzerRepository(datenbank.Verbindungszeichenfolge), new Zufall(), new GestellteUhr(Jetzt));

        var ergebnisse = await Task.WhenAll(
            Task.Run(() => erste.SuperadminFestlegenAsync("erstes-passwort-11")),
            Task.Run(() => zweite.SuperadminFestlegenAsync("zweites-passwort-22")));

        var ausgaenge = ergebnisse.Select(ergebnis => ergebnis.Ausgang).OrderBy(ausgang => ausgang).ToArray();
        Assert.That(ausgaenge, Is.EqualTo(new[] { Einrichtungsausgang.Festgelegt, Einrichtungsausgang.Abgeschlossen }));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Benutzer WHERE IstSuperadmin = 1"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Sitzung"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_zweite_einrichtung_zwischen_pruefung_und_anlegen_fertig_wird_dann_ist_die_erste_abgeschlossen_und_das_passwort_des_gewinners_gilt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var gewinner = new Einrichtung(new BenutzerRepository(datenbank.Verbindungszeichenfolge), new Zufall(), new GestellteUhr(Jetzt));
        Einrichtungsergebnis? ergebnisDesGewinners = null;
        var zustandBeimHaken = Einrichtungszustand.Abgeschlossen;
        var langsamerHaken = new RepositoryMitHaken(new BenutzerRepository(datenbank.Verbindungszeichenfolge), async () =>
        {
            zustandBeimHaken = await new Einrichtung(new BenutzerRepository(datenbank.Verbindungszeichenfolge), new Zufall(), new GestellteUhr(Jetzt)).ZustandAsync();
            ergebnisDesGewinners = await gewinner.SuperadminFestlegenAsync("gewinner-passwort-1");
        });
        var langsamer = new Einrichtung(langsamerHaken, new Zufall(), new GestellteUhr(Jetzt));

        var ergebnis = await langsamer.SuperadminFestlegenAsync("verlierer-passwort-2");

        Assert.That(zustandBeimHaken, Is.EqualTo(Einrichtungszustand.Offen), "Der Haken lief vor dem Anlegen des Gewinners");
        Assert.That(ergebnisDesGewinners?.Ausgang, Is.EqualTo(Einrichtungsausgang.Festgelegt));
        Assert.That(ergebnis.Ausgang, Is.EqualTo(Einrichtungsausgang.Abgeschlossen));
        Assert.That(ergebnis.Sitzung, Is.Null);
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Benutzer"), Is.EqualTo(1));
        var abgelegt = (string)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT PasswortHash FROM dbo.Benutzer"))!;
        Assert.That(new Passwort(new Zufall()).Stimmt(new Passworthash(abgelegt), "gewinner-passwort-1"), Is.True);
        Assert.That(new Passwort(new Zufall()).Stimmt(new Passworthash(abgelegt), "verlierer-passwort-2"), Is.False);
    }
}
