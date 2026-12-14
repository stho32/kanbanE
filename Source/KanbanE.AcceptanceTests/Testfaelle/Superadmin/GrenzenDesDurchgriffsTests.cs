using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;
using KanbanE.AcceptanceTests.Testsprache.Superadmin;

namespace KanbanE.AcceptanceTests.Testfaelle.Superadmin;

// I0093 B1392 (R00137 US-4, Angriffsmatrix I0093 S4, S5): kein Durchgriff über Namen, Kopf oder Rechtezeile. Marker-Welt aus I0090: „Personal“ trägt den Marker,
// jb hat kein Recht darauf und einen eigenen Key.
[TestFixture]
[Category("Akzeptanz")]
public class GrenzenDesDurchgriffsTests
{
    [Test]
    public async Task Wenn_der_Key_von_jb_den_Kopf_X_KanbanE_Wer_sa_traegt_dann_wird_jeder_Aufruf_mit_403_wer_keine_vertretung_abgewiesen_und_Personal_bleibt_unveraendert()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);

        var abweichungen = await new Grenzenabtastung(welt).PruefeKopfAmKeyVonJbAsync("sa", "wer.keine-vertretung");

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen));
    }

    [Test]
    public async Task Wenn_der_Kopf_eine_andere_Form_hat_dann_gibt_keine_Form_dem_Key_von_jb_Zugriff_auf_Personal()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);

        var abweichungen = await new Grenzenabtastung(welt).PruefeFormenDesKopfsAsync();

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen));
    }

    [Test]
    public async Task Wenn_der_Superadmin_sein_Kuerzel_auf_xa_wechselt_dann_bleibt_sein_Durchgriff_und_xa_und_das_abgeloeste_sa_geben_jb_keinen_Zugriff()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);

        var abweichungen = await new Grenzenabtastung(welt).PruefeKuerzelwechselDesSuperadminAsync();

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_mi_dem_Superadmin_ein_Recht_geben_oder_nehmen_will_dann_bekommt_sie_409_recht_superadmin_und_er_steht_nie_in_der_Liste(bool nachKuerzelwechsel)
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);

        var abweichungen = await new Grenzenabtastung(welt).PruefeKeineRechtezeileAsync(nachKuerzelwechsel);

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen));
    }

    [Test]
    public async Task Wenn_ein_Konto_den_Namen_des_Superadmin_traegt_oder_ein_Koerperfeld_das_Merkmal_nennt_dann_gibt_es_weiter_genau_einen_Superadmin()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);

        var abweichungen = await new Grenzenabtastung(welt).PruefeKeinZweiterSuperadminAsync();

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen));
    }
}
