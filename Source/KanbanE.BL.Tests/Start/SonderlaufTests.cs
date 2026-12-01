using KanbanE.BL.Start;

namespace KanbanE.BL.Tests.Start;

[TestFixture]
public sealed class SonderlaufTests
{
    [TestCase("--stammzertifikat", "x.pem")]
    [TestCase("--Stammzertifikat", "x.pem")]
    [TestCase("-STAMMZERTIFIKAT", "x.pem")]
    [TestCase("/stammzertifikat", "x.pem")]
    [TestCase("--STAMMZERTIFIKAT=x.pem")]
    [TestCase("/stammzertifikat=x.pem")]
    [TestCase("--konfiguration", "k.json", "--stammzertifikat", "x.pem")]
    [TestCase("--stammzertifikat", "x.pem", "--konfiguration", "k.json")]
    public void Wenn_der_Befehl_ein_Ziel_hat_dann_wird_das_Ziel_erkannt(params string[] argumente)
    {
        var ziel = Sonderlauf.Ermittle(argumente).Stammzertifikatziel;

        Assert.That(ziel, Is.EqualTo("x.pem"));
    }

    [TestCase("--stammzertifikat")]
    [TestCase("--stammzertifikat", "")]
    [TestCase("--stammzertifikat", "--konfiguration", "k.json")]
    [TestCase("--stammzertifikat", "a.pem", "--stammzertifikat", "b.pem")]
    [TestCase("--stammzertifikat", "a.pem", "/STAMMZERTIFIKAT=b.pem")]
    [TestCase("-stammzertifikat=")]
    public void Wenn_der_Befehl_unvollstaendig_oder_doppelt_ist_dann_wird_der_Start_verweigert(params string[] argumente)
    {
        var fehler = Assert.Throws<StartVerweigertException>(() => Sonderlauf.Ermittle(argumente));

        Assert.That(fehler?.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler?.Message, Does.Contain("--stammzertifikat"));
    }

    [Test]
    public void Wenn_der_Befehl_fehlt_dann_bleibt_es_beim_Serverlauf()
    {
        var lauf = Sonderlauf.Ermittle(["--konfiguration", "k.json"]);

        Assert.That(lauf.Stammzertifikatziel, Is.Null);
        Assert.That(lauf.IstSuperadminNotweg, Is.False);
        Assert.That(lauf.Startargumente, Is.EqualTo(new[] { "--konfiguration", "k.json" }));
    }

    [TestCase("--superadmin-passwort", "--konfiguration", "k.json")]
    [TestCase("--konfiguration", "k.json", "--Superadmin-Passwort")]
    [TestCase("--konfiguration", "k.json", "-SUPERADMIN-PASSWORT")]
    [TestCase("--konfiguration", "k.json", "/superadmin-passwort")]
    public void Wenn_der_Notweg_gewaehlt_wird_dann_fehlt_sein_Schalter_in_den_Startargumenten(params string[] argumente)
    {
        var lauf = Sonderlauf.Ermittle(argumente);

        Assert.That(lauf.IstSuperadminNotweg, Is.True);
        Assert.That(lauf.Startargumente, Is.EqualTo(new[] { "--konfiguration", "k.json" }));
    }

    [TestCase("--superadmin-passwort", "Marke-4711")]
    [TestCase("--superadmin-passwort=Marke-4711")]
    [TestCase("--Superadmin-Passwort", "Marke-4711")]
    [TestCase("--SUPERADMIN-PASSWORT=Marke-4711")]
    [TestCase("-superadmin-passwort", "Marke-4711")]
    [TestCase("/superadmin-passwort", "Marke-4711")]
    [TestCase("--superadmin-passwort", "")]
    [TestCase("--superadmin-passwort", "--superadmin-passwort")]
    [TestCase("--superadmin-passwort", "/Stammzertifikat=Marke-4711")]
    [TestCase("--stammzertifikat", "x.pem", "--superadmin-passwort")]
    public void Wenn_der_Notweg_einen_Wert_oder_weiteren_Sonderlauf_hat_dann_wird_er_ohne_Wert_abgewiesen(params string[] argumente)
    {
        var fehler = Assert.Throws<StartVerweigertException>(() => Sonderlauf.Ermittle(argumente));

        Assert.That(fehler?.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler?.Message, Does.Not.Contain("Marke-4711"));
    }
}
