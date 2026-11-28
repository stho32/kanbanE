using KanbanE.BL.Benutzer.Herkunft;

namespace KanbanE.BL.Tests.Benutzer.Herkunft;

[TestFixture]
public class HerkunftsregelTests
{
    private const string Schema = "https";
    private const string Host = "nuc5:51234";
    private const string Eigene = "https://nuc5:51234";
    private const string Fremde = "https://fremd.example";

    private static readonly string[] SchreibendeMethoden = ["POST", "PUT", "PATCH", "DELETE"];
    private static readonly string?[] AbrufStellen = ["same-origin", "same-site", "cross-site", "none", null];

    [Test]
    public void Wenn_eine_schreibende_anfrage_die_eigene_herkunft_nennt_dann_ist_sie_zulaessig_gleich_was_sec_fetch_site_sagt()
    {
        foreach (var methode in SchreibendeMethoden)
        {
            foreach (var abrufStelle in AbrufStellen)
            {
                Assert.That(Herkunftsregel.IstZulaessig(methode, Schema, Host, Eigene, abrufStelle), Is.True, $"{methode} {abrufStelle}");
            }
        }
    }

    [TestCase(Fremde)]
    [TestCase("https://nuc5:51235")]
    [TestCase("http://nuc5:51234")]
    [TestCase("https://nuc5")]
    [TestCase("https://nuc5.example:51234")]
    [TestCase("null")]
    [TestCase("kein uri")]
    public void Wenn_eine_schreibende_anfrage_eine_fremde_herkunft_nennt_dann_ist_sie_unzulaessig_gleich_was_sec_fetch_site_sagt(string herkunft)
    {
        foreach (var methode in SchreibendeMethoden)
        {
            foreach (var abrufStelle in AbrufStellen)
            {
                Assert.That(Herkunftsregel.IstZulaessig(methode, Schema, Host, herkunft, abrufStelle), Is.False, $"{methode} {herkunft} {abrufStelle}");
            }
        }
    }

    [TestCase("same-origin", true)]
    [TestCase("none", true)]
    [TestCase(null, true)]
    [TestCase("same-site", false)]
    [TestCase("cross-site", false)]
    [TestCase("Cross-Site", false)]
    public void Wenn_die_herkunft_fehlt_dann_entscheidet_sec_fetch_site(string? abrufStelle, bool erwartet)
    {
        foreach (var methode in SchreibendeMethoden)
        {
            Assert.That(Herkunftsregel.IstZulaessig(methode, Schema, Host, null, abrufStelle), Is.EqualTo(erwartet), $"{methode} {abrufStelle}");
            Assert.That(Herkunftsregel.IstZulaessig(methode, Schema, Host, "", abrufStelle), Is.EqualTo(erwartet), $"{methode} leer {abrufStelle}");
        }
    }

    [TestCase("GET")]
    [TestCase("HEAD")]
    [TestCase("OPTIONS")]
    public void Wenn_die_anfrage_nur_liest_dann_wird_sie_nie_abgewiesen(string methode)
    {
        foreach (var abrufStelle in AbrufStellen)
        {
            Assert.That(Herkunftsregel.IstZulaessig(methode, Schema, Host, Fremde, abrufStelle), Is.True, $"{methode} {abrufStelle}");
        }
    }

    [Test]
    public void Wenn_die_herkunft_in_anderer_schreibweise_oder_mit_dem_standardport_kommt_dann_gilt_sie_als_eigene()
    {
        Assert.That(Herkunftsregel.IstZulaessig("POST", Schema, Host, "HTTPS://NUC5:51234", null), Is.True);
        Assert.That(Herkunftsregel.IstZulaessig("POST", Schema, "nuc5", "https://nuc5:443", null), Is.True);
        Assert.That(Herkunftsregel.IstZulaessig("POST", Schema, "[::1]:51234", "https://[::1]:51234", null), Is.True);
    }

    [Test]
    public void Wenn_die_methode_unbekannt_ist_dann_gilt_sie_als_schreibend()
    {
        Assert.That(Herkunftsregel.IstZulaessig("PROPFIND", Schema, Host, Fremde, null), Is.False);
    }
}
