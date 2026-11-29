using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;

namespace KanbanE.BL.Tests.Benutzer.Anmelden;

[TestFixture]
public class AnmeldeschluesselTests
{
    private static readonly Passworthash EinHash = new("pbkdf2-sha512$210000$AAAA$BBBB");

    [TestCase("mi")]
    [TestCase("MI")]
    [TestCase("mi ")]
    public void Wenn_der_kandidat_die_id_7_hat_dann_trifft_jede_getippte_schreibweise_denselben_schluessel(string getippt)
    {
        var kandidat = new Anmeldekandidat(7, "mi", EinHash);

        Assert.That(Anmeldeschluessel.Aus(kandidat, getippt), Is.EqualTo(Anmeldeschluessel.Aus(kandidat, "mi")));
    }

    [Test]
    public void Wenn_es_den_namen_nicht_gibt_dann_trifft_xy_mit_leerzeichen_am_ende_und_in_grossbuchstaben_denselben_schluessel_wie_XY()
    {
        Assert.That(Anmeldeschluessel.Aus(null, "xy  "), Is.EqualTo(Anmeldeschluessel.Aus(null, "XY")));
        Assert.That(Anmeldeschluessel.Aus(null, "xy"), Is.EqualTo(Anmeldeschluessel.Aus(null, "XY")));
    }

    [Test]
    public void Wenn_der_name_ein_geschuetztes_leerzeichen_am_ende_hat_dann_ist_es_ein_anderer_unbekannter_name()
    {
        Assert.That(Anmeldeschluessel.Aus(null, "xy\u00A0"), Is.Not.EqualTo(Anmeldeschluessel.Aus(null, "xy")));
    }

    [Test]
    public void Wenn_ein_unbekannter_name_7_lautet_dann_trifft_er_nie_den_schluessel_der_id_7()
    {
        var kandidat = new Anmeldekandidat(7, "mi", EinHash);

        Assert.That(Anmeldeschluessel.Aus(null, "7"), Is.Not.EqualTo(Anmeldeschluessel.Aus(kandidat, "mi")));
    }

    [Test]
    public void Wenn_die_kandidaten_verschiedene_ids_haben_dann_sind_die_schluessel_verschieden()
    {
        var schluesselVon7 = Anmeldeschluessel.Aus(new Anmeldekandidat(7, "mi", EinHash), "mi");
        var schluesselVon8 = Anmeldeschluessel.Aus(new Anmeldekandidat(8, "ab", EinHash), "ab");

        Assert.That(schluesselVon7, Is.Not.EqualTo(schluesselVon8));
    }

    [TestCase(64)]
    [TestCase(65)]
    [TestCase(16_000)]
    public void Wenn_der_unbekannte_name_lang_ist_dann_bleibt_der_schluessel_kurz(int laenge)
    {
        var schluessel = Anmeldeschluessel.Aus(null, new string('a', laenge));

        Assert.That(schluessel.Wert.Length, Is.LessThanOrEqualTo(65));
    }

    [Test]
    public void Wenn_zwei_lange_namen_dasselbe_65_zeichen_praefix_haben_dann_sind_die_schluessel_verschieden()
    {
        var praefix = new string('a', 65);

        Assert.That(Anmeldeschluessel.Aus(null, praefix + "x"), Is.Not.EqualTo(Anmeldeschluessel.Aus(null, praefix + "y")));
    }

    [Test]
    public void Wenn_ein_langer_name_mit_mehrbytezeichen_anders_geschrieben_wird_dann_trifft_er_denselben_schluessel_wie_in_grossbuchstaben()
    {
        var klein = string.Concat(Enumerable.Repeat("äöü\U0001F600ß", 3000));
        var gross = klein.ToUpperInvariant() + "  ";

        Assert.That(Anmeldeschluessel.Aus(null, klein), Is.EqualTo(Anmeldeschluessel.Aus(null, gross)));
        Assert.That(Anmeldeschluessel.Aus(null, klein).Wert.Length, Is.LessThanOrEqualTo(65));
    }

    [Test]
    public void Wenn_fuenftausend_lange_unbekannte_namen_einmal_gebucht_werden_dann_waechst_der_speicher_um_weniger_als_5_mib()
    {
        var bremse = new Fehlversuchsbremse(new GestellteUhr(new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.Zero)));
        var namen = Enumerable.Range(0, 5000).Select(nr => nr.ToString("D5") + new string('x', 15_995)).ToArray();
        var vorher = GC.GetTotalMemory(forceFullCollection: true);

        foreach (var name in namen)
        {
            bremse.Buche(Anmeldeschluessel.Aus(null, name));
        }

        namen = null;
        var zuwachs = GC.GetTotalMemory(forceFullCollection: true) - vorher;
        GC.KeepAlive(bremse);
        Assert.That(zuwachs, Is.LessThan(5 * 1024 * 1024));
    }
}
