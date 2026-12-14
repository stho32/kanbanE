using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;
using KanbanE.AcceptanceTests.Testsprache.Superadmin;

namespace KanbanE.AcceptanceTests.Testfaelle.Superadmin;

// I0093 (R00137 US-2, Angriffsmatrix I0093 S3): Allquantor über die lesenden Wege der Beschreibung in der Marker-Welt aus I0090. `sa` hat keine Rechtezeile, mi ist
// Administratorin und die Positivkontrolle im selben Lauf.
[TestFixture]
[Category("Akzeptanz")]
public class LesewegeDesSuperadminTests
{
    [Test]
    public async Task Wenn_sa_ohne_Rechtezeile_jeden_lesenden_Weg_fuer_Personal_mit_Sitzung_ruft_dann_sieht_er_alles_was_mi_sieht_und_die_Uebersicht_nennt_ueber_Superadmin()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        var abtastung = await new Lesewegeabtastung(welt).BereiteAsync();

        var abweichungen = await abtastung.VergleicheAsync(mitKey: false);

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen));
    }

    [Test]
    public async Task Wenn_sa_mit_seinem_Key_die_lesenden_Wege_ruft_dann_sieht_er_dasselbe_und_an_den_Sitzungswegen_bekommt_er_403()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        var abtastung = await new Lesewegeabtastung(welt).BereiteAsync();

        var abweichungen = await abtastung.VergleicheAsync(mitKey: true);

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen));
    }

    [Test]
    public async Task Wenn_jb_dieselben_Wege_fuer_Personal_ruft_dann_bekommt_er_404_ohne_Marker_und_die_Probe_misst_Unterschiede()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        var abtastung = await new Lesewegeabtastung(welt).BereiteAsync();

        var abweichungen = await abtastung.PruefeGegenprobeJbAsync();

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen));
    }

    [Test]
    public async Task Wenn_mi_auf_Personal_Aufgaben_anlegt_dann_erreicht_je_Handlung_genau_eine_Zeile_den_offenen_Strom_von_sa_mit_Sitzung_und_Key()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        var abtastung = await new Lesewegeabtastung(welt).BereiteAsync();

        var abweichungen = await abtastung.PruefeStromAsync();

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen));
    }
}
