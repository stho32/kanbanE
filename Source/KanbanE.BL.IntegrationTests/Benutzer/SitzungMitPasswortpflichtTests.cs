using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Benutzer.Anmelden;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzer;

// B0433: die Sitzungsauflösung liest die Passwortpflicht bei jeder Auflösung aus derselben Zeile (R00039, ADR-0045).
[TestFixture]
public class SitzungMitPasswortpflichtTests
{
    private static readonly DateTimeOffset Beginn = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_die_pflicht_gesetzt_und_wieder_zurueckgesetzt_wird_dann_nennt_jede_aufloesung_den_aktuellen_stand()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var id = await AnmeldeRepositoryTests.LegeMiAnAsync(datenbank);
        var wert = Sitzungswert.StelleAus(BenutzerRepositoryTests.Zufall(7), Beginn);
        await repository.TauscheSitzungAsync(id, new Passworthash(AnmeldeRepositoryTests.HashVonMi), wert, null, CancellationToken.None);
        var sitzung = new Sitzung(repository, new GestellteUhr(Beginn));

        var ohnePflicht = await sitzung.PruefeOhneVermerkAsync(wert.IdHash, CancellationToken.None);
        await SetzePflichtAsync(datenbank, id, 1);
        var mitPflicht = await sitzung.PruefeOhneVermerkAsync(wert.IdHash, CancellationToken.None);
        var gespeichert = await repository.LiesSitzungAsync(wert.IdHash, CancellationToken.None);
        await SetzePflichtAsync(datenbank, id, 0);
        var zurueckgesetzt = await sitzung.PruefeOhneVermerkAsync(wert.IdHash, CancellationToken.None);

        Assert.That(ohnePflicht!.MussPasswortAendern, Is.False);
        Assert.That(mitPflicht!.MussPasswortAendern, Is.True);
        Assert.That(gespeichert!.MussPasswortAendern, Is.True);
        Assert.That(zurueckgesetzt!.MussPasswortAendern, Is.False);
    }

    [Test]
    public async Task Wenn_ein_benutzer_mit_pflicht_seine_sitzung_aufloest_dann_traegt_der_angemeldete_benutzer_die_pflicht()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var id = await AnmeldeRepositoryTests.LegeMiAnAsync(datenbank);
        await SetzePflichtAsync(datenbank, id, 1);
        var wert = Sitzungswert.StelleAus(BenutzerRepositoryTests.Zufall(8), Beginn);
        await repository.TauscheSitzungAsync(id, new Passworthash(AnmeldeRepositoryTests.HashVonMi), wert, null, CancellationToken.None);
        var sitzung = new Sitzung(repository, new GestellteUhr(Beginn));

        var benutzer = await sitzung.AufloesenAsync(wert.Wert, CancellationToken.None);

        Assert.That(benutzer, Is.Not.Null);
        Assert.That(benutzer!.Id, Is.EqualTo(id));
        Assert.That(benutzer.Zugang, Is.EqualTo(Zugangsart.Sitzung));
        Assert.That(benutzer.MussPasswortAendern, Is.True);
    }

    private static Task SetzePflichtAsync(Testdatenbank datenbank, int id, int wert) =>
        Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge,
            $"UPDATE dbo.Benutzer SET MussPasswortAendern = {wert} WHERE Id = {id};");
}
