using System.Net;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.Tests.Zertifikate;

[TestFixture]
public class SanListeBildenTests
{
    [Test]
    public void Wenn_der_rechner_loopback_lan_docker_und_eine_abwaerts_gerichtete_schnittstelle_hat_dann_stehen_nur_hostname_und_unicast_adressen_aufwaerts_gerichteter_schnittstellen_in_der_liste()
    {
        var adressen = new Schnittstellenadressen(
        [
            Aufwaerts("127.0.0.1"), Aufwaerts("::1"),
            Aufwaerts("192.168.178.65"), Aufwaerts("fe80::1"),
            Aufwaerts("172.17.0.1"),
            Abwaerts("10.0.0.5")
        ]);

        var sanListe = SanListeBilden.Aus("nuc5", "::", adressen);

        var erwartet = new SanListe(["nuc5"], Ip("127.0.0.1", "::1", "192.168.178.65", "172.17.0.1"));
        Assert.That(sanListe, Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_die_konfigurierte_adresse_eine_bestimmte_ip_ist_dann_steht_sie_in_der_liste_auch_ohne_aufwaerts_gerichtete_schnittstelle()
    {
        var adressen = new Schnittstellenadressen([Aufwaerts("127.0.0.1"), Abwaerts("10.0.0.5")]);

        var sanListe = SanListeBilden.Aus("server7", "10.0.0.5", adressen);

        var erwartet = new SanListe(["server7"], Ip("127.0.0.1", "::1", "10.0.0.5"));
        Assert.That(sanListe, Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_die_konfigurierte_adresse_ein_name_ist_dann_steht_sie_als_dns_name_in_der_liste()
    {
        var adressen = new Schnittstellenadressen([Aufwaerts("127.0.0.1")]);

        var sanListe = SanListeBilden.Aus("nuc5", "kanban.lan", adressen);

        var erwartet = new SanListe(["kanban.lan", "nuc5"], Ip("127.0.0.1", "::1"));
        Assert.That(sanListe, Is.EqualTo(erwartet));
    }

    [TestCase("169.254.10.20")]
    [TestCase("fe80::1234:5678")]
    [TestCase("224.0.0.251")]
    [TestCase("ff02::fb")]
    [TestCase("0.0.0.0")]
    [TestCase("::")]
    public void Wenn_eine_aufwaerts_gerichtete_schnittstelle_eine_nicht_ausstellbare_adresse_traegt_dann_fehlt_sie_in_der_liste(string adresse)
    {
        var adressen = new Schnittstellenadressen([Aufwaerts("192.168.1.2"), Aufwaerts(adresse)]);

        var sanListe = SanListeBilden.Aus("nuc5", adresse, adressen);

        var erwartet = new SanListe(["nuc5"], Ip("127.0.0.1", "::1", "192.168.1.2"));
        Assert.That(sanListe, Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_zwei_listen_dieselben_eintraege_in_anderer_reihenfolge_tragen_dann_sind_sie_gleich()
    {
        var erste = new SanListe(["b", "a"], Ip("::1", "127.0.0.1"));
        var zweite = new SanListe(["a", "b"], Ip("127.0.0.1", "::1"));
        var andere = new SanListe(["a", "b"], Ip("127.0.0.1"));

        Assert.That(erste, Is.EqualTo(zweite));
        Assert.That(erste.GetHashCode(), Is.EqualTo(zweite.GetHashCode()));
        Assert.That(erste, Is.Not.EqualTo(andere));
    }

    private static Schnittstellenadresse Aufwaerts(string adresse)
    {
        return new Schnittstellenadresse(IPAddress.Parse(adresse), true);
    }

    private static Schnittstellenadresse Abwaerts(string adresse)
    {
        return new Schnittstellenadresse(IPAddress.Parse(adresse), false);
    }

    private static IPAddress[] Ip(params string[] adressen)
    {
        return adressen.Select(IPAddress.Parse).ToArray();
    }
}
