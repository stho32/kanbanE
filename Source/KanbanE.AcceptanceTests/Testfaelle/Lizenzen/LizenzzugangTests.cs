using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Lizenzen;

namespace KanbanE.AcceptanceTests.Testfaelle.Lizenzen;

[TestFixture]
[Category("Akzeptanz")]
[Category("Auslieferung")]
public class LizenzzugangTests
{
    [Test]
    public async Task Wenn_die_Einrichtung_offen_ist_dann_sind_die_Hinweise_lesbar()
    {
        await using var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEinFreierPort();
        var instanz = await geruest.WennDasProgrammStartet();

        await Lizenzhinweise.DannSindDieHinweiseLesbarAsync(instanz);
    }

    [Test]
    public async Task Wenn_die_Instanz_eingerichtet_ist_dann_sind_die_Hinweise_mit_und_ohne_Sitzung_lesbar()
    {
        await using var anmeldung = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var sitzung = await anmeldung.GegebenMiIstAngemeldetAsync();

        await Lizenzhinweise.DannSindDieHinweiseLesbarAsync(anmeldung.Instanz);
        await Lizenzhinweise.DannSindDieHinweiseLesbarAsync(anmeldung.Instanz, sitzung);
    }
}
