using KanbanE.BL.Migrationen;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Einspielwerk;

[TestFixture]
public class MigrationenEinspielenTests
{
    [Test]
    public async Task Wenn_die_datenbank_leer_ist_dann_stehen_alle_migrationen_des_programms_im_journal()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var erwartete = new MigrationenAusRessourcen().Lesen();
        var zeitpunkt = new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.FromHours(1));

        var bericht = await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, zeitpunkt);

        Assert.That(bericht.AnzahlEingespielt, Is.EqualTo(erwartete.Anzahl));

        var journal = await Journalleser.LiesAsync(datenbank.Verbindungszeichenfolge);
        Assert.That(journal, Has.Count.EqualTo(erwartete.Anzahl));
        for (var index = 0; index < erwartete.Anzahl; index++)
        {
            Assert.That(journal[index].Nummer, Is.EqualTo(erwartete[index].Nummer));
            Assert.That(journal[index].Name, Is.EqualTo(erwartete[index].Name));
            Assert.That(journal[index].Pruefsumme, Is.EqualTo(erwartete[index].Pruefsumme));
            Assert.That(journal[index].EingespieltAm, Is.EqualTo(zeitpunkt));
        }
    }

    [Test]
    public async Task Wenn_zweimal_eingespielt_wird_dann_bleiben_das_journal_und_seine_zeitpunkte_unveraendert()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var ersterZeitpunkt = new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.FromHours(1));
        var zweiterZeitpunkt = ersterZeitpunkt.AddHours(2);
        var einspielwerk = new MigrationenEinspielen();

        await einspielwerk.EinspielenAsync(datenbank.Verbindungszeichenfolge, ersterZeitpunkt);
        var nachErstemLauf = await Journalleser.LiesAsync(datenbank.Verbindungszeichenfolge);
        var zweiterBericht = await einspielwerk.EinspielenAsync(datenbank.Verbindungszeichenfolge, zweiterZeitpunkt);
        var nachZweitemLauf = await Journalleser.LiesAsync(datenbank.Verbindungszeichenfolge);

        Assert.That(zweiterBericht.AnzahlEingespielt, Is.EqualTo(0));
        Assert.That(nachZweitemLauf, Has.Count.EqualTo(nachErstemLauf.Count));
        for (var index = 0; index < nachErstemLauf.Count; index++)
        {
            Assert.That(nachZweitemLauf[index], Is.EqualTo(nachErstemLauf[index]));
        }
    }
}
