using System.Net;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.Tests.Zertifikate;

[TestFixture]
public class AusstellbedarfTests
{
    private static readonly DateTimeOffset Jetzt = new(2026, 11, 28, 9, 30, 0, TimeSpan.Zero);

    [Test]
    public void Wenn_der_ordner_leer_ist_dann_werden_zertifizierungsstelle_und_server_ausgestellt()
    {
        var bestand = new Zertifikatsbestand(null, null, null, null);

        var bedarf = Ausstellbedarf.Bestimme(bestand, SanListeMitA1UndA2(), Jetzt);

        Assert.That(bedarf.Art, Is.EqualTo(Ausstellart.ZertifizierungsstelleUndServer));
    }

    [Test]
    public void Wenn_das_stammzertifikat_ohne_schluessel_liegt_dann_ist_ausstellen_unmoeglich_und_der_grund_nennt_ca_key()
    {
        var stelle = new Zertifikatsaussteller().StelleZertifizierungsstelleAus("nuc5", Jetzt);
        var bestand = new Zertifikatsbestand(stelle.ZertifikatPem, null, null, null);

        var bedarf = Ausstellbedarf.Bestimme(bestand, SanListeMitA1UndA2(), Jetzt);

        Assert.That(bedarf.Art, Is.EqualTo(Ausstellart.Unmoeglich));
        Assert.That(bedarf.Grund, Does.Contain("ca.pem").And.Contain("ca.key"));
    }

    [Test]
    public void Wenn_der_schluessel_ohne_stammzertifikat_liegt_dann_ist_ausstellen_unmoeglich()
    {
        var stelle = new Zertifikatsaussteller().StelleZertifizierungsstelleAus("nuc5", Jetzt);
        var bestand = new Zertifikatsbestand(null, stelle.SchluesselPem, null, null);

        var bedarf = Ausstellbedarf.Bestimme(bestand, SanListeMitA1UndA2(), Jetzt);

        Assert.That(bedarf.Art, Is.EqualTo(Ausstellart.Unmoeglich));
        Assert.That(bedarf.Grund, Does.Contain("ca.key").And.Contain("ca.pem"));
    }

    [Test]
    public void Wenn_das_serverzertifikat_dieselben_namen_in_anderer_reihenfolge_traegt_dann_wird_nichts_ausgestellt()
    {
        var bestand = VollstaendigerBestandFuer(SanListeMitA1UndA2());
        var aktuell = new SanListe(["nuc5"], [IPAddress.Parse("192.168.178.65"), IPAddress.Parse("::1"), IPAddress.Parse("127.0.0.1")]);

        var bedarf = Ausstellbedarf.Bestimme(bestand, aktuell, Jetzt);

        Assert.That(bedarf.Art, Is.EqualTo(Ausstellart.Keine));
    }

    [Test]
    public void Wenn_der_rechner_eine_zusaetzliche_adresse_traegt_dann_wird_nur_der_server_neu_ausgestellt()
    {
        var bestand = VollstaendigerBestandFuer(SanListeMitA1UndA2());
        var aktuell = new SanListe(["nuc5"], [IPAddress.Parse("127.0.0.1"), IPAddress.Parse("::1"), IPAddress.Parse("192.168.178.65"), IPAddress.Parse("192.168.178.70")]);

        var bedarf = Ausstellbedarf.Bestimme(bestand, aktuell, Jetzt);

        Assert.That(bedarf.Art, Is.EqualTo(Ausstellart.NurServer));
    }

    [Test]
    public void Wenn_der_serverschluessel_fehlt_dann_wird_nur_der_server_neu_ausgestellt()
    {
        var vollstaendig = VollstaendigerBestandFuer(SanListeMitA1UndA2());
        var bestand = new Zertifikatsbestand(vollstaendig.CaZertifikatPem, vollstaendig.CaSchluesselPem, vollstaendig.ServerZertifikatPem, null);

        var bedarf = Ausstellbedarf.Bestimme(bestand, SanListeMitA1UndA2(), Jetzt);

        Assert.That(bedarf.Art, Is.EqualTo(Ausstellart.NurServer));
    }

    [Test]
    public void Wenn_das_serverzertifikat_unlesbar_ist_dann_wird_nur_der_server_neu_ausgestellt()
    {
        var vollstaendig = VollstaendigerBestandFuer(SanListeMitA1UndA2());
        var bestand = new Zertifikatsbestand(vollstaendig.CaZertifikatPem, vollstaendig.CaSchluesselPem, "kein Zertifikat", vollstaendig.ServerSchluesselPem);

        var bedarf = Ausstellbedarf.Bestimme(bestand, SanListeMitA1UndA2(), Jetzt);

        Assert.That(bedarf.Art, Is.EqualTo(Ausstellart.NurServer));
    }

    [Test]
    public void Wenn_der_serverschluessel_nicht_zum_serverzertifikat_passt_dann_wird_nur_der_server_neu_ausgestellt()
    {
        var vollstaendig = VollstaendigerBestandFuer(SanListeMitA1UndA2());
        var fremd = VollstaendigerBestandFuer(SanListeMitA1UndA2());
        var bestand = new Zertifikatsbestand(vollstaendig.CaZertifikatPem, vollstaendig.CaSchluesselPem, vollstaendig.ServerZertifikatPem, fremd.ServerSchluesselPem);

        var bedarf = Ausstellbedarf.Bestimme(bestand, SanListeMitA1UndA2(), Jetzt);

        Assert.That(bedarf.Art, Is.EqualTo(Ausstellart.NurServer));
        Assert.That(bedarf.Grund, Is.EqualTo("server.pem passt nicht zu server.key"));
    }

    private static SanListe SanListeMitA1UndA2()
    {
        return new SanListe(["nuc5"], [IPAddress.Parse("127.0.0.1"), IPAddress.Parse("::1"), IPAddress.Parse("192.168.178.65")]);
    }

    private static Zertifikatsbestand VollstaendigerBestandFuer(SanListe sanListe)
    {
        var aussteller = new Zertifikatsaussteller();
        var stelle = aussteller.StelleZertifizierungsstelleAus("nuc5", Jetzt);
        var server = aussteller.StelleServerzertifikatAus(stelle, sanListe, Jetzt);
        return new Zertifikatsbestand(stelle.ZertifikatPem, stelle.SchluesselPem, server.ZertifikatPem, server.SchluesselPem);
    }
}
