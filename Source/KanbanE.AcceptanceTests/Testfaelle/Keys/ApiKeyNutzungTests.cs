using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Keys;

// Erwartet rot bis B1002: Auflösung und Liste tragen noch keine Nutzung.
[TestFixture]
[Category("Akzeptanz")]
public sealed class ApiKeyNutzungTests
{
    [Test]
    public async Task Wenn_factory_aufruft_dann_sieht_nur_mi_die_Minute_und_sensor_steht_auf_nie()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannSiehtNurMiDieLetzteNutzungAsync();
    }

    [Test]
    public async Task Wenn_Key_Aufrufe_nach_der_Aufloesung_abgewiesen_werden_dann_zaehlt_die_Nutzung_trotzdem()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannZaehlenSitzungsUndPasswortpflichtAlsNutzungAsync();
    }

    [Test]
    public async Task Wenn_factory_widerrufen_ist_dann_bleibt_die_letzte_Nutzung_erhalten()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannBleibtDieNutzungNachDemWiderrufErhaltenAsync();
    }
}
