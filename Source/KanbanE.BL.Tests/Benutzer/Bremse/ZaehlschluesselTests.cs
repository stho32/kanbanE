using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;

namespace KanbanE.BL.Tests.Benutzer.Bremse;

[TestFixture]
public class ZaehlschluesselTests
{
    private static readonly Passworthash EinHash = new("pbkdf2-sha512$210000$AAAA$BBBB");

    [TestCase("mi")]
    [TestCase("MI")]
    [TestCase("mi ")]
    public void Wenn_der_kandidat_die_id_7_hat_dann_trifft_jede_getippte_schreibweise_denselben_schluessel(string getippt)
    {
        var kandidat = new Anmeldekandidat(7, "mi", EinHash);

        Assert.That(Zaehlschluessel.Aus(kandidat, getippt), Is.EqualTo(Zaehlschluessel.Aus(kandidat, "mi")));
    }

    [Test]
    public void Wenn_es_den_namen_nicht_gibt_dann_trifft_xy_mit_leerzeichen_am_ende_und_in_grossbuchstaben_denselben_schluessel_wie_XY()
    {
        Assert.That(Zaehlschluessel.Aus(null, "xy  "), Is.EqualTo(Zaehlschluessel.Aus(null, "XY")));
        Assert.That(Zaehlschluessel.Aus(null, "xy"), Is.EqualTo(Zaehlschluessel.Aus(null, "XY")));
    }

    [Test]
    public void Wenn_der_name_ein_geschuetztes_leerzeichen_am_ende_hat_dann_ist_es_ein_anderer_unbekannter_name()
    {
        Assert.That(Zaehlschluessel.Aus(null, "xy\u00A0"), Is.Not.EqualTo(Zaehlschluessel.Aus(null, "xy")));
    }

    [Test]
    public void Wenn_ein_unbekannter_name_7_lautet_dann_trifft_er_nie_den_schluessel_der_id_7()
    {
        var kandidat = new Anmeldekandidat(7, "mi", EinHash);

        Assert.That(Zaehlschluessel.Aus(null, "7"), Is.Not.EqualTo(Zaehlschluessel.Aus(kandidat, "mi")));
    }

    [Test]
    public void Wenn_die_kandidaten_verschiedene_ids_haben_dann_sind_die_schluessel_verschieden()
    {
        var schluesselVon7 = Zaehlschluessel.Aus(new Anmeldekandidat(7, "mi", EinHash), "mi");
        var schluesselVon8 = Zaehlschluessel.Aus(new Anmeldekandidat(8, "ab", EinHash), "ab");

        Assert.That(schluesselVon7, Is.Not.EqualTo(schluesselVon8));
    }
}
