using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Signale;
using static KanbanE.BL.IntegrationTests.Signale.SignalRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Signale;

[TestFixture]
public sealed class SignalAuskunftTests
{
    [Test]
    public async Task Die_Auskunft_haengt_Faellig_auch_ohne_eigene_Signale_und_nach_jeder_Pflege_zuletzt_an()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new SignalRepository(datenbank.Verbindungszeichenfolge);
        var auskunft = new SignalAuskunft(repository);
        var faellig = new Signal("due", "Fällig", "amber", Eingebaut: true);

        Assert.That(await LiesZeilenAsync(auskunft), Is.EqualTo(new[] { faellig }));
        Assert.That(await repository.AnlegenAsync(Fragen, 1, Jetzt), Is.EqualTo(SignalAusgang.Erfolg));
        Assert.That(await repository.AnlegenAsync(Wartet, 1, Jetzt), Is.EqualTo(SignalAusgang.Erfolg));
        Assert.That(await LiesZeilenAsync(auskunft), Is.EqualTo(new[] { Fragen, Wartet, faellig }));

        Assert.That(await repository.EntfernenAsync(Fragen.Schluessel), Is.EqualTo(SignalAusgang.Erfolg));
        Assert.That(await LiesZeilenAsync(auskunft), Is.EqualTo(new[] { Wartet, faellig }));
    }

    // B0584 (Angriffsmatrix I0110 E2, E3, E6, M3): „welche Id hat dieses Signal“ ist reines Nachschlagen, ganz und binär.
    [Test]
    public async Task Wenn_nach_der_Id_eines_Signals_gefragt_wird_dann_nennt_die_Auskunft_nur_ganz_gleiche_und_legt_nie_an()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var repository = new SignalRepository(verbindung);
        var auskunft = new SignalAuskunft(repository);
        await repository.AnlegenAsync(Fragen, 1, Jetzt);
        await repository.AnlegenAsync(new Signal("fragen-x", "Fragen x", "red"), 1, Jetzt);
        await repository.AnlegenAsync(new Signal("alt", "Alt", "rose"), 1, Jetzt);
        await repository.EntfernenAsync("alt");
        var fragen = await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Signal WHERE Schluessel = 'fragen';");
        var alt = await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Signal WHERE Schluessel = 'alt';");

        Assert.That(await auskunft.EingerichteteIdAsync("fragen"), Is.EqualTo(fragen));
        Assert.That(await auskunft.IdAsync("fragen"), Is.EqualTo(fragen));
        Assert.That(await auskunft.EingerichteteIdAsync("alt"), Is.Null, "entfernt: nicht mehr eingerichtet");
        Assert.That(await auskunft.IdAsync("alt"), Is.EqualTo(alt), "die Identität bleibt zum Zurücknehmen");
        foreach (var unbekannt in new[] { "xyz", "any", "frag", "fragenx", "f", "Fragen", "x0001" })
        {
            Assert.That(await auskunft.EingerichteteIdAsync(unbekannt), Is.Null, unbekannt);
            Assert.That(await auskunft.IdAsync(unbekannt), Is.Null, unbekannt);
        }

        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Signal;"), Is.EqualTo(3), "Nachschlagen legt keine Identität an");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Signaleinrichtung;"), Is.EqualTo(2));
    }

    private static async Task<Signal[]> LiesZeilenAsync(SignalAuskunft auskunft) => [.. await auskunft.LiesAsync()];
}
