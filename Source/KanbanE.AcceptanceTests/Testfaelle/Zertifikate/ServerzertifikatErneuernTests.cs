using KanbanE.AcceptanceTests.Testsprache.Zertifikate;

namespace KanbanE.AcceptanceTests.Testfaelle.Zertifikate;

[TestFixture]
[Category("Akzeptanz")]
public class ServerzertifikatErneuernTests
{
    [Test]
    public async Task Wenn_das_Blatt_bald_ablaeuft_dann_bleibt_der_Client_mit_seiner_alten_CA_verbunden()
    {
        await using var erneuerung = await Zertifikatserneuerung.MitBaldAblaufendemServerAsync();

        var start = await erneuerung.StarteMitKopierterCAAsync();

        Assert.That(start.TlsBestanden, Is.True);
        Assert.That(start.NeuerAblauf, Is.InRange(start.FruehesterErwarteterAblauf, start.SpaetesterErwarteterAblauf));
        Assert.That(start.CaUnveraendert, Is.True);
        Assert.That(start.ServerschluesselGewechselt, Is.True);
        Assert.That(start.Erneuerungszeile.Text("grund"), Does.Match("läuft in 2[45] Tagen ab"));
        Assert.That(start.Erneuerungszeile.Text("alter_ablauf"), Is.EqualTo(start.AlterAblauf.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'")));
        Assert.That(start.Erneuerungszeile.Text("neuer_ablauf"), Is.EqualTo(start.NeuerAblauf.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'")));
        Assert.That(start.Erneuerungszeile.Zahl("san_anzahl"), Is.EqualTo(start.SanAnzahl));
        Assert.That(start.Bereitzeile.Text("server_ablauf"), Is.EqualTo(start.Erneuerungszeile.Text("neuer_ablauf")));
        Assert.That(start.Bereitzeile.Zahl("restlaufzeit_tage"), Is.InRange(364, 366));
        Assert.That(start.Bereitzeile.Text("ca_ablauf"), Is.EqualTo(start.CaAblauf.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'")));
        Assert.That(start.EnthaeltSchluesselmaterial, Is.False);
    }

    [Test]
    public async Task Wenn_der_CA_Schluessel_vertauscht_ist_dann_verweigert_kanbanE_den_Start_ohne_Dateiaenderung()
    {
        await using var erneuerung = Zertifikatserneuerung.MitVertauschtemCASchluessel();

        var abbruch = await erneuerung.StarteBisZurVerweigerungAsync();

        Assert.That(abbruch.ExitCode, Is.EqualTo(2));
        Assert.That(abbruch.Fehlerzeilen, Has.Exactly(1).Contains("ca.pem passt nicht zu ca.key"));
        Assert.That(abbruch.PortNahmVerbindungAn, Is.False);
        Assert.That(abbruch.DateienNachher, Is.EqualTo(abbruch.DateienVorher));
        Assert.That(erneuerung.VierDateienByteGleich(), Is.True);
    }
}
