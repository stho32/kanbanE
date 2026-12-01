using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Lizenzen;

namespace KanbanE.AcceptanceTests.Testfaelle.Oberflaeche;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public class LizenzverweisTests
{
    [Test]
    public async Task Wenn_die_Einrichtung_offen_ist_dann_oeffnen_die_Lizenzen_in_einem_neuen_Tab()
    {
        await using var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEinFreierPort();
        var instanz = await geruest.WennDasProgrammStartet();

        await Lizenzverweis.DannBleibtDieEinrichtungOffenAsync(instanz);
    }

    [Test]
    public async Task Wenn_mi_abgemeldet_ist_dann_oeffnen_die_Lizenzen_in_einem_neuen_Tab()
    {
        await using var anmeldung = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();

        await Lizenzverweis.DannBleibtDieAnmeldungOffenAsync(anmeldung);
    }

    [Test]
    public async Task Wenn_mi_am_Board_arbeitet_dann_oeffnen_die_Lizenzen_in_einem_neuen_Tab()
    {
        await using var anmeldung = await AnmeldenUndAbmelden.GegebenMiMitEntwicklungUndPrivatVorDemUpgradeAsync("jb", "jb-passwort-0815");

        await Lizenzverweis.DannBleibtEntwicklungOffenAsync(anmeldung);
    }
}
