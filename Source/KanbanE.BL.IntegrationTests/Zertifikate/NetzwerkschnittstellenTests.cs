using System.Net;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.IntegrationTests.Zertifikate;

[TestFixture]
public class NetzwerkschnittstellenTests
{
    [Test]
    public void Wenn_die_adressen_des_testrechners_gelesen_werden_dann_ist_127_0_0_1_als_aufwaerts_gerichtete_adresse_dabei()
    {
        var schnittstellen = new Netzwerkschnittstellen();

        var adressen = schnittstellen.LiesAdressen();

        Assert.That(adressen.Enthaelt(new Schnittstellenadresse(IPAddress.Loopback, true)), Is.True, adressen.ToString());
    }
}
